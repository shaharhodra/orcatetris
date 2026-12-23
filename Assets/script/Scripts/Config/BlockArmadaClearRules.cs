using System;

/// <summary>
/// When each gem goes in a Block Armada line clear, as in the HTML game: every full line is hit
/// by a cannon ball that flies along it, and each gem bursts as the ball reaches it. Gems outside
/// the lines (reached by a special tile, or struck by the orca) follow, spreading outwards.
/// Only the look: the cells are already free. Times are in milliseconds from the move.
/// </summary>
public static class BlockArmadaClearRules
{
    /// <summary>From the piece landing to the first gem of the first line.</summary>
    public const float FirstPopMs = 210f;
    /// <summary>Each further line starts this much later.</summary>
    public const float LineGapMs = 70f;
    /// <summary>The ball's speed.</summary>
    public const float ShotMsPerCell = 26f;
    /// <summary>The ball enters the board this long before the first gem of its line.</summary>
    public const float ShotLeadMs = 60f;
    /// <summary>The light left in the line fades over this long.</summary>
    public const float BeamFadeMs = 420f;
    /// <summary>One gem, from its flash to its last spark.</summary>
    public const float PopMs = 290f;
    /// <summary>Gems outside the lines go this much later for every cell of distance.</summary>
    public const float SpreadMsPerCell = 20f;

    /// <summary>When line number i of the move (rows top to bottom, then columns left to right) starts to burst.</summary>
    public static float LineStart(int i) => FirstPopMs + i * LineGapMs;

    /// <summary>
    /// The moment each cleared cell bursts, or -1 where nothing is cleared. All arrays are
    /// [column, row] with row 0 at the top of the screen.
    /// </summary>
    public static float[,] PopTimes(bool[] fullRows, bool[] fullColumns, bool[,] cleared)
    {
        int w = cleared.GetLength(0), h = cleared.GetLength(1);
        var times = new float[w, h];
        var inLine = new bool[w, h];
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                times[x, y] = -1f;

        int line = 0;
        for (int y = 0; y < h; y++)
        {
            if (fullRows == null || !fullRows[y]) continue;
            float start = LineStart(line++);
            for (int x = 0; x < w; x++) Hit(x, y, start + x * ShotMsPerCell);
        }
        for (int x = 0; x < w; x++)
        {
            if (fullColumns == null || !fullColumns[x]) continue;
            float start = LineStart(line++);
            for (int y = 0; y < h; y++) Hit(x, y, start + y * ShotMsPerCell);
        }

        // The rest: from the nearest gem of a line, or from the middle when there is no line.
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                if (!cleared[x, y] || inLine[x, y]) continue;
                float best = float.MaxValue;
                if (line == 0) best = (Math.Abs(x - (w - 1) / 2f) + Math.Abs(y - (h - 1) / 2f)) * SpreadMsPerCell;
                else
                    for (int a = 0; a < w; a++)
                        for (int b = 0; b < h; b++)
                            if (inLine[a, b])
                                best = Math.Min(best, times[a, b] + (Math.Abs(a - x) + Math.Abs(b - y)) * SpreadMsPerCell);
                times[x, y] = best;
            }
        return times;

        // A gem where two lines cross goes with the first of them.
        void Hit(int x, int y, float at)
        {
            if (inLine[x, y] || !cleared[x, y]) return;
            inLine[x, y] = true;
            times[x, y] = at;
        }
    }
}
