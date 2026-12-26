using NUnit.Framework;

namespace OrcaTetris.Adventure.Tests
{
    /// <summary>The battle between our ship and the pirates' in Pirate mode.</summary>
    public class BlockArmadaBattleTests
    {
        private static BlockArmadaBattle After(int sunk)
        {
            var battle = new BlockArmadaBattle();
            for (int i = 0; i < sunk; i++) SinkOne(battle);
            return battle;
        }

        private static void SinkOne(BlockArmadaBattle battle)
        {
            Assert.IsTrue(battle.Hit(battle.FoeLeft));
            battle.NextFoe();
        }

        [Test]
        public void EveryLineFiresAllOurGunsAndAComboAddsUpToThree()
        {
            BlockArmadaBattle battle = After(0);
            Assert.AreEqual(0, battle.ShotsFor(0, 5));
            Assert.AreEqual(1, battle.ShotsFor(1, 1));
            Assert.AreEqual(2, battle.ShotsFor(2, 1));
            Assert.AreEqual(2, battle.ShotsFor(1, 2));
            Assert.AreEqual(4, battle.ShotsFor(1, 9));
            Assert.AreEqual(1, battle.ShotsFor(1, 0));
            Assert.AreEqual(6, After(2).ShotsFor(2, 1));
        }

        [Test]
        public void OurShipGrowsWithEachSunkShipUpToTheGoldOne()
        {
            var guns = new[] { 1, 2, 3, 3, 3, 3 };
            var damage = new[] { 1, 1, 1, 2, 3, 3 };
            for (int sunk = 0; sunk < guns.Length; sunk++)
            {
                BlockArmadaBattle battle = After(sunk);
                Assert.AreEqual(guns[sunk], BlockArmadaBattle.GunsAt(battle.Level));
                Assert.AreEqual(damage[sunk], BlockArmadaBattle.DamageAt(battle.Level));
            }
            Assert.AreEqual(BlockArmadaBattle.TopLevel, After(9).Level);
            Assert.AreEqual(BlockArmadaBattle.StartHearts, After(3).MostHearts);
            Assert.AreEqual(BlockArmadaBattle.StartHearts + BlockArmadaBattle.GoldShipHearts, After(4).Hearts);
        }

        [Test]
        public void EachPirateShipIsStrongerThanTheLast()
        {
            for (int i = 0; i < 12; i++)
                Assert.Greater(BlockArmadaBattle.StrengthOf(i + 1), BlockArmadaBattle.StrengthOf(i));
            Assert.AreEqual(BlockArmadaBattle.FoeKinds - 1, After(12).FoeKind);
        }

        [Test]
        public void AShipSinksOnce()
        {
            BlockArmadaBattle battle = After(0);
            Assert.IsFalse(battle.Hit(battle.FoeLeft - 1));
            Assert.IsTrue(battle.Hit(3));
            Assert.AreEqual(0, battle.FoeLeft);
            Assert.IsFalse(battle.Hit(1));
        }

        [Test]
        public void OurShipSinksWithoutHearts()
        {
            BlockArmadaBattle battle = After(0);
            battle.Lose(BlockArmadaBattle.StartHearts - 1);
            Assert.IsTrue(battle.InDanger);
            Assert.IsFalse(battle.IsLost);
            battle.Lose(5);
            Assert.AreEqual(0, battle.Hearts);
            Assert.IsTrue(battle.IsLost);
            Assert.IsFalse(battle.InDanger);
            battle.Heal(BlockArmadaBattle.ReviveHearts);
            Assert.AreEqual(BlockArmadaBattle.ReviveHearts, battle.Hearts);
        }

        [Test]
        public void HeartsNeverGoAboveTheMostAndASunkShipGivesOneBack()
        {
            BlockArmadaBattle battle = After(0);
            battle.Heal(3);
            Assert.AreEqual(battle.MostHearts, battle.Hearts);
            battle.Lose(2);
            SinkOne(battle);
            Assert.AreEqual(battle.MostHearts - 1, battle.Hearts);
        }

        [Test]
        public void ThePiratesAimSoonerEachWave()
        {
            Assert.AreEqual(16f, After(0).ShotGap(0.0), 1e-4);
            Assert.AreEqual(22f, After(0).ShotGap(1.0), 1e-4);
            Assert.AreEqual(16f * 0.6f, After(5).ShotGap(0.0), 1e-4);
            Assert.AreEqual(After(5).ShotGap(0.5), After(20).ShotGap(0.5), 1e-4);
        }

        [Test]
        public void GoesOnFromWhereItStoodWithTheShotsInTheAirLanded()
        {
            BlockArmadaBattle went = After(2);
            went.Tick(33f);
            went.Lose(2);
            went.Hit(4);
            var saved = new SavedPirateGame();
            went.Save(saved, 3);
            var back = new BlockArmadaBattle();
            back.Restore(saved);
            Assert.IsTrue(saved.battle);
            Assert.AreEqual(33f, back.Played);
            Assert.AreEqual(went.Hearts, back.Hearts);
            Assert.AreEqual(2, back.Sunk);
            Assert.AreEqual(went.FoeLeft - 3, back.FoeLeft);

            saved.hearts = 99;                      // the settings changed meanwhile
            saved.foeLeft = 999;
            back.Restore(saved);
            Assert.AreEqual(back.MostHearts, back.Hearts);
            Assert.AreEqual(back.FoeMost, back.FoeLeft);
        }

        [Test]
        public void HourglassesAreDealtOnlyInTheBattleAndCountedWhenCleared()
        {
            CollectionAssert.DoesNotContain(BlockArmadaSpecialRules.DealPool, BlockArmadaSpecial.Hourglass);
            CollectionAssert.Contains(BlockArmadaSpecialRules.DealPoolWithHourglass, BlockArmadaSpecial.Hourglass);

            var sp = new BlockArmadaSpecial[8, 8];
            sp[2, 0] = BlockArmadaSpecial.Hourglass;
            var clear = new bool[8, 8];
            for (int x = 0; x < 8; x++) clear[x, 0] = true;
            BlockArmadaSpecialRules.Expand(sp, clear, out int hourglasses);
            Assert.AreEqual(1, hourglasses);
        }
    }
}
