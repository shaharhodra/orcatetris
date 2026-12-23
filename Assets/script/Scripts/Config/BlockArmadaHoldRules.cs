/// <summary>
/// Block Armada's treasure chest and save box, as in the HTML game, kept free of Unity so they can
/// be tested. Used in Classic only.
///
/// A chest is a special tile. The first one comes on the 7th tray at the latest; after that chests
/// come with the other specials (two in the pool). Only one chest or box at a time. Clearing the
/// chest opens a save box under the tray: drop a piece in it to keep it for later, then take it
/// out and play it. One use: the box goes once its piece is played.
/// </summary>
public static class BlockArmadaHoldRules
{
    public static int ForceChestTray => GameSettings.GetInt(RemoteConfigKeys.BaForceChestTray);

    /// <summary>
    /// The special for a fresh tray (or None). <paramref name="chestAllowed"/>: no box is open and
    /// no chest is in play. <paramref name="specialTiles"/>: the other specials are on too; without
    /// them only chests are dealt.
    /// </summary>
    public static BlockArmadaSpecial Deal(int trayNumber, double dealRoll, double pickRoll,
        bool specialTiles, bool timer, bool chestAllowed, bool chestDealtBefore, int forceTray = -1)
    {
        if (forceTray < 0) forceTray = ForceChestTray;
        if (chestAllowed && !chestDealtBefore && trayNumber >= forceTray)
            return BlockArmadaSpecial.Chest;
        if (!BlockArmadaSpecialRules.ShouldDeal(trayNumber, dealRoll))
            return BlockArmadaSpecial.None;
        BlockArmadaSpecial pick = BlockArmadaSpecialRules.Pick(pickRoll, timer, withChest: true);
        if (pick == BlockArmadaSpecial.Chest && !chestAllowed) pick = BlockArmadaSpecial.Bomb;
        if (!specialTiles && pick != BlockArmadaSpecial.Chest) return BlockArmadaSpecial.None;
        return pick;
    }

    /// <summary>
    /// Whether the save box still gives the player a move when the tray has none: the saved piece
    /// fits somewhere, or the box is empty and holds the last tray piece (which deals a new tray).
    /// </summary>
    public static bool BoxGivesMove(bool boxOpen, bool hasPiece, bool pieceFits, int trayPieces) =>
        boxOpen && (hasPiece ? pieceFits : trayPieces == 1);
}
