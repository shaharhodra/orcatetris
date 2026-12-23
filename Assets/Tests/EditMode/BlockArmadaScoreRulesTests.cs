using NUnit.Framework;

namespace OrcaTetris.Adventure.Tests
{
    /// <summary>Block Armada's scoring rule gives the same points as the HTML game.</summary>
    public class BlockArmadaScoreRulesTests
    {
        [Test]
        public void TheClearsOwnPointsAreKeptForShowing()
        {
            var rules = new BlockArmadaScoreRules();
            int total = rules.ScoreMove(4, 2, true);
            Assert.AreEqual(4 * BlockArmadaScoreRules.PointsPerPlacedCell + rules.LastClearPoints + BlockArmadaScoreRules.BoardClearBonus, total);
            Assert.Greater(rules.LastClearPoints, 0);
            rules.ScoreMove(4, 0, false);
            Assert.AreEqual(0, rules.LastClearPoints);
        }

        [Test]
        public void PlacingWithoutClearingScoresOnePerCell()
        {
            var rules = new BlockArmadaScoreRules();
            Assert.AreEqual(4, rules.ScoreMove(4, 0, false));
            Assert.AreEqual(0, rules.Streak);
        }

        [Test]
        public void LinesScoreTenTimesLinesSquared()
        {
            Assert.AreEqual(3 + 10, new BlockArmadaScoreRules().ScoreMove(3, 1, false));
            Assert.AreEqual(3 + 40, new BlockArmadaScoreRules().ScoreMove(3, 2, false));
            Assert.AreEqual(5 + 90, new BlockArmadaScoreRules().ScoreMove(5, 3, false));
        }

        [Test]
        public void StreakAddsHalfPerClearingMoveUpToThreeAndAHalf()
        {
            var rules = new BlockArmadaScoreRules();
            int[] expected = { 10, 15, 20, 25, 30, 35, 35 };   // one line each, no cells placed
            foreach (int points in expected)
                Assert.AreEqual(points, rules.ScoreMove(0, 1, false));
            Assert.AreEqual(7, rules.Streak);
        }

        [Test]
        public void AMoveThatClearsNothingEndsTheStreak()
        {
            var rules = new BlockArmadaScoreRules();
            rules.ScoreMove(0, 1, false);
            rules.ScoreMove(0, 1, false);
            rules.ScoreMove(2, 0, false);
            Assert.AreEqual(10, rules.ScoreMove(0, 1, false));
        }

        [Test]
        public void ClearingTheBoardAddsFifty()
        {
            Assert.AreEqual(2 + 10 + 50, new BlockArmadaScoreRules().ScoreMove(2, 1, true));
        }

        [Test]
        public void ResetEndsTheStreak()
        {
            var rules = new BlockArmadaScoreRules();
            rules.ScoreMove(0, 1, false);
            rules.Reset();
            Assert.AreEqual(0, rules.Streak);
            Assert.AreEqual(10, rules.ScoreMove(0, 1, false));
        }
    }
}
