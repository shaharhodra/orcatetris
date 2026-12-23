using NUnit.Framework;

namespace OrcaTetris.Adventure.Tests
{
    /// <summary>Block Armada's end screen: the reason, the run's numbers and a new best.</summary>
    public class BlockArmadaEndRulesTests
    {
        [Test]
        public void ReasonReadsAsInBlockArmada()
        {
            Assert.AreEqual("OUT OF TIME", BlockArmadaEndRules.ReasonText(BlockArmadaEndRules.Reason.OutOfTime));
            Assert.AreEqual("BOARD FULL", BlockArmadaEndRules.ReasonText(BlockArmadaEndRules.Reason.BoardFull));
        }

        [Test]
        public void BestComboIsTheLongestRunOfClearingMoves()
        {
            var s = new BlockArmadaEndRules.RunStats();
            s.Cleared(1, 0);
            s.Cleared(2, 0);
            s.Missed();
            s.Cleared(1, 0);
            Assert.AreEqual(4, s.Lines);
            Assert.AreEqual(2, s.BestCombo);
            s.Cleared(1, 0);
            s.Cleared(1, 0);
            Assert.AreEqual(3, s.BestCombo);
        }

        [Test]
        public void PowersCountTilesThatHelpAndTheOrca()
        {
            var specials = new BlockArmadaSpecial[3, 1] { { BlockArmadaSpecial.Bomb }, { BlockArmadaSpecial.Shark }, { BlockArmadaSpecial.Star } };
            var clear = new bool[3, 1] { { true }, { true }, { false } };
            Assert.AreEqual(1, BlockArmadaEndRules.CountPowers(specials, clear));

            var s = new BlockArmadaEndRules.RunStats();
            s.Cleared(1, 1);
            s.Strike(2);
            s.ShotBlocked();
            Assert.AreEqual(4, s.Powers);
            Assert.AreEqual(1, s.Blocked);
            s.Reset();
            Assert.AreEqual(0, s.Powers + s.Lines + s.BestCombo + s.Blocked);
        }

        [Test]
        public void NewBestOnlyAboveTheOldOne()
        {
            Assert.IsTrue(BlockArmadaEndRules.IsNewBest(120, 100));
            Assert.IsFalse(BlockArmadaEndRules.IsNewBest(100, 100));
            Assert.IsFalse(BlockArmadaEndRules.IsNewBest(0, 0));
        }
    }
}
