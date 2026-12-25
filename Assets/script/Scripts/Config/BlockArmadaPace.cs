using System;
using System.Collections.Generic;

/// <summary>
/// How gently Pirate mode brings its tiles and enemies in, kept free of Unity so it can be tested.
///
/// What this player has not met yet comes a little at a time: at most 2 new things a game, with at
/// least 40 seconds of play between them, and none while a demonstration (the save box, the orca) is
/// on its way. What the player knows comes freely, but one game holds at most 4 kinds of power-ups.
/// All three numbers are in Remote Config (ba_new_per_game, ba_new_gap_seconds, ba_kinds_per_game).
/// </summary>
public sealed class BlockArmadaPace
{
    public static int NewPerGame => GameSettings.GetInt(RemoteConfigKeys.BaNewPerGame);
    public static float NewGapSeconds => GameSettings.GetFloat(RemoteConfigKeys.BaNewGapSeconds);
    public static int KindsPerGame => GameSettings.GetInt(RemoteConfigKeys.BaKindsPerGame);

    private readonly ISet<string> seen;                               // cards this player has been shown
    private readonly HashSet<string> met = new HashSet<string>();     // new things that came in this game
    private readonly HashSet<string> kinds = new HashSet<string>();   // kinds of power-ups in this game
    private float? lastNewAt;

    public BlockArmadaPace(ISet<string> seen) { this.seen = seen; }

    /// <summary>A new game.</summary>
    public void Reset()
    {
        met.Clear();
        kinds.Clear();
        lastNewAt = null;
    }

    public void Save(SavedPirateGame game)
    {
        game.met = new List<string>(met);
        game.kinds = new List<string>(kinds);
        game.anyNew = lastNewAt.HasValue;
        game.lastNewAt = lastNewAt ?? 0f;
    }

    /// <summary>Goes on with a game left in the middle.</summary>
    public void Restore(SavedPirateGame game)
    {
        Reset();
        met.UnionWith(game.met);
        kinds.UnionWith(game.kinds);
        if (game.anyNew) lastNewAt = game.lastNewAt;
    }

    /// <summary>Enough play since the last new thing or demonstration.</summary>
    public bool Rested(float now) => !lastNewAt.HasValue || now - lastNewAt.Value >= NewGapSeconds;

    /// <summary>Whether this tile or enemy (a tutorial card's key) may come now.</summary>
    public bool MayCome(string key, float now, bool demoDue = false)
    {
        bool isNew = !seen.Contains(key) && !met.Contains(key);
        if (isNew && (demoDue || met.Count >= NewPerGame || !Rested(now))) return false;
        return !IsPower(key) || kinds.Contains(key) || kinds.Count < KindsPerGame;
    }

    /// <summary>It came.</summary>
    public void Came(string key, float now)
    {
        if (IsPower(key)) kinds.Add(key);
        if (!seen.Contains(key) && met.Add(key)) lastNewAt = now;
    }

    /// <summary>A demonstration was shown: the next new thing waits its time from here.</summary>
    public void Demonstrated(float now) => lastNewAt = now;

    /// <summary>
    /// The special to deal: the one picked if it may come, otherwise one from the pool that may, for a
    /// roll in [0, 1); None when nothing may.
    /// </summary>
    public BlockArmadaSpecial Settle(BlockArmadaSpecial picked, IEnumerable<BlockArmadaSpecial> pool, double roll,
        float now, bool demoDue, bool chestAllowed)
    {
        bool May(BlockArmadaSpecial s) => (s != BlockArmadaSpecial.Chest || chestAllowed) &&
                                          MayCome(BlockArmadaTutorialRules.KeyFor(s), now, demoDue);
        if (picked == BlockArmadaSpecial.None || May(picked)) return picked;
        var left = new List<BlockArmadaSpecial>();
        foreach (BlockArmadaSpecial s in pool) if (May(s)) left.Add(s);
        return left.Count == 0 ? BlockArmadaSpecial.None : left[Math.Max(0, Math.Min(left.Count - 1, (int)(roll * left.Count)))];
    }

    private static bool IsPower(string key) =>
        BlockArmadaTutorialRules.Cards.TryGetValue(key, out BlockArmadaTutorialRules.Card card) && card.Good;
}
