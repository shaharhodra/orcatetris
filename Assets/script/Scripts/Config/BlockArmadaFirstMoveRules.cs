using System;
using System.Collections.Generic;

/// <summary>
/// The first-launch tutorial, kept free of Unity so it can be tested: which place on the board the
/// finger shows, and where the finger and the piece are at each moment of the show.
/// </summary>
public static class BlockArmadaFirstMoveRules
{
    /// <summary>One moment of the show; every value runs from 0 to 1.</summary>
    public struct Moment
    {
        public float Finger;    // how visible the finger is
        public float Press;     // the finger is down on the piece
        public float Lift;      // the piece is off the tray, or off the board
        public float Travel;    // the way from the tray to the board
        public float Piece;     // how visible the carried piece is
    }

    private const float Come = 0.45f, PickUp = 0.25f, Carry = 1.15f, Drop = 0.2f, Rest = 0.55f, Leave = 0.3f, Pause = 0.4f;

    /// <summary>Seconds from one show to the next.</summary>
    public const float Length = Come + PickUp + Carry + Drop + Rest + Leave + Pause;

    public static Moment At(float seconds)
    {
        float t = seconds % Length;
        var m = new Moment { Finger = Part(ref t, Come) };
        m.Press = Part(ref t, PickUp);
        m.Lift = m.Press;
        m.Piece = m.Press > 0f ? 1f : 0f;
        float way = Part(ref t, Carry);
        m.Travel = way * way * (3f - 2f * way);
        float drop = Part(ref t, Drop);
        m.Press -= drop;
        m.Lift -= drop;
        Part(ref t, Rest);
        float leave = Part(ref t, Leave);
        m.Finger -= leave;
        m.Piece -= leave;
        return m;
    }

    // How much of the next stretch has passed; takes it off the time left.
    private static float Part(ref float t, float length)
    {
        float part = t <= 0f ? 0f : t >= length ? 1f : t / length;
        t -= length;
        return part;
    }

    /// <summary>
    /// How good a place is to show: full lines first, then a snug fit, then near the middle.
    /// The piece must fit there.
    /// </summary>
    public static float Score(int columns, int rows, Func<int, int, bool> occupied, IReadOnlyList<(int x, int y)> cells)
    {
        var mine = new HashSet<(int, int)>(cells);
        bool Full(int x, int y) => x < 0 || y < 0 || x >= columns || y >= rows || mine.Contains((x, y)) || occupied(x, y);

        var seenRows = new HashSet<int>();
        var seenColumns = new HashSet<int>();
        int lines = 0, touching = 0;
        float away = 0f;
        foreach ((int x, int y) in cells)
        {
            if (seenRows.Add(y))
            {
                bool full = true;
                for (int i = 0; i < columns && full; i++) full = Full(i, y);
                if (full) lines++;
            }
            if (seenColumns.Add(x))
            {
                bool full = true;
                for (int i = 0; i < rows && full; i++) full = Full(x, i);
                if (full) lines++;
            }
            foreach ((int dx, int dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                if (!mine.Contains((x + dx, y + dy)) && Full(x + dx, y + dy)) touching++;
            away += Math.Abs(x - (columns - 1) / 2f) + Math.Abs(y - (rows - 1) / 2f);
        }
        return lines * 1000f + touching * 10f - away / Math.Max(1, cells.Count);
    }

    /// <summary>A rectangle in game pixels, y down.</summary>
    public struct Box
    {
        public float X0, Y0, X1, Y1;
        public Box(float x0, float y0, float x1, float y1) { X0 = x0; Y0 = y0; X1 = x1; Y1 = y1; }
    }

    /// <summary>Covers the whole sheet except the windows, with pieces that never overlap.</summary>
    public static List<Box> Around(float width, float height, IReadOnlyList<Box> windows)
    {
        var ys = new SortedSet<float> { 0f, height };
        foreach (Box w in windows)
        {
            ys.Add(Math.Min(height, Math.Max(0f, w.Y0)));
            ys.Add(Math.Min(height, Math.Max(0f, w.Y1)));
        }
        var sheet = new List<Box>();
        var row = new List<Box>();
        float top = 0f;
        foreach (float bottom in ys)
        {
            if (bottom <= top) continue;
            row.Clear();
            foreach (Box w in windows)
                if (w.Y0 <= top && w.Y1 >= bottom && w.X1 > w.X0) row.Add(w);
            row.Sort((a, b) => a.X0.CompareTo(b.X0));
            float x = 0f;
            foreach (Box w in row)
            {
                if (w.X0 > x) sheet.Add(new Box(x, top, Math.Min(w.X0, width), bottom));
                x = Math.Max(x, w.X1);
                if (x >= width) break;
            }
            if (x < width) sheet.Add(new Box(x, top, width, bottom));
            top = bottom;
        }
        return sheet;
    }
}
