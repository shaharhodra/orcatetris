using System;
using System.Collections.Generic;

/// <summary>
/// The shark, chains and blocked shots of Pirate mode, kept free of Unity so they can be tested. Times
/// are seconds of play (standing still while a popup is up). When the pirates fire is in BlockArmadaBattle.
///
/// The shark comes first at 80 s, then every 45 to 60 s, sooner each wave: a plain gem turns into a
/// shark with a count of 6 (down to 4 in later waves) that goes down with every piece placed. Clear it
/// before it reaches 0, or it bites a heart off our ship.
/// </summary>
public static class BlockArmadaEnemyRules
{
    public static float FirstSharkAt => GameSettings.GetFloat(RemoteConfigKeys.BaFirstSharkAt);
    public static float SharkRetry => GameSettings.GetFloat(RemoteConfigKeys.BaSharkRetry);          // no room for a shark yet: try again soon
    public static int SharkMinGems => GameSettings.GetInt(RemoteConfigKeys.BaSharkMinGems);
    public static int BlockedPoints => GameSettings.GetInt(RemoteConfigKeys.BaBlockedPoints);

    /// <summary>What a wave makes of the seconds between attacks.</summary>
    public static float WaveFactor(int wave) => Math.Max(0.2f, 1f - GameSettings.GetFloat(RemoteConfigKeys.BaWaveSpeedUp) * Math.Max(0, wave));

    /// <summary>Seconds to the next shark, for a roll in [0, 1).</summary>
    public static float SharkGap(double roll, int wave) => (float)(GameSettings.GetDouble(RemoteConfigKeys.BaSharkGapMin) + GameSettings.GetDouble(RemoteConfigKeys.BaSharkGapRandom) * roll) * WaveFactor(wave);

    /// <summary>How many pieces a new shark waits before it bites.</summary>
    public static int SharkCount(int wave) => Math.Max(4, 6 - Math.Max(0, wave) / 2);

    /// <summary>
    /// Chains take the hit instead of their gems: every chained cell in <paramref name="clear"/> is
    /// taken out of it and unchained. Both arrays are indexed [x, y]. Returns the cells unchained.
    /// </summary>
    public static List<(int x, int y)> ApplyChains(bool[,] clear, bool[,] chained)
    {
        var broken = new List<(int x, int y)>();
        for (int x = 0; x < clear.GetLength(0); x++)
            for (int y = 0; y < clear.GetLength(1); y++)
            {
                if (!clear[x, y] || !chained[x, y]) continue;
                clear[x, y] = false;
                chained[x, y] = false;
                broken.Add((x, y));
            }
        return broken;
    }
}
