using System;

/// <summary>
/// Block Armada's clock and waves, more generous than the HTML game (60 s, 15%, 3 s), kept free of Unity so they can be tested.
/// Used in Classic only.
///
///   the clock starts at 90 s and never goes above it
///   every 30 s of play is a new wave, up to wave 6; each wave drains the clock 10% faster
///   clearing lines gives back 4 s a line, clearing the board 5 s, an hourglass 10 s
///   at 0 s the game is over
/// </summary>
public sealed class BlockArmadaClock
{
    public static float Total => GameSettings.GetFloat(RemoteConfigKeys.BaClockSeconds);
    public static float WaveSeconds => GameSettings.GetFloat(RemoteConfigKeys.BaWaveSeconds);
    public static int MaxWave => GameSettings.GetInt(RemoteConfigKeys.BaMaxWave);              // 0-based: waves 1 to 6
    public static float DrainPerWave => GameSettings.GetFloat(RemoteConfigKeys.BaDrainPerWave);
    public static float SecondsPerLine => GameSettings.GetFloat(RemoteConfigKeys.BaSecondsPerLine);
    public static float BoardClearSeconds => GameSettings.GetFloat(RemoteConfigKeys.BaBoardClearSeconds);
    public static float HourglassSeconds => GameSettings.GetFloat(RemoteConfigKeys.BaHourglassSeconds);

    /// <summary>From this part of the time down, time is short.</summary>
    public const float DangerFraction = 0.25f;

    public float Left { get; private set; } = Total;
    public float Played { get; private set; }
    /// <summary>0-based wave; shown to players as Wave + 1.</summary>
    public int Wave { get; private set; }
    public bool IsOut => Left <= 0f;
    public float Fraction => Left / Total;

    public void Reset()
    {
        Left = Total;
        Played = 0f;
        Wave = 0;
    }

    /// <summary>Goes on with a game left in the middle.</summary>
    public void Resume(float left, float played, int wave)
    {
        Left = Math.Min(Total, left);
        Played = played;
        Wave = Math.Max(0, Math.Min(MaxWave, wave));
    }

    /// <summary>Runs the clock for dt seconds. Returns true when a new wave starts.</summary>
    public bool Tick(float dt)
    {
        if (IsOut || dt <= 0f) return false;
        Played += dt;
        Left = Math.Max(0f, Left - dt * (1f + DrainPerWave * Wave));
        int wave = Math.Min(MaxWave, (int)(Played / WaveSeconds));
        if (wave <= Wave) return false;
        Wave = wave;
        return true;
    }

    public void Add(float seconds)
    {
        if (IsOut || seconds <= 0f) return;
        Left = Math.Min(Total, Left + seconds);
    }

    /// <summary>Takes time off (a shark bite); it stops just short of 0 so the next tick ends the game.</summary>
    public void Take(float seconds)
    {
        if (IsOut || seconds <= 0f) return;
        Left = Math.Max(0.05f, Left - seconds);
    }

    /// <summary>Time given back for one move's clear.</summary>
    public static float BonusFor(int lines, bool boardCleared, int hourglasses)
    {
        float s = Math.Max(0, lines) * SecondsPerLine + Math.Max(0, hourglasses) * HourglassSeconds;
        if (boardCleared) s += BoardClearSeconds;
        return s;
    }

    /// <summary>The clock as m:ss, rounding up like the HTML game.</summary>
    public static string Format(float seconds)
    {
        int s = (int)Math.Ceiling(Math.Max(0f, seconds));
        return (s / 60) + ":" + (s % 60).ToString("00");
    }
}
