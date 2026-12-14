using NUnit.Framework;
using Kind = BlockArmadaAlertRules.Kind;

namespace OrcaTetris.Adventure.Tests
{
    /// <summary>Block Armada's alert banners line up and come when the HTML game raises them.</summary>
    public class BlockArmadaAlertRulesTests
    {
        [Test]
        public void OneShowsAtATimeAndTheRestWait()
        {
            var q = new BlockArmadaAlertRules.Queue();
            q.Raise(Kind.Shark);
            q.Raise(Kind.Orca);
            Assert.AreEqual(Kind.Shark, q.Tick(0f));
            Assert.IsNull(q.Tick(1f));
            Assert.AreEqual(Kind.Shark, q.Showing);
            Assert.AreEqual(Kind.Orca, q.Tick(BlockArmadaAlertRules.Duration + 0.01f));
            Assert.IsNull(q.Tick(10f));
            Assert.IsNull(q.Showing);
        }

        [Test]
        public void TheOneShowingIsNotAskedTwice()
        {
            var q = new BlockArmadaAlertRules.Queue();
            q.Raise(Kind.Orca);
            q.Tick(0f);
            q.Raise(Kind.Orca);
            Assert.AreEqual(0, q.Waiting.Count);
        }

        [Test]
        public void AWaitingKindIsKeptOnce()
        {
            var q = new BlockArmadaAlertRules.Queue();
            q.Raise(Kind.Shark);
            q.Raise(Kind.Orca);
            q.Raise(Kind.Shark);
            CollectionAssert.AreEqual(new[] { Kind.Orca, Kind.Shark }, q.Waiting);
        }

        [Test]
        public void ACloseCallJumpsTheLineAndPutsTheShowingOneBack()
        {
            var q = new BlockArmadaAlertRules.Queue();
            q.Raise(Kind.Shark);
            q.Raise(Kind.Orca);
            q.Tick(0f);                       // shark showing, orca waiting
            q.Raise(Kind.Close);
            Assert.IsNull(q.Showing);
            CollectionAssert.AreEqual(new[] { Kind.Close, Kind.Shark, Kind.Orca }, q.Waiting);
            Assert.AreEqual(Kind.Close, q.Tick(0.5f));
        }

        [Test]
        public void ClearEmptiesEverything()
        {
            var q = new BlockArmadaAlertRules.Queue();
            q.Raise(Kind.Shark);
            q.Raise(Kind.Orca);
            q.Tick(0f);
            q.Clear();
            Assert.IsNull(q.Showing);
            Assert.AreEqual(0, q.Waiting.Count);
        }

        [Test]
        public void ClosingInComesOnlyOnTheWayDownIntoTheLastQuarter()
        {
            Assert.AreEqual(0, BlockArmadaAlertRules.Zone(0.6f));
            Assert.AreEqual(1, BlockArmadaAlertRules.Zone(0.5f));
            Assert.AreEqual(2, BlockArmadaAlertRules.Zone(0.25f));
            Assert.IsTrue(BlockArmadaAlertRules.EntersDanger(1, 2));
            Assert.IsTrue(BlockArmadaAlertRules.EntersDanger(0, 2));
            Assert.IsFalse(BlockArmadaAlertRules.EntersDanger(2, 2));
            Assert.IsFalse(BlockArmadaAlertRules.EntersDanger(0, 1));
            Assert.IsFalse(BlockArmadaAlertRules.EntersDanger(2, 1));
        }

        [Test]
        public void ACloseCallIsAClearWithSixSecondsOrLess()
        {
            Assert.IsTrue(BlockArmadaAlertRules.IsCloseCall(1, 6f));
            Assert.IsTrue(BlockArmadaAlertRules.IsCloseCall(2, 0.5f));
            Assert.IsFalse(BlockArmadaAlertRules.IsCloseCall(1, 6.1f));
            Assert.IsFalse(BlockArmadaAlertRules.IsCloseCall(0, 3f));
            Assert.IsFalse(BlockArmadaAlertRules.IsCloseCall(1, 0f));
        }

        [Test]
        public void EveryKindHasALookAndItsSoundExists()
        {
            foreach (Kind k in System.Enum.GetValues(typeof(Kind)))
            {
                Assert.IsTrue(BlockArmadaAlertRules.Looks.TryGetValue(k, out var look), k.ToString());
                Assert.IsNotEmpty(look.Text, k.ToString());
                if (look.Sound != null) Assert.IsTrue(BlockArmadaSounds.All.ContainsKey(look.Sound), look.Sound);
            }
        }
    }
}
