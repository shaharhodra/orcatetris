using NUnit.Framework;

namespace OrcaTetris.Adventure.Tests
{
    /// <summary>Block Armada's orca follows the HTML game's rules.</summary>
    public class BlockArmadaOrcaRulesTests
    {
        private static bool Deal(int tray, double roll, int collected = 0, int live = 0, bool dealtBefore = false,
            bool used = false, bool ready = false, bool chestForced = false) =>
            BlockArmadaOrcaRules.DealLetter(tray, roll, used, ready, collected, live, dealtBefore, chestForced);

        [Test]
        public void LettersComeFromTheSixthTrayAndTheFirstByTheTenth()
        {
            Assert.IsFalse(Deal(5, 0.0));
            Assert.IsTrue(Deal(6, 0.1));
            Assert.IsFalse(Deal(9, 0.5));
            Assert.IsTrue(Deal(10, 0.5));
            Assert.IsFalse(Deal(10, 0.5, dealtBefore: true));
        }

        [Test]
        public void OnlyOneLetterAtATimeAndNoneOnceTheOrcaIsCalled()
        {
            Assert.IsFalse(Deal(8, 0.0, live: 1));
            Assert.IsFalse(Deal(8, 0.0, collected: 3));
            Assert.IsFalse(Deal(8, 0.0, collected: 2, ready: true));
            Assert.IsFalse(Deal(8, 0.0, used: true));
            Assert.IsFalse(Deal(10, 0.0, chestForced: true));
            Assert.IsTrue(Deal(8, 0.0, collected: 2));
        }

        [Test]
        public void EachLetterLooksDifferent()
        {
            Assert.AreEqual(BlockArmadaSpecial.OrcaA1, BlockArmadaOrcaRules.Letter(0));
            Assert.AreEqual(BlockArmadaSpecial.OrcaA2, BlockArmadaOrcaRules.Letter(1));
            Assert.AreEqual(BlockArmadaSpecial.OrcaA3, BlockArmadaOrcaRules.Letter(2));
            Assert.IsTrue(BlockArmadaOrcaRules.IsLetter(BlockArmadaSpecial.OrcaA2));
            Assert.IsFalse(BlockArmadaOrcaRules.IsLetter(BlockArmadaSpecial.Chest));
        }

        [Test]
        public void TheStrikeSmashesTwoRowsAndTwoColumnsMovedInFromTheEdge()
        {
            bool[,] hit = BlockArmadaOrcaRules.Cross(7, 7, 8, 8);    // the far corner: moved in to 6 and 7
            int count = 0;
            foreach (bool h in hit) if (h) count++;
            Assert.AreEqual(8 * 4 - 4, count);
            Assert.IsTrue(hit[6, 0] && hit[7, 0] && hit[0, 6] && hit[0, 7]);
            Assert.IsFalse(hit[5, 5]);
        }

        [Test]
        public void TheStrikeGivesTwentyABlockPlusAHundredDoubledPerStar()
        {
            Assert.AreEqual(100, BlockArmadaOrcaRules.StrikePoints(0));
            Assert.AreEqual(340, BlockArmadaOrcaRules.StrikePoints(12));
            Assert.AreEqual(680, BlockArmadaOrcaRules.StrikePoints(12, 1));
        }

        [Test]
        public void ClearingALetterIsCounted()
        {
            var specials = new BlockArmadaSpecial[8, 8];
            var clear = new bool[8, 8];
            specials[1, 3] = BlockArmadaSpecial.OrcaA2;
            for (int x = 0; x < 8; x++) clear[x, 3] = true;
            BlockArmadaSpecialRules.Expand(specials, clear, out _, out _, out int letters);
            Assert.AreEqual(1, letters);
        }
    }
}
