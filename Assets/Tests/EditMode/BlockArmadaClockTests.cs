using NUnit.Framework;

namespace OrcaTetris.Adventure.Tests
{
    /// <summary>Block Armada's clock: the HTML game's rules with more time to play.</summary>
    public class BlockArmadaClockTests
    {
        [Test]
        public void StartsAtNinetyAndRunsDownOneSecondPerSecondInTheFirstWave()
        {
            var clock = new BlockArmadaClock();
            Assert.AreEqual(90f, clock.Left);
            clock.Tick(10f);
            Assert.AreEqual(80f, clock.Left, 1e-4);
            Assert.AreEqual(0, clock.Wave);
        }

        [Test]
        public void EveryThirtySecondsIsANewWaveThatDrainsFaster()
        {
            var clock = new BlockArmadaClock();
            clock.Add(0f);
            Assert.IsFalse(clock.Tick(29f));
            clock.Add(60f);                       // keep it from running out
            Assert.IsTrue(clock.Tick(1f));
            Assert.AreEqual(1, clock.Wave);
            float before = clock.Left;
            clock.Tick(1f);
            Assert.AreEqual(before - 1.1f, clock.Left, 1e-4);
        }

        [Test]
        public void WavesStopAtSix()
        {
            var clock = new BlockArmadaClock();
            for (int i = 0; i < 400; i++) { clock.Add(60f); clock.Tick(1f); }
            Assert.AreEqual(BlockArmadaClock.MaxWave, clock.Wave);
        }

        [Test]
        public void TimeGivenBackNeverGoesAboveNinety()
        {
            var clock = new BlockArmadaClock();
            clock.Tick(5f);
            clock.Add(30f);
            Assert.AreEqual(90f, clock.Left);
        }

        [Test]
        public void BonusesAreFourALineFiveForTheBoardTenAnHourglass()
        {
            Assert.AreEqual(8f, BlockArmadaClock.BonusFor(2, false, 0));
            Assert.AreEqual(4f + 5f, BlockArmadaClock.BonusFor(1, true, 0));
            Assert.AreEqual(4f + 10f, BlockArmadaClock.BonusFor(1, false, 1));
        }

        [Test]
        public void RunsOutAndStaysOut()
        {
            var clock = new BlockArmadaClock();
            clock.Tick(91f);
            Assert.IsTrue(clock.IsOut);
            Assert.AreEqual(0f, clock.Left);
            clock.Add(10f);
            Assert.IsTrue(clock.IsOut);
        }

        [Test]
        public void ShowsMinutesAndSecondsRoundingUp()
        {
            Assert.AreEqual("1:00", BlockArmadaClock.Format(60f));
            Assert.AreEqual("0:10", BlockArmadaClock.Format(9.2f));
            Assert.AreEqual("0:00", BlockArmadaClock.Format(0f));
        }

        [Test]
        public void HourglassesAreDealtOnlyWithTheTimerAndCountedWhenCleared()
        {
            CollectionAssert.DoesNotContain(BlockArmadaSpecialRules.DealPool, BlockArmadaSpecial.Hourglass);
            CollectionAssert.Contains(BlockArmadaSpecialRules.DealPoolWithTimer, BlockArmadaSpecial.Hourglass);

            var sp = new BlockArmadaSpecial[8, 8];
            sp[2, 0] = BlockArmadaSpecial.Hourglass;
            var clear = new bool[8, 8];
            for (int x = 0; x < 8; x++) clear[x, 0] = true;
            BlockArmadaSpecialRules.Expand(sp, clear, out int hourglasses);
            Assert.AreEqual(1, hourglasses);
        }
    }
}
