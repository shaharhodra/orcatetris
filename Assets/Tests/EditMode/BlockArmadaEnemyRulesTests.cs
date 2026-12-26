using NUnit.Framework;

namespace OrcaTetris.Adventure.Tests
{
    /// <summary>Block Armada's shark and chains follow the HTML game's rules.</summary>
    public class BlockArmadaEnemyRulesTests
    {
        [Test]
        public void SharkCountStartsAtSixAndNeverGoesBelowFour()
        {
            Assert.AreEqual(6, BlockArmadaEnemyRules.SharkCount(0));
            Assert.AreEqual(5, BlockArmadaEnemyRules.SharkCount(2));
            Assert.AreEqual(4, BlockArmadaEnemyRules.SharkCount(5));
        }

        [Test]
        public void AChainTakesTheHitAndTheGemStays()
        {
            var clear = new bool[8, 8];
            for (int x = 0; x < 8; x++) clear[x, 2] = true;
            var chained = new bool[8, 8];
            chained[3, 2] = true;
            chained[5, 6] = true;   // not on the line: stays chained

            var broken = BlockArmadaEnemyRules.ApplyChains(clear, chained);

            Assert.AreEqual(1, broken.Count);
            Assert.IsFalse(clear[3, 2]);
            Assert.IsFalse(chained[3, 2]);
            Assert.IsTrue(chained[5, 6]);
            Assert.IsTrue(clear[2, 2]);
        }
    }
}
