using NUnit.Framework;

namespace OrcaTetris.Adventure.Tests
{
    /// <summary>The order gems burst in and the big words, as in the HTML game.</summary>
    public class BlockArmadaClearRulesTests
    {
        private const int N = 8;
        private const float Eps = 1e-3f;

        private static bool[,] Lines(bool[] rows, bool[] columns)
        {
            var cleared = new bool[N, N];
            for (int x = 0; x < N; x++)
                for (int y = 0; y < N; y++)
                    cleared[x, y] = rows[y] || columns[x];
            return cleared;
        }

        [Test]
        public void ARowBurstsLeftToRight()
        {
            var rows = new bool[N];
            var columns = new bool[N];
            rows[3] = true;
            float[,] t = BlockArmadaClearRules.PopTimes(rows, columns, Lines(rows, columns));
            for (int x = 0; x < N; x++)
                Assert.AreEqual(210f + 26f * x, t[x, 3], Eps);
            Assert.AreEqual(-1f, t[0, 0], "a cell that stays has no time");
        }

        [Test]
        public void ACrossingGemGoesWithTheFirstLine()
        {
            var rows = new bool[N];
            var columns = new bool[N];
            rows[2] = columns[5] = true;
            float[,] t = BlockArmadaClearRules.PopTimes(rows, columns, Lines(rows, columns));
            Assert.AreEqual(210f + 5 * 26f, t[5, 2], Eps);
            Assert.AreEqual(280f, t[5, 0], Eps, "the column starts 70 ms after the row, from the top");
            Assert.AreEqual(280f + 7 * 26f, t[5, 7], Eps);
        }

        [Test]
        public void GemsOutsideTheLinesFollowTheNearestOne()
        {
            var rows = new bool[N];
            var columns = new bool[N];
            rows[0] = true;
            bool[,] cleared = Lines(rows, columns);
            cleared[0, 2] = true;
            float[,] t = BlockArmadaClearRules.PopTimes(rows, columns, cleared);
            Assert.AreEqual(210f + 40f, t[0, 2], Eps);
        }

        [Test]
        public void WithNoLineEveryClearedCellStillGetsATime()
        {
            var cleared = new bool[N, N];
            cleared[1, 1] = cleared[4, 4] = true;
            float[,] t = BlockArmadaClearRules.PopTimes(null, null, cleared);
            Assert.GreaterOrEqual(t[1, 1], 0f);
            Assert.Greater(t[1, 1], t[4, 4], "the middle goes first");
            Assert.AreEqual(-1f, t[0, 0]);
        }

        [Test]
        public void ASpecialChargesUpFirstAndItsReachFollows()
        {
            var rows = new bool[N];
            var columns = new bool[N];
            rows[4] = true;
            bool[,] cleared = Lines(rows, columns);
            var specials = new BlockArmadaSpecial[N, N];
            specials[2, 4] = BlockArmadaSpecial.Bomb;
            for (int x = 1; x <= 3; x++)
                for (int y = 3; y <= 5; y++) cleared[x, y] = true;
            float[,] t = BlockArmadaClearRules.PopTimes(rows, columns, cleared, specials);
            float fires = 210f + 2 * 26f + BlockArmadaClearRules.ChargeMs(BlockArmadaSpecial.Bomb);
            Assert.AreEqual(fires, t[2, 4], Eps);
            Assert.AreEqual(fires + 35f, t[2, 3], Eps, "straight above it");
            Assert.AreEqual(fires + 50f, t[1, 5], Eps, "at its corner");
            Assert.AreEqual(210f + 3 * 26f, t[3, 4], Eps, "a gem of the line goes with the line");
        }

        [Test]
        public void AnAnchorTakesItsColumnAsItFalls()
        {
            var rows = new bool[N];
            var columns = new bool[N];
            rows[3] = true;
            bool[,] cleared = Lines(rows, columns);
            for (int y = 0; y < N; y++) cleared[0, y] = true;
            var specials = new BlockArmadaSpecial[N, N];
            specials[0, 3] = BlockArmadaSpecial.Anchor;
            float[,] t = BlockArmadaClearRules.PopTimes(rows, columns, cleared, specials);
            float fires = 210f + 170f, fall = BlockArmadaClearRules.AnchorFall(3, N);
            Assert.AreEqual(fires, t[0, 3], Eps);
            Assert.AreEqual(fires + fall, t[0, 7], Eps);
            Assert.Less(t[0, 4], t[0, 5]);
            Assert.AreEqual(fires + fall + 30f, t[0, 2], Eps, "above it they go after it has landed, upwards");
        }

        [Test]
        public void TheOrcasBlowSpreadsFromTheCrossing()
        {
            var cleared = new bool[N, N];
            for (int i = 0; i < N; i++) cleared[i, 2] = cleared[i, 3] = cleared[5, i] = cleared[6, i] = true;
            float[,] t = BlockArmadaClearRules.StrikeTimes(5, 2, cleared);
            Assert.AreEqual(40f + 11f, t[5, 2], Eps);
            Assert.AreEqual(t[5, 2], t[6, 3], Eps);
            Assert.AreEqual(40f + 5.5f * 22f, t[0, 2], Eps);
            Assert.AreEqual(-1f, t[0, 0], Eps);
        }

        [TestCase(1, 1, null, null)]
        [TestCase(2, 1, "GREAT!", null)]
        [TestCase(3, 1, "AMAZING!", null)]
        [TestCase(1, 2, "COMBO 2", null)]
        [TestCase(2, 3, "COMBO 3", "GREAT!")]
        [TestCase(4, 5, "COMBO 5", "AMAZING!")]
        public void TheWordFitsTheMove(int lines, int streak, string word, string sub)
        {
            BlockArmadaWordRules.ForMove(lines, streak, out string gotWord, out string gotSub);
            Assert.AreEqual(word, gotWord);
            Assert.AreEqual(sub, gotSub);
        }
    }
}
