using System;
using System.Collections.Generic;

/// <summary>
/// Block Armada's enemies, as in the HTML game, kept free of Unity so they can be tested. Used in
/// Classic only. Times are seconds of play
/// (the clock standing still while a popup is up).
///
/// The pirates fire first at 45 s, then every 24 to 34 s, sooner each wave. A shot aims at a cell
/// for 2 s first. Most shots are cannonballs at an empty cell: cover the cell in time and the shot
/// is BLOCKED (20 points), or a skull block lands there. With 8 plain gems or more, 4 shots in 10
/// lock a gem in chains instead: clearing its line breaks the chain and leaves the gem, clearing
/// it again clears it.
///
/// The shark (only with the timer on) comes first at 80 s, then every 45 to 60 s, sooner each wave:
/// a plain gem turns into a shark with a count of 6 (down to 4 in later waves) that goes down with
/// every piece placed. Clear it before it reaches 0, or it bites 10 s off the clock.
/// </summary>
public static class BlockArmadaEnemyRules
{
    public static float FirstPirateAt => GameSettings.GetFloat(RemoteConfigKeys.BaFirstPirateAt);
    public static float FirstSharkAt => GameSettings.GetFloat(RemoteConfigKeys.BaFirstSharkAt);
    public static float SharkRetry => GameSettings.GetFloat(RemoteConfigKeys.BaSharkRetry);          // no room for a shark yet: try again soon
    public static float ShotFiresAfter => GameSettings.GetFloat(RemoteConfigKeys.BaShotFiresAfter);
    public static float ShotLandsAfter => GameSettings.GetFloat(RemoteConfigKeys.BaShotLandsAfter);
    public static int ChainMinGems => GameSettings.GetInt(RemoteConfigKeys.BaChainMinGems);
    public static double ChainChance => GameSettings.GetDouble(RemoteConfigKeys.BaChainChance);
    public static int SharkMinGems => GameSettings.GetInt(RemoteConfigKeys.BaSharkMinGems);
    public static int BlockedPoints => GameSettings.GetInt(RemoteConfigKeys.BaBlockedPoints);
    public static float BiteSeconds => GameSettings.GetFloat(RemoteConfigKeys.BaBiteSeconds);

    private static float WaveFactor(int wave) => Math.Max(0.2f, 1f - GameSettings.GetFloat(RemoteConfigKeys.BaWaveSpeedUp) * Math.Max(0, wave));

    /// <summary>Seconds to the next pirate shot, for a roll in [0, 1).</summary>
    public static float PirateGap(double roll, int wave) => (float)(GameSettings.GetDouble(RemoteConfigKeys.BaPirateGapMin) + GameSettings.GetDouble(RemoteConfigKeys.BaPirateGapRandom) * roll) * WaveFactor(wave);

    /// <summary>Seconds to the next shark, for a roll in [0, 1).</summary>
    public static float SharkGap(double roll, int wave) => (float)(GameSettings.GetDouble(RemoteConfigKeys.BaSharkGapMin) + GameSettings.GetDouble(RemoteConfigKeys.BaSharkGapRandom) * roll) * WaveFactor(wave);

    /// <summary>A chain shot needs enough plain gems on the board; otherwise it is a cannonball.</summary>
    public static bool ShotIsChain(int plainGems, double roll) => plainGems >= ChainMinGems && roll < ChainChance;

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
