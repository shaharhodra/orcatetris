using System.Collections.Generic;
using NUnit.Framework;

namespace OrcaTetris.Adventure.Tests
{
    /// <summary>A combo grows step by step, and the pirate does not talk over every move.</summary>
    public class ComboLadderTests
    {
        [Test]
        public void EachStepHasItsOwnSoundAndTheTopOnesTakeTurns()
        {
            var climbed = new HashSet<string>();
            for (int combo = 1; combo <= ComboLadder.Climb + ComboLadder.TopSounds; combo++)
                Assert.IsTrue(climbed.Add(ComboLadder.StepSound(combo)), "combo " + combo);
            for (int combo = 1; combo < 60; combo++)
            {
                Assert.AreNotEqual(ComboLadder.StepSound(combo), ComboLadder.StepSound(combo + 1), "combo " + combo);
                Assert.IsTrue(BlockArmadaSounds.All.ContainsKey(ComboLadder.StepSound(combo)));
            }
            Assert.AreEqual("rise0", ComboLadder.StepSound(0));
        }

        [Test]
        public void ThePirateCallsAtTheStartAndAtMilestones()
        {
            var said = new List<int>();
            for (int combo = 0; combo <= 21; combo++)
                if (ComboLadder.CallsFor(combo) != null) said.Add(combo);
            Assert.AreEqual(new[] { 2, 3, 5, 10, 15, 20 }, said.ToArray());
        }

        [Test]
        public void HigherMilestonesHaveStrongerWords()
        {
            Assert.IsNull(ComboLadder.RankFor(2));
            Assert.IsNull(ComboLadder.RankFor(4));
            Assert.AreEqual("YO HO!", ComboLadder.RankFor(3));
            Assert.AreEqual("FIRE!", ComboLadder.RankFor(5));
            Assert.AreEqual("KRAKEN!", ComboLadder.RankFor(10));
            Assert.AreEqual("LEGEND!", ComboLadder.RankFor(15));
            Assert.AreEqual("LEGEND!", ComboLadder.RankFor(40));
        }

        [Test]
        public void TheNumberIsReadFromTheWord()
        {
            Assert.AreEqual(12, ComboLadder.NumberIn("COMBO 12"));
            Assert.AreEqual(0, ComboLadder.NumberIn("GREAT!"));
            Assert.AreEqual(0, ComboLadder.NumberIn(null));
        }
    }
}
