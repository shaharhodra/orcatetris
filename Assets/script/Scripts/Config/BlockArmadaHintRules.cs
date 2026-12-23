/// <summary>
/// How good a move looks to the hint shown when time is short, as in the HTML game: most of all the
/// lines it completes, then how snugly the piece sits against the walls and the other blocks.
/// </summary>
public static class BlockArmadaHintRules
{
    public const int PerLine = 100;

    /// <summary>
    /// The value of putting a piece on the board, [x, y] for the taken cells and for the cells the
    /// piece would take. The piece must fit there.
    /// </summary>
    public static int Value(bool[,] taken, bool[,] piece)
    {
        int w = taken.GetLength(0), h = taken.GetLength(1), value = 0;
        for (int y = 0; y < h; y++)
        {
            bool full = true, touched = false;
            for (int x = 0; x < w && full; x++) { full = taken[x, y] || piece[x, y]; touched |= piece[x, y]; }
            if (full && touched) value += PerLine;
        }
        for (int x = 0; x < w; x++)
        {
            bool full = true, touched = false;
            for (int y = 0; y < h && full; y++) { full = taken[x, y] || piece[x, y]; touched |= piece[x, y]; }
            if (full && touched) value += PerLine;
        }
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
            {
                if (!piece[x, y]) continue;
                if (Solid(taken, x - 1, y)) value++;
                if (Solid(taken, x + 1, y)) value++;
                if (Solid(taken, x, y - 1)) value++;
                if (Solid(taken, x, y + 1)) value++;
            }
        return value;
    }

    private static bool Solid(bool[,] taken, int x, int y) =>
        x < 0 || y < 0 || x >= taken.GetLength(0) || y >= taken.GetLength(1) || taken[x, y];
}
