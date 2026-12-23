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
