using System;

/// <summary>
/// What a move earns and what is said about it in the plain Classic (Pirate mode has its own
/// scoring and words: BlockArmadaScoreRules and BlockArmadaWordRules).
///
/// The combo counts clearing moves in a row. Up to two placements without a clear are forgiven;
/// the third, a whole tray, ends it. It pays quietly on every step, and is said only now and then.
/// </summary>
public static class ClassicMoveRules
{
    public const string CleanSweep = "CLEAN SWEEP!", NewBest = "NEW BEST!";

    /// <summary>This many placements in a row without a clear end the combo.</summary>
    public const int MissesThatEndCombo = 3;

    /// <summary>How many rising notes there are (BlockArmadaSounds "rise0" and on).</summary>
    public const int RisingNotes = 8;

    /// <summary>What a clear's points are multiplied by: more for each clearing move in a row, up to a limit.</summary>
    public static double ComboBonus(int combo) =>
        1.0 + Math.Min(Math.Max(0, combo - 1), GameSettings.GetInt(RemoteConfigKeys.ClassicComboMaxSteps)) *
        GameSettings.GetDouble(RemoteConfigKeys.ClassicComboStep);

    /// <summary>The points of a clear, without the placed blocks. combo counts this move too.</summary>
    public static int ClearPoints(int cells, int pointsPerCell, int combo, bool boardCleared)
    {
        if (cells <= 0) return 0;
        int points = (int)Math.Round(cells * pointsPerCell * ComboBonus(combo), MidpointRounding.AwayFromZero);
        return boardCleared ? points + GameSettings.GetInt(RemoteConfigKeys.ClassicBoardClearBonus) : points;
    }

    /// <summary>The combos worth a word: 3, 5, and then every fifth.</summary>
    public static bool IsMilestone(int combo) => combo == 3 || combo >= 5 && combo % 5 == 0;

    /// <summary>The one word for a move, or null for none: the rarest thing that happened.</summary>
    public static string WordFor(int lines, int combo, bool boardCleared, bool newBest)
    {
        if (boardCleared) return CleanSweep;
        if (newBest) return NewBest;
        if (lines <= 0) return null;
        if (IsMilestone(combo)) return "COMBO " + combo;
        return lines >= 3 ? "AMAZING!" : lines == 2 ? "GREAT!" : null;
    }

    /// <summary>The note of a clear: one step higher for each clearing move in a row, then it stays at the top.</summary>
    public static string RisingNote(int combo) => "rise" + (Math.Min(Math.Max(combo, 1), RisingNotes) - 1);
}
