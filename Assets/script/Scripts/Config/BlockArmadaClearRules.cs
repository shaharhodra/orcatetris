using System;
using System.Collections.Generic;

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

    /// <summary>The orca's blow spreads along her cross this fast, starting this long after she hits.</summary>
    public const float StrikeMsPerCell = 22f, StrikeLeadMs = 40f;

    /// <summary>How long a special charges up before it goes off.</summary>
    public static float ChargeMs(BlockArmadaSpecial special)
    {
        switch (special)
        {
            case BlockArmadaSpecial.Bomb: return 280f;
            case BlockArmadaSpecial.Anchor: return 170f;
            case BlockArmadaSpecial.Tide: return 120f;
            case BlockArmadaSpecial.Hourglass:
            case BlockArmadaSpecial.Star: return 80f;
            case BlockArmadaSpecial.Chest: return 160f;
            case BlockArmadaSpecial.OrcaA1:
            case BlockArmadaSpecial.OrcaA2:
            case BlockArmadaSpecial.OrcaA3: return 100f;
            default: return 0f;
        }
    }

    /// <summary>How long an anchor falls from its row (0 at the top) to the bottom one.</summary>
    public static float AnchorFall(int row, int rows) => row >= rows - 1 ? 60f : 250f;

    /// <summary>
    /// The moment each cleared cell bursts, or -1 where nothing is cleared. All arrays are
    /// [column, row] with row 0 at the top of the screen. A special first charges up, then goes
    /// off as it bursts, and what it reaches follows it.
    /// </summary>
    public static float[,] PopTimes(bool[] fullRows, bool[] fullColumns, bool[,] cleared, BlockArmadaSpecial[,] specials = null)
    {
        int w = cleared.GetLength(0), h = cleared.GetLength(1);
        var times = new float[w, h];
        var inLine = new bool[w, h];
        var specialsHit = new List<(int x, int y)>();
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

        SetOff();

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
        void Hit(int x, int y, float at) => Reach(times, inLine, cleared, specials, specialsHit, x, y, at);
        void SetOff() => GoOff(times, inLine, cleared, specials, specialsHit);
    }

    /// <summary>The same for the orca's blow on two rows and two columns, the first of each given: outwards from their crossing.</summary>
    public static float[,] StrikeTimes(int column, int row, bool[,] cleared, BlockArmadaSpecial[,] specials = null)
    {
        int w = cleared.GetLength(0), h = cleared.GetLength(1);
        var times = new float[w, h];
        var reached = new bool[w, h];
        var specialsHit = new List<(int x, int y)>();
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                times[x, y] = -1f;
        for (int i = 0; i < 2; i++)
        {
            if (row + i < h)
                for (int x = 0; x < w; x++)
                    Reach(times, reached, cleared, specials, specialsHit, x, row + i, StrikeLeadMs + Math.Abs(x - column - .5f) * StrikeMsPerCell);
            if (column + i < w)
                for (int y = 0; y < h; y++)
                    Reach(times, reached, cleared, specials, specialsHit, column + i, y, StrikeLeadMs + Math.Abs(y - row - .5f) * StrikeMsPerCell);
        }
        GoOff(times, reached, cleared, specials, specialsHit);
        return times;
    }

    // The first thing to reach a cell sets its time.
    private static void Reach(float[,] times, bool[,] reached, bool[,] cleared, BlockArmadaSpecial[,] specials,
        List<(int x, int y)> specialsHit, int x, int y, float at)
    {
        if (x < 0 || y < 0 || x >= times.GetLength(0) || y >= times.GetLength(1) || reached[x, y] || !cleared[x, y]) return;
        reached[x, y] = true;
        BlockArmadaSpecial special = specials != null ? specials[x, y] : BlockArmadaSpecial.None;
        times[x, y] = at + ChargeMs(special);
        if (special != BlockArmadaSpecial.None) specialsHit.Add((x, y));
    }

    // The specials reached go off one after the other, and may reach more of them.
    private static void GoOff(float[,] times, bool[,] reached, bool[,] cleared, BlockArmadaSpecial[,] specials, List<(int x, int y)> specialsHit)
    {
        int w = times.GetLength(0), h = times.GetLength(1);
        for (int i = 0; i < specialsHit.Count; i++)
        {
            var (x, y) = specialsHit[i];
            float at = times[x, y];
            switch (specials[x, y])
            {
                case BlockArmadaSpecial.Bomb:
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++) Next(x + dx, y + dy, at + 20f + (Math.Abs(dx) + Math.Abs(dy)) * 15f);
                    break;
                case BlockArmadaSpecial.Anchor:
                    float fall = AnchorFall(y, h);
                    for (int r = 0; r < h; r++)
                        Next(x, r, r > y ? at + fall * (float)Math.Sqrt((r - y) / (float)(h - 1 - y)) : at + fall + (y - r) * 30f);
                    break;
                case BlockArmadaSpecial.Tide:
                    for (int c = 0; c < w; c++) Next(c, y, at + Math.Abs(c - x) * 28f);
                    for (int r = 0; r < h; r++) Next(x, r, at + Math.Abs(r - y) * 28f);
                    break;
            }
        }
        void Next(int x, int y, float when) => Reach(times, reached, cleared, specials, specialsHit, x, y, when);
    }
}
