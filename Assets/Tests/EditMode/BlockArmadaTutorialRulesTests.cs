using System.Collections.Generic;
using NUnit.Framework;

namespace OrcaTetris.Adventure.Tests
{
    /// <summary>Block Armada's tutorial cards come once each, in order.</summary>
    public class BlockArmadaTutorialRulesTests
    {
        [Test]
        public void EveryTileAndEnemyHasACard()
        {
            foreach (BlockArmadaSpecial s in System.Enum.GetValues(typeof(BlockArmadaSpecial)))
            {
                if (s == BlockArmadaSpecial.None) continue;
                string key = BlockArmadaTutorialRules.KeyFor(s);
                Assert.IsNotNull(key, s + " has no card");
                Assert.IsTrue(BlockArmadaTutorialRules.Cards.ContainsKey(key), s + " has no card text");
            }
            Assert.IsTrue(BlockArmadaTutorialRules.Cards.ContainsKey(BlockArmadaTutorialRules.Chain));
            Assert.IsTrue(BlockArmadaTutorialRules.Cards.ContainsKey(BlockArmadaTutorialRules.Orca));
        }

        [Test]
        public void HelpersAreGreenAndEnemiesAreRed()
        {
            Assert.IsTrue(BlockArmadaTutorialRules.Cards[BlockArmadaTutorialRules.Bomb].Good);
            Assert.IsFalse(BlockArmadaTutorialRules.Cards[BlockArmadaTutorialRules.Shark].Good);
            Assert.IsFalse(BlockArmadaTutorialRules.Cards[BlockArmadaTutorialRules.Chain].Good);
        }

        [Test]
        public void CardsComeInOrderAndOnlyOnce()
        {
            var seen = new HashSet<string>();
            var queue = new BlockArmadaTutorialRules.CardQueue(seen);
            Assert.IsTrue(queue.Teach("bomb"));
            Assert.IsFalse(queue.Teach("bomb"));        // already waiting
            Assert.IsTrue(queue.Teach("shark"));
            Assert.IsFalse(queue.Teach("nothing"));     // no such card
            Assert.AreEqual("bomb", queue.Next());
            Assert.IsFalse(queue.Teach("bomb"));        // already shown
            Assert.AreEqual("shark", queue.Next());
            Assert.IsNull(queue.Next());
            CollectionAssert.AreEquivalent(new[] { "bomb", "shark" }, seen);
        }

        [Test]
        public void ACardNotShownBeforeARestartComesAgain()
        {
            var seen = new HashSet<string>();
            var queue = new BlockArmadaTutorialRules.CardQueue(seen);
            queue.Teach("tide");
            queue.Clear();
            Assert.IsTrue(queue.Teach("tide"));
        }
    }
}
