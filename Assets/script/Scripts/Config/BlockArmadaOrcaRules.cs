using System;

/// <summary>
/// Block Armada's orca, as in the HTML game, kept free of Unity so it can be tested. Used in
/// Classic only.
///
/// Three A tiles are dealt one at a time (never two in play): from the 6th tray, 15% of trays,
/// and the first one by the 10th tray at the latest. Clearing all three spells ORCAAA and calls
/// the orca, once per game. Tap her, pick a spot: she smashes two rows and two columns there,
/// sets off the specials she hits, gives 20 points a block plus 100, mends our ship and spoils
/// the pirates' aim. The battle stands still while you aim.
/// </summary>
public static class BlockArmadaOrcaRules
{
    public const int Letters = 3;
    public static int FirstLetterTray => GameSettings.GetInt(RemoteConfigKeys.BaOrcaFirstLetterTray);
    public static int ForceLetterTray => GameSettings.GetInt(RemoteConfigKeys.BaOrcaForceLetterTray);
    public static double LetterChance => GameSettings.GetDouble(RemoteConfigKeys.BaOrcaLetterChance);
    public static int PointsPerBlock => GameSettings.GetInt(RemoteConfigKeys.BaOrcaPointsPerBlock);
    public static int StrikeBonus => GameSettings.GetInt(RemoteConfigKeys.BaOrcaStrikeBonus);

    /// <summary>
    /// Whether a fresh tray gets the next A tile. <paramref name="collected"/>: A tiles cleared so
    /// far; <paramref name="live"/>: A tiles in the tray or on the board; <paramref name="chestForced"/>:
    /// this tray must deal the first chest, which comes first.
    /// </summary>
    public static bool DealLetter(int trayNumber, double roll, bool used, bool ready, int collected, int live,
        bool letterDealtBefore, bool chestForced, int firstTray = -1)
    {
        if (firstTray < 0) firstTray = FirstLetterTray;
        bool allowed = !used && !ready && collected + live < Letters && live == 0;
        if (!allowed || trayNumber < firstTray || chestForced) return false;
        bool forced = trayNumber >= ForceLetterTray && collected == 0 && !letterDealtBefore;
        return forced || roll < LetterChance;
    }

    /// <summary>The A tile to deal next: each of the three looks different.</summary>
    public static BlockArmadaSpecial Letter(int collected) =>
        BlockArmadaSpecial.OrcaA1 + Math.Min(Letters - 1, Math.Max(0, collected));

    public static bool IsLetter(BlockArmadaSpecial s) =>
        s == BlockArmadaSpecial.OrcaA1 || s == BlockArmadaSpecial.OrcaA2 || s == BlockArmadaSpecial.OrcaA3;

    /// <summary>
    /// The cells the orca smashes for an aimed cell: the two rows and two columns starting there,
    /// moved in from the far edges. Indexed [x, y].
    /// </summary>
    public static bool[,] Cross(int x, int y, int width, int height)
    {
        int x0 = Math.Max(0, Math.Min(x, width - 2)), y0 = Math.Max(0, Math.Min(y, height - 2));
        var hit = new bool[width, height];
        for (int i = 0; i < width; i++) { hit[i, y0] = true; hit[i, y0 + 1] = true; }
        for (int j = 0; j < height; j++) { hit[x0, j] = true; hit[x0 + 1, j] = true; }
        return hit;
    }

    /// <summary>Points for a strike that cleared this many blocks, doubled for each starfish hit.</summary>
    public static int StrikePoints(int blocks, int stars = 0) =>
        (PointsPerBlock * Math.Max(0, blocks) + StrikeBonus) * (1 << Math.Max(0, Math.Min(stars, 10)));
}
