using NUnit.Framework;

namespace OrcaTetris.Adventure.Tests
{
    /// <summary>Block Armada's treasure chest and save box follow the HTML game's rules.</summary>
    public class BlockArmadaHoldRulesTests
    {
        [Test]
        public void TheFirstChestComesByTheSeventhTray()
        {
            Assert.AreEqual(BlockArmadaSpecial.None,
                BlockArmadaHoldRules.Deal(6, 0.99, 0.0, true, false, chestAllowed: true, chestDealtBefore: false));
            Assert.AreEqual(BlockArmadaSpecial.Chest,
                BlockArmadaHoldRules.Deal(7, 0.99, 0.0, true, false, chestAllowed: true, chestDealtBefore: false));
            Assert.AreEqual(BlockArmadaSpecial.None,
                BlockArmadaHoldRules.Deal(7, 0.99, 0.0, true, false, chestAllowed: true, chestDealtBefore: true));
        }

        [Test]
        public void OnlyOneChestOrBoxAtATime()
        {
            // The last pick in the pool is a chest; with one already in play a bomb comes instead.
            Assert.AreEqual(BlockArmadaSpecial.Chest,
                BlockArmadaHoldRules.Deal(3, 0.0, 0.999, true, false, chestAllowed: true, chestDealtBefore: true));
            Assert.AreEqual(BlockArmadaSpecial.Bomb,
                BlockArmadaHoldRules.Deal(3, 0.0, 0.999, true, false, chestAllowed: false, chestDealtBefore: true));
            Assert.AreEqual(BlockArmadaSpecial.None,
                BlockArmadaHoldRules.Deal(9, 0.99, 0.0, true, false, chestAllowed: false, chestDealtBefore: false));
        }

        [Test]
        public void WithoutTheOtherSpecialsOnlyChestsAreDealt()
        {
            Assert.AreEqual(BlockArmadaSpecial.None,
                BlockArmadaHoldRules.Deal(3, 0.0, 0.0, false, false, chestAllowed: true, chestDealtBefore: true));
            Assert.AreEqual(BlockArmadaSpecial.Chest,
                BlockArmadaHoldRules.Deal(3, 0.0, 0.999, false, false, chestAllowed: true, chestDealtBefore: true));
        }

        [Test]
        public void TheChestPoolHasTwoChests()
        {
            var pool = BlockArmadaSpecialRules.Pool(withHourglass: true, withChest: true);
            Assert.AreEqual(9, pool.Length);
            Assert.AreEqual(2, System.Array.FindAll(pool, s => s == BlockArmadaSpecial.Chest).Length);
        }

        [Test]
        public void ClearingAChestIsCounted()
        {
            var specials = new BlockArmadaSpecial[8, 8];
            var clear = new bool[8, 8];
            specials[2, 4] = BlockArmadaSpecial.Chest;
            for (int x = 0; x < 8; x++) clear[x, 4] = true;
            BlockArmadaSpecialRules.Expand(specials, clear, out _, out int chests);
            Assert.AreEqual(1, chests);
        }

        [Test]
        public void TheBoxGivesAMoveWhileItsPieceFitsOrItCanTakeTheLastPiece()
        {
            Assert.IsTrue(BlockArmadaHoldRules.BoxGivesMove(true, true, true, 2));
            Assert.IsFalse(BlockArmadaHoldRules.BoxGivesMove(true, true, false, 2));
            Assert.IsTrue(BlockArmadaHoldRules.BoxGivesMove(true, false, false, 1));
            Assert.IsFalse(BlockArmadaHoldRules.BoxGivesMove(true, false, false, 2));
            Assert.IsFalse(BlockArmadaHoldRules.BoxGivesMove(false, false, false, 1));
        }
    }
}
