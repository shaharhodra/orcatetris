using System;

/// <summary>
/// How a combo grows, the same in Pirate mode and the plain Classic: each clearing move in a row
/// has a fuller sound, and the higher the combo the stronger its word, colour and call.
/// </summary>
public static class ComboLadder
{
    /// <summary>The highest tier: 0 from 2 in a row, 1 from 3, 2 from 5, 3 from 10, 4 from 15.</summary>
    public const int TopTier = 4;

    /// <summary>How many step sounds are climbed once; after them the last <see cref="TopSounds"/> take turns.</summary>
    public const int Climb = 8, TopSounds = 3;

    private static readonly string[] Ranks = { null, "YO HO!", "FIRE!", "KRAKEN!", "LEGEND!" };
    private static readonly string[][] Calls =
    {
        new[] { "voice_combo", "voice_combo_2" },
        new[] { "voice_yoho_1", "voice_yoho_2" },
        new[] { "voice_fire_1", "voice_fire_2" },
        new[] { "voice_kraken_1", "voice_kraken_2" },
        new[] { "voice_legend_1", "voice_legend_2" },
    };

    public static int Tier(int combo) => combo >= 15 ? 4 : combo >= 10 ? 3 : combo >= 5 ? 2 : combo >= 3 ? 1 : 0;

    /// <summary>The combos worth a big moment: 3, 5, and then every fifth.</summary>
    public static bool IsMilestone(int combo) => combo == 3 || combo >= 5 && combo % 5 == 0;

    /// <summary>The word under a milestone's COMBO n, or null.</summary>
    public static string RankFor(int combo) => IsMilestone(combo) ? Ranks[Tier(combo)] : null;

    /// <summary>
    /// The pirate's calls to choose from, or null when he keeps quiet: he speaks when a combo starts
    /// and at its milestones, not on every move.
    /// </summary>
    public static string[] CallsFor(int combo) => combo == 2 || IsMilestone(combo) ? Calls[Tier(combo)] : null;

    /// <summary>The sound of a clearing move, "rise0" for the first in a row and on (BlockArmadaSounds).</summary>
    public static string StepSound(int combo)
    {
        int step = Math.Max(combo, 1) - 1;
        return "rise" + (step < Climb ? step : Climb + (step - Climb) % TopSounds);
    }

    /// <summary>The number in "COMBO n", or 0 for another word.</summary>
    public static int NumberIn(string word) =>
        word != null && word.StartsWith("COMBO ", StringComparison.Ordinal) && int.TryParse(word.Substring(6), out int n) ? n : 0;
}
