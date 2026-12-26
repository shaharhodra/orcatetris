using System.Collections.Generic;
using NUnit.Framework;

namespace OrcaTetris.Adventure.Tests
{
    /// <summary>Pirate mode brings new things in gently: few a game, and play between them.</summary>
    public class BlockArmadaPaceTests
    {
        private static readonly BlockArmadaSpecial[] Pool = BlockArmadaSpecialRules.Pool(withHourglass: true, withChest: true);

        private static HashSet<string> Everything() => new HashSet<string>(BlockArmadaTutorialRules.Cards.Keys);

        [Test]
        public void NewThingsComeFortySecondsApartAndTwoAGame()
        {
            var pace = new BlockArmadaPace(new HashSet<string>());
            Assert.IsTrue(pace.MayCome("bomb", 10f));
            pace.Came("bomb", 10f);
            Assert.IsTrue(pace.MayCome("bomb", 11f));       // met: comes again freely
            Assert.IsFalse(pace.MayCome("skull", 49f));     // enemies are new things too
            Assert.IsTrue(pace.MayCome("skull", 50f));
            pace.Came("skull", 50f);
            Assert.IsFalse(pace.MayCome("tide", 500f));     // the third waits for the next game
            pace.Reset();
            Assert.IsTrue(pace.MayCome("tide", 0f));
        }

        [Test]
        public void NothingNewWhileADemonstrationIsDueOrJustShown()
        {
            var pace = new BlockArmadaPace(new HashSet<string> { "bomb" });
            Assert.IsFalse(pace.MayCome("star", 100f, demoDue: true));
            Assert.IsTrue(pace.MayCome("bomb", 100f, demoDue: true));
            pace.Demonstrated(100f);
            Assert.IsFalse(pace.MayCome("star", 139f));
            Assert.IsTrue(pace.MayCome("star", 140f));
        }

        [Test]
        public void AGameHoldsFourKindsOfPowersAndAnyEnemy()
        {
            var pace = new BlockArmadaPace(Everything());
            foreach (string key in new[] { "bomb", "anchor", "tide", "star" }) pace.Came(key, 0f);
            Assert.IsFalse(pace.MayCome("chest", 100f));
            Assert.IsFalse(pace.MayCome("orcaA", 100f));
            Assert.IsTrue(pace.MayCome("tide", 100f));
            Assert.IsTrue(pace.MayCome("shark", 100f));
        }

        [Test]
        public void AnotherSpecialComesInsteadOfOneThatMayNot()
        {
            var pace = new BlockArmadaPace(new HashSet<string>());
            Assert.AreEqual(BlockArmadaSpecial.Star, pace.Settle(BlockArmadaSpecial.Star, Pool, 0.5, 10f, false, true));
            pace.Came("star", 10f);
            for (double roll = 0; roll < 1; roll += 0.1)
                Assert.AreEqual(BlockArmadaSpecial.Star, pace.Settle(BlockArmadaSpecial.Tide, Pool, roll, 20f, false, true));
            Assert.AreEqual(BlockArmadaSpecial.None, pace.Settle(BlockArmadaSpecial.None, Pool, 0.5, 20f, false, true));

            var fresh = new BlockArmadaPace(new HashSet<string>());
            Assert.AreEqual(BlockArmadaSpecial.None, fresh.Settle(BlockArmadaSpecial.Tide, Pool, 0.5, 20f, true, true));
        }

        [Test]
        public void AChestNeverComesInsteadWhileOneIsInPlay()
        {
            var pace = new BlockArmadaPace(new HashSet<string> { "chest" });
            Assert.AreEqual(BlockArmadaSpecial.Chest, pace.Settle(BlockArmadaSpecial.Tide, Pool, 0.5, 0f, true, true));
            Assert.AreEqual(BlockArmadaSpecial.None, pace.Settle(BlockArmadaSpecial.Tide, Pool, 0.5, 0f, true, false));
        }
    }
}
