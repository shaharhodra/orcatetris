using NUnit.Framework;

namespace OrcaTetris.Adventure.Tests
{
    /// <summary>Block Armada's special tiles clear what they do in the HTML game.</summary>
    public class BlockArmadaSpecialRulesTests
    {
        private const int N = 8;

        private static bool[,] Row(int y)
        {
            var clear = new bool[N, N];
            for (int x = 0; x < N; x++) clear[x, y] = true;
            return clear;
        }

        private static int Count(bool[,] clear)
        {
            int n = 0;
            foreach (bool b in clear) if (b) n++;
            return n;
        }

        [Test]
        public void NoSpecialsClearsOnlyTheLine()
        {
            var clear = Row(3);
            Assert.AreEqual(0, BlockArmadaSpecialRules.Expand(new BlockArmadaSpecial[N, N], clear));
            Assert.AreEqual(8, Count(clear));
        }

        [Test]
        public void BombClearsTheThreeByThreeAroundIt()
        {
            var sp = new BlockArmadaSpecial[N, N];
            sp[4, 3] = BlockArmadaSpecial.Bomb;
            var clear = Row(3);
            BlockArmadaSpecialRules.Expand(sp, clear);
            Assert.AreEqual(8 + 6, Count(clear));
            Assert.IsTrue(clear[3, 2] && clear[5, 4]);
        }

        [Test]
        public void BombOnTheEdgeStaysOnTheBoard()
        {
            var sp = new BlockArmadaSpecial[N, N];
            sp[0, 0] = BlockArmadaSpecial.Bomb;
            var clear = Row(0);
            BlockArmadaSpecialRules.Expand(sp, clear);
            Assert.AreEqual(8 + 2, Count(clear));
        }

        [Test]
        public void AnchorClearsItsColumnAndTideItsRowAndColumn()
        {
            var sp = new BlockArmadaSpecial[N, N];
            sp[2, 3] = BlockArmadaSpecial.Anchor;
            var clear = Row(3);
            BlockArmadaSpecialRules.Expand(sp, clear);
            Assert.AreEqual(15, Count(clear));

            sp = new BlockArmadaSpecial[N, N];
            sp[2, 3] = BlockArmadaSpecial.Tide;
            clear = new bool[N, N];
            for (int y = 0; y < N; y++) clear[2, y] = true;   // a full column sets it off
            BlockArmadaSpecialRules.Expand(sp, clear);
            Assert.AreEqual(15, Count(clear));
        }

        [Test]
        public void SpecialsSetEachOtherOff()
        {
            var sp = new BlockArmadaSpecial[N, N];
            sp[1, 0] = BlockArmadaSpecial.Anchor;   // on the cleared row: clears column 1
            sp[1, 6] = BlockArmadaSpecial.Bomb;     // reached by the anchor: clears around (1,6)
            sp[0, 7] = BlockArmadaSpecial.Star;     // reached by the bomb
            var clear = Row(0);
            int stars = BlockArmadaSpecialRules.Expand(sp, clear);
            Assert.AreEqual(1, stars);
            Assert.IsTrue(clear[2, 5] && clear[0, 7]);
        }

        [Test]
        public void SpecialsOutsideTheClearDoNothing()
        {
            var sp = new BlockArmadaSpecial[N, N];
            sp[4, 5] = BlockArmadaSpecial.Bomb;
            var clear = Row(3);
            BlockArmadaSpecialRules.Expand(sp, clear);
            Assert.AreEqual(8, Count(clear));
        }

        [Test]
        public void DealingStartsAtTheThirdTrayOneTimeInFour()
        {
            Assert.IsFalse(BlockArmadaSpecialRules.ShouldDeal(2, 0.0));
            Assert.IsTrue(BlockArmadaSpecialRules.ShouldDeal(3, 0.24));
            Assert.IsFalse(BlockArmadaSpecialRules.ShouldDeal(3, 0.25));
            Assert.AreEqual(BlockArmadaSpecial.Bomb, BlockArmadaSpecialRules.Pick(0.0));
            Assert.AreEqual(BlockArmadaSpecial.Star, BlockArmadaSpecialRules.Pick(0.999));
        }

        [Test]
        public void ExtraCellsScoreThreeAndStarsDouble()
        {
            Assert.AreEqual(0 + 10 + 6 * 3, new BlockArmadaScoreRules().ScoreMove(0, 1, false, 6));
            Assert.AreEqual(2 * 10, new BlockArmadaScoreRules().ScoreMove(0, 1, false, 0, 1));
        }
    }
}
