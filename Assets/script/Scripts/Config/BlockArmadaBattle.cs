using System;

/// <summary>
/// The battle between our ship and the pirates' in Pirate mode, kept free of Unity so it can be tested.
///
///   every line cleared fires all our guns once, and a combo adds up to 3 more shots
///   a pirate ship that runs out of strength sinks, a stronger one comes with a new wave, and our
///   ship grows: one gun, two, three, fire shot (2 a hit), the gold ship (3 a hit and more hearts)
///   from time to time the pirates aim at us; a line cleared before they fire stops the shot,
///   otherwise it costs a heart
///   without hearts our ship sinks. There is no clock: a run ends there, or when no piece fits
/// </summary>
public sealed class BlockArmadaBattle
{
    /// <summary>What each pirate ship takes before it sinks; after the last one they come back stronger.</summary>
    private static readonly int[] FoeStrength = { 6, 9, 16, 32, 54 };
    private const float StrongerEachTime = 0.4f;
    private const int MostExtraShots = 3, TopWave = 5;

    public const int TopLevel = 4;
    /// <summary>The different pirate ships there are.</summary>
    public const int FoeKinds = 5;
    /// <summary>Points for a sunk ship, times its wave.</summary>
    public const int SunkPoints = 100;

    public static int StartHearts => GameSettings.GetInt(RemoteConfigKeys.BaShipHearts);
    public static int GoldShipHearts => GameSettings.GetInt(RemoteConfigKeys.BaGoldShipHearts);
    public static int ReviveHearts => GameSettings.GetInt(RemoteConfigKeys.BaReviveHearts);
    public static float AimSeconds => GameSettings.GetFloat(RemoteConfigKeys.BaAimSeconds);
    public static float FirstShotAt => GameSettings.GetFloat(RemoteConfigKeys.BaFirstShotAt);

    /// <summary>Seconds of play, standing still while a popup is up.</summary>
    public float Played { get; private set; }
    /// <summary>How many pirate ships we sank.</summary>
    public int Sunk { get; private set; }
    public int Hearts { get; private set; }
    /// <summary>What is left of the pirates' ship.</summary>
    public int FoeLeft { get; private set; }

    public BlockArmadaBattle() => Reset();

    /// <summary>0-based, for what gets harder with it; shown to players as Sunk + 1.</summary>
    public int Wave => Math.Min(TopWave, Sunk);
    /// <summary>Our ship's level, 0 to TopLevel.</summary>
    public int Level => Math.Min(TopLevel, Sunk);
    /// <summary>Which of the pirate ships is here, 0 to FoeKinds - 1.</summary>
    public int FoeKind => Math.Min(FoeKinds - 1, Sunk);
    public int MostHearts => StartHearts + (Level >= TopLevel ? GoldShipHearts : 0);
    public int FoeMost => StrengthOf(Sunk);
    public bool IsLost => Hearts <= 0;
    public bool FoeIsSunk => FoeLeft <= 0;
    /// <summary>One more hit sinks us.</summary>
    public bool InDanger => Hearts == 1;

    public static int GunsAt(int level) => Math.Min(3, level + 1);
    public static int DamageAt(int level) => level >= 4 ? 3 : level == 3 ? 2 : 1;

    public static int StrengthOf(int sunkBefore)
    {
        int last = FoeStrength.Length - 1;
        float s = FoeStrength[Math.Min(last, sunkBefore)] * (1f + StrongerEachTime * Math.Max(0, sunkBefore - last));
        return Math.Max(1, (int)Math.Round(s * GameSettings.GetFloat(RemoteConfigKeys.BaFoeStrength)));
    }

    /// <summary>How many shots a move fires; streak is 1 for a clear that follows a miss.</summary>
    public int ShotsFor(int lines, int streak) =>
        lines <= 0 ? 0 : lines * GunsAt(Level) + Math.Max(0, Math.Min(MostExtraShots, streak - 1));

    /// <summary>Seconds until the pirates aim again, for a roll in [0, 1).</summary>
    public float ShotGap(double roll) => (float)(GameSettings.GetDouble(RemoteConfigKeys.BaShotGapMin) +
        GameSettings.GetDouble(RemoteConfigKeys.BaShotGapRandom) * roll) * BlockArmadaEnemyRules.WaveFactor(Wave);

    public void Reset()
    {
        Played = 0f;
        Sunk = 0;
        Hearts = MostHearts;
        FoeLeft = FoeMost;
    }

    public void Tick(float dt) { if (dt > 0f) Played += dt; }

    /// <summary>One of our shots lands. Returns true when it sinks them.</summary>
    public bool Hit(int damage)
    {
        if (FoeIsSunk || damage <= 0) return false;
        FoeLeft = Math.Max(0, FoeLeft - damage);
        return FoeIsSunk;
    }

    /// <summary>The next pirate ship comes: a new wave, and our ship grows and gets a heart back.</summary>
    public void NextFoe()
    {
        int before = MostHearts;
        Sunk++;
        FoeLeft = FoeMost;
        if (!IsLost) Heal(1 + MostHearts - before);
    }

    public void Heal(int hearts) => Hearts = Math.Min(MostHearts, Hearts + Math.Max(0, hearts));
    public void Lose(int hearts) => Hearts = Math.Max(0, Hearts - Math.Max(0, hearts));

    // ---- a game left in the middle ----

    /// <summary>Keeps the battle as it will be once the shots in the air have landed.</summary>
    public void Save(SavedPirateGame game, int damageInTheAir)
    {
        game.battle = true;
        game.timePlayed = Played;
        game.sunk = Sunk;
        game.hearts = Hearts;
        game.foeLeft = Math.Max(0, FoeLeft - damageInTheAir);
    }

    public void Restore(SavedPirateGame game)
    {
        Played = Math.Max(0f, game.timePlayed);
        Sunk = Math.Max(0, game.sunk);
        Hearts = Math.Max(0, Math.Min(MostHearts, game.hearts));
        FoeLeft = Math.Max(0, Math.Min(FoeMost, game.foeLeft));
    }
}
