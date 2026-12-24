using NUnit.Framework;

namespace OrcaTetris.Adventure.Tests
{
    /// <summary>What a move earns, and is told, in the plain Classic.</summary>
    public class ClassicMoveRulesTests
    {
        [Test]
        public void AFirstClearEarnsWhatItAlwaysDid()
        {
            Assert.AreEqual(800, ClassicMoveRules.ClearPoints(8, 100, 1, false));
            Assert.AreEqual(0, ClassicMoveRules.ClearPoints(0, 100, 7, false));
        }

        [Test]
        public void TheComboAddsATenthPerStepUpToDouble()
        {
            Assert.AreEqual(880, ClassicMoveRules.ClearPoints(8, 100, 2, false));
            Assert.AreEqual(1200, ClassicMoveRules.ClearPoints(8, 100, 6, false));
            Assert.AreEqual(1600, ClassicMoveRules.ClearPoints(8, 100, 11, false));
            Assert.AreEqual(1600, ClassicMoveRules.ClearPoints(8, 100, 50, false));
        }

        [Test]
        public void EmptyingTheBoardAddsItsBonusOnce()
        {
            Assert.AreEqual(880 + 4000, ClassicMoveRules.ClearPoints(8, 100, 2, true));
        }

        [Test]
        public void ComboIsSaidOnlyAtMilestones()
        {
            var said = new System.Collections.Generic.List<int>();
            for (int combo = 0; combo <= 21; combo++)
                if (ClassicMoveRules.WordFor(1, combo, false, false) != null) said.Add(combo);
            Assert.AreEqual(new[] { 3, 5, 10, 15, 20 }, said.ToArray());
        }

        [Test]
        public void TheRarestThingIsSaid()
        {
            Assert.IsNull(ClassicMoveRules.WordFor(1, 1, false, false));
            Assert.AreEqual("GREAT!", ClassicMoveRules.WordFor(2, 1, false, false));
            Assert.AreEqual("AMAZING!", ClassicMoveRules.WordFor(3, 2, false, false));
            Assert.AreEqual("COMBO 5", ClassicMoveRules.WordFor(3, 5, false, false));
            Assert.AreEqual("NEW BEST!", ClassicMoveRules.WordFor(3, 5, false, true));
            Assert.AreEqual("NEW BEST!", ClassicMoveRules.WordFor(0, 0, false, true));
            Assert.AreEqual("CLEAN SWEEP!", ClassicMoveRules.WordFor(3, 5, true, true));
        }

        [Test]
        public void TheNoteRisesAndStaysAtTheTop()
        {
            Assert.AreEqual("rise0", ClassicMoveRules.RisingNote(1));
            Assert.AreEqual("rise4", ClassicMoveRules.RisingNote(5));
            Assert.AreEqual("rise7", ClassicMoveRules.RisingNote(40));
            for (int combo = 0; combo < 12; combo++)
                Assert.IsTrue(BlockArmadaSounds.All.ContainsKey(ClassicMoveRules.RisingNote(combo)));
        }
    }
}
