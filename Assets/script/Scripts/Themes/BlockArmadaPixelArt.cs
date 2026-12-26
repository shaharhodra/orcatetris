using UnityEngine;

// Block Armada's effects that the HTML game draws by code, not from pictures: the same shapes,
// numbers and colours, painted on any IBlockArmadaCanvas in game pixels. Times are in
// milliseconds, as in the original.
public static class BlockArmadaPixelArt
{
    public static readonly Color32 White = new Color32(255, 255, 255, 255);
    public static readonly Color32 FoamLight = Hex(0xd6f6ff);
    public static readonly Color32 FoamShade = Hex(0xa0e2f5);
    public static readonly Color32 Bubble = Hex(0xbfeeff);

    public static Color32 Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

    public static Color32 Fade(Color32 c, float alpha)
    {
        c.a = (byte)Mathf.RoundToInt(c.a * Mathf.Clamp01(alpha));
        return c;
    }

    /// <summary>A steady random number from 0 to 1 for a pair of whole numbers.</summary>
    public static float Hash(int a, int b)
    {
        unchecked
        {
            int h = a * 374761393 + b * 668265263;
            h = (h ^ (int)((uint)h >> 13)) * 1274126177;
            return (uint)(h ^ (int)((uint)h >> 16)) / 4294967296f;
        }
    }

    public static float EaseOut(float t) => 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);

    /// <summary>Overshoots a little before it settles.</summary>
    public static float EaseBack(float t)
    {
        t = Mathf.Clamp01(t) - 1f;
        return 1f + 2.7f * t * t * t + 1.7f * t * t;
    }

    // JavaScript's rounding: halves go up. Mathf.Round sends them to the even number.
    public static int Round(float v) => Mathf.FloorToInt(v + 0.5f);

    // ---- shapes ----

    /// <summary>A pixel disc of a whole radius.</summary>
    public static void Dot(IBlockArmadaCanvas g, int cx, int cy, int r, Color32 color)
    {
        for (int y = -r; y <= r; y++)
        {
            int w = Mathf.Max(0, Round(Mathf.Sqrt((r + 0.5f) * (r + 0.5f) - y * y) - 0.5f));
            g.Fill(cx - w, cy + y, 2 * w + 1, 1, color);
        }
    }

    /// <summary>A comic burst: ragged points round a solid middle.</summary>
    public static void Star(IBlockArmadaCanvas g, float cx, float cy, float radius, float inner, int points, float turn, Color32 color, int seed)
    {
        int cxi = Round(cx), cyi = Round(cy), reach = Mathf.CeilToInt(radius * 1.15f);
        for (int y = -reach; y <= reach; y++)
        {
            int from = int.MinValue;                             // the run of filled pixels being gathered
            for (int x = -reach; x <= reach + 1; x++)
            {
                bool on = false;
                float d = Mathf.Sqrt(x * x + y * y);
                if (x <= reach && d <= radius * 1.15f)
                {
                    float p = Mathf.Repeat((Mathf.Atan2(y, x) - turn) / (2f * Mathf.PI) * points, points);
                    int i = Mathf.Min(points - 1, Mathf.FloorToInt(p));
                    float tip = 1f - Mathf.Abs((p - i) * 2f - 1f);
                    float length = radius * (0.85f + 0.3f * Hash(i, seed));
                    on = d <= inner + (length - inner) * tip * tip;
                }
                if (on && from == int.MinValue) from = x;
                else if (!on && from != int.MinValue)
                {
                    g.Fill(cxi + from, cyi + y, x - from, 1, color);
                    from = int.MinValue;
                }
            }
        }
    }

    /// <summary>A rounded rectangle, its corners stepped in half pixels.</summary>
    public static void RoundRect(IBlockArmadaCanvas g, float x, float y, float w, float h, float r, Color32 color) =>
        RoundRect(g, x, y, w, h, r, color, color, 0f);

    /// <summary>The same with its first rows, down to split, in another colour.</summary>
    public static void RoundRect(IBlockArmadaCanvas g, float x, float y, float w, float h, float r, Color32 top, Color32 rest, float split)
    {
        int X = Round(x * 2f), Y = Round(y * 2f), W = Round(w * 2f), H = Round(h * 2f), R = Round(r * 2f), cut = Round(split * 2f);
        for (int i = 0; i < H; i++)
        {
            int d = i < R ? R - 1 - i : i >= H - R ? i - (H - R) : -1;
            int inset = d < 0 ? 0 : R - Round(Mathf.Sqrt(Mathf.Max(0f, R * R - (d + .5f) * (d + .5f))));
            g.Fill((X + inset) * .5f, (Y + i) * .5f, (W - 2 * inset) * .5f, .5f, i < cut ? top : rest);
        }
    }

    /// <summary>A disc stepped in half pixels; only what is above bottom is painted.</summary>
    public static void Disc(IBlockArmadaCanvas g, float cx, float cy, float r, Color32 color, float bottom = float.MaxValue)
    {
        float X = cx * 2f, Y = cy * 2f, R = r * 2f;
        for (int j = Mathf.FloorToInt(Y - R); j < Y + R && j * .5f < bottom; j++)
        {
            float dy = j + .5f - Y, w = Mathf.Sqrt(Mathf.Max(0f, R * R - dy * dy));
            int a = Round(X - w), b = Round(X + w);
            if (b > a) g.Fill(a * .5f, j * .5f, (b - a) * .5f, .5f, color);
        }
    }

    /// <summary>A small ring drawn with half pixel lines.</summary>
    public static void HalfRing(IBlockArmadaCanvas g, float x, float y, float size, Color32 color)
    {
        g.Fill(x + .5f, y, size - .5f, .5f, color);
        g.Fill(x + .5f, y + size, size - .5f, .5f, color);
        g.Fill(x, y + .5f, .5f, size - .5f, color);
        g.Fill(x + size, y + .5f, .5f, size - .5f, color);
    }

    /// <summary>A small hollow bubble.</summary>
    public static void Ring(IBlockArmadaCanvas g, float x, float y, int size, Color32 color)
    {
        if (size <= 1) { g.Fill(x, y, 1, 1, color); return; }
        g.Fill(x + 1, y, size - 1, 1, color);
        g.Fill(x + 1, y + size, size - 1, 1, color);
        g.Fill(x, y + 1, 1, size - 1, color);
        g.Fill(x + size, y + 1, 1, size - 1, color);
    }

    /// <summary>A twinkle that opens and closes; age and life in ms.</summary>
    public static void Twinkle(IBlockArmadaCanvas g, float x, float y, float age, float life)
    {
        if (age < 0f || age > life) return;
        float a = 1f - Mathf.Abs(age / life * 2f - 1f);
        x = Round(x); y = Round(y);
        g.Fill(x, y, 1, 1, White);
        if (a > 0.35f) { g.Fill(x - 1, y, 3, 1, White); g.Fill(x, y - 1, 1, 3, White); }
        if (a > 0.75f) { g.Fill(x - 2, y, 5, 1, White); g.Fill(x, y - 2, 1, 5, White); }
    }

    // ---- the sea ----

    /// <summary>
    /// The white crest rolling along the waterline of the 195 px wide background. Columns inside
    /// hidden are skipped where they would sit behind the board.
    /// </summary>
    public static void WaveFoam(IBlockArmadaCanvas g, float t, Rect hidden)
    {
        float k = t / 110f;
        for (int c = 0; c < 390; c++)
        {
            int crest = CrestTop[c], thick = CrestBottom[c] - crest;
            float lump = Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(c * .19f + 2.1f * Mathf.Sin(c * .045f) + k * .3f)));
            int up = Round(1.5f + 1.2f * Mathf.Sin(c * .13f + k * .45f) + .8f * Mathf.Sin(c * .43f - k * .7f) + 3.5f * lump);
            int down = thick + 2 + Round(Mathf.Sin(c * .17f - k * .4f));
            int y0 = crest - up, y1 = crest + Mathf.Max(3, down);
            if (c * .5f >= hidden.xMin && c * .5f < hidden.xMax && (y0 - 3) * .5f >= hidden.yMin && y1 * .5f <= hidden.yMax) continue;
            Column(g, c, y0, y1 - 2, White);
            Column(g, c, y1 - 2, y1 - 1, FoamLight);
            Column(g, c, y1 - 1, y1, FoamShade);
            float d = Mathf.Sin(c * .23f + k * .32f) + .7f * Mathf.Sin(c * .61f + k * .18f);
            if (d > 1.05f) Column(g, c, y0 - 3, y0 - 2, FoamLight);
            if (d < -1.15f) Column(g, c, y1 + 2, y1 + 3, FoamShade);
        }
    }

    // One column of screen pixels, half a game pixel wide.
    private static void Column(IBlockArmadaCanvas g, int c, int y0, int y1, Color32 color)
    {
        if (y1 > y0) g.Fill(c * .5f, y0 * .5f, .5f, (y1 - y0) * .5f, color);
    }

    /// <summary>Glints twinkling in place on the water between the horizon and the waves.</summary>
    public static void Glints(IBlockArmadaCanvas g, float t)
    {
        for (int i = 0; i < 16; i++)
        {
            float y = 104.5f + Mathf.Floor(Hash(i, 3) * 22f) / 2f, x = 4f + Mathf.Floor(Hash(i, 7) * 372f) / 2f;
            float phase = (t / 90f + i * 7.3f) % 26f;
            if (phase >= 4f) continue;
            bool small = phase < 1f || phase >= 3f;
            float w = small ? 1f : 2f;
            Color32 color = small ? Hex(0xbff4ff) : White;
            g.Fill(x - w / 2f + .5f, y, w, .5f, color);
            if (!small) g.Fill(x + .5f, y - .5f, .5f, 1.5f, color);
        }
    }

    /// <summary>
    /// Foam where a hull meets the water, from xa to xb along the waterline: spray at the bow
    /// (1: on the right, -1: on the left) and a wake off the stern.
    /// </summary>
    public static void HullFoam(IBlockArmadaCanvas g, float xa, float xb, float t, float waterline, float s, int bow)
    {
        float k = t / 110f;
        int ca = Round(xa * 2f), cb = Round(xb * 2f), w = Round(waterline * 2f), over = Round(16f * s);
        for (int c = ca - over; c <= cb + over; c++)
        {
            float e = Mathf.Min(c - ca, cb - c), env = Mathf.Clamp01((e + 16f * s) / (24f * s));
            if (env <= 0f) continue;
            float lump = Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(c * .27f + 2.2f * Mathf.Sin(c * .07f) - k * .42f)));
            int top = Round(env * s * (9f + 3f * Mathf.Sin(c * .13f + k * .5f) + 2f * Mathf.Sin(c * .47f - k * .9f) + 5f * lump));
            int bottom = Round(env * s * (5.5f + 1.5f * Mathf.Sin(c * .17f - k * .45f) + Mathf.Sin(c * .41f + k * .6f)));
            if (top + bottom < 2) continue;
            int y0 = w - top, y1 = w + bottom, shade = Mathf.Max(1, Round(2f * s));
            Column(g, c, y0, y1 - 2 * shade, White);
            Column(g, c, y1 - 2 * shade, y1 - shade, FoamLight);
            Column(g, c, y1 - shade, y1, FoamShade);
            float d = Mathf.Sin(c * .23f + k * .35f) + .7f * Mathf.Sin(c * .61f - k * .2f);
            if (d > .9f && env > .6f) Column(g, c, y1 + Round(3f * s), y1 + Round(3f * s) + shade, FoamLight);
            if (d < -1.1f && env > .8f) Column(g, c, y1 + Round(7f * s), y1 + Round(7f * s) + shade, FoamShade);
        }

        int bowX = Round((bow > 0 ? xb : xa) * 2f), sternX = Round((bow > 0 ? xa : xb) * 2f);
        for (int i = 0; i < 16; i++)
        {
            float q = (k / 6f + i / 16f) % 1f, high = (12f + 6f * (i % 3)) * s;
            int x = bowX + bow * Round((2f + q * 30f) * s), y = w - Round(Mathf.Sin(q * Mathf.PI) * high);
            float size = i % 4 == 0 && q < .6f ? 1f : .5f;
            g.Fill(x * .5f, y * .5f, size, size, i % 3 != 0 ? White : FoamLight);
        }
        for (int i = 0; i < 18; i++)
        {
            float q = (k / 10f + i / 18f) % 1f;
            if (Mathf.Repeat(Mathf.Sin(i * 127.1f + 311.7f) * 437.585f, 1f) < q * q) continue;
            int x = sternX - bow * Round((4f + q * 90f) * s), y = w + Round((((i % 3) - 1) * 4f + q * 6f) * s);
            int length = Mathf.Max(1, Round((10f - 8f * q) * s));
            g.Fill((bow > 0 ? x - length : x) * .5f, y * .5f, length * .5f, Mathf.Max(1, Round(1.5f * s)) * .5f,
                q < .35f ? White : q < .7f ? FoamLight : FoamShade);
        }
    }

    /// <summary>A gun going off: a flash, then a puff of smoke drifting up and back. Lasts 700 ms.</summary>
    public static void Muzzle(IBlockArmadaCanvas g, float x, float y, float age)
    {
        if (age < 0f || age > 700f) return;
        if (age < 90f)
        {
            Star(g, x, y + 6, 6, 3, 8, 0f, Hex(0xffd84a), 4);
            Star(g, x, y + 6, 4, 2, 8, 0f, White, 4);
        }
        float k = age / 700f, alpha = .7f * (1f - k);
        Dot(g, Round(x - k * 10f), Round(y + 4 - k * 14f), Round(2f + k * 5f), Fade(Hex(0xe8eef6), alpha));
        Dot(g, Round(x + 3 - k * 6f), Round(y + 2 - k * 18f), Round(1f + k * 3f), Fade(Hex(0xc8d2e0), alpha));
    }

    /// <summary>The red ! over the pirates while they aim at us; 9 x 11 px and a dark edge.</summary>
    public static void WarningMark(IBlockArmadaCanvas g, float x, float y)
    {
        Rounded(g, x - 1, y - 1, 11, 13, Hex(0x06142a));
        Rounded(g, x, y, 9, 11, Hex(0xff5a5a));
        g.Fill(x + 4, y + 2, 1, 5, White);
        g.Fill(x + 4, y + 8, 1, 1, White);
    }

    private static void Rounded(IBlockArmadaCanvas g, float x, float y, int w, int h, Color32 color)
    {
        g.Fill(x + 2, y, w - 4, 1, color);
        g.Fill(x + 1, y + 1, w - 2, 1, color);
        g.Fill(x, y + 2, w, h - 4, color);
        g.Fill(x + 1, y + h - 2, w - 2, 1, color);
        g.Fill(x + 2, y + h - 1, w - 4, 1, color);
    }

    // ---- a line cleared by a cannon shot, on the board (a cell is 22 px, (0, 0) its top left) ----

    private const float C = BlockArmadaPixelLayer.Cell, Mid = 10.5f, Tile = 21f;

    /// <summary>How long a shot down a line of n cells is on screen, in ms.</summary>
    public static float ShotLife(int n) =>
        (20f + (n - 1) * C + Mid) / C * BlockArmadaClearRules.ShotMsPerCell + BlockArmadaClearRules.BeamFadeMs;

    /// <summary>The ball flying along row or column i, its smoke, and the light it leaves in the line.</summary>
    public static void Shot(IBlockArmadaCanvas g, bool row, int i, int n, float age)
    {
        if (age < 0f) return;
        Beam(g, row, i, n, age);

        float length = n * C + 40f, x = -20f + age / BlockArmadaClearRules.ShotMsPerCell * C, side = i * C + Mid - .5f;
        Vector2 At(float u) => row ? new Vector2(-20f + u, side) : new Vector2(side, -20f + u);

        if (age < 120f)                                          // the boom where it comes in
        {
            float k = age / 120f;
            int r = Round(3f + 7f * k);
            Vector2 e = At(14f);
            Star(g, e.x, e.y, r + 2, r * .5f, 8, 0f, Fade(Hex(0xffd84a), 1f - k), 4);
            Star(g, e.x, e.y, r, r * .5f, 8, 0f, Fade(White, 1f - k), 4);
        }
        for (int s = 1; s <= 5; s++)                             // the smoke behind it
        {
            float u = x - s * 9f;
            if (u < 0f || u > length + 40f) continue;
            Vector2 p = At(u);
            Dot(g, Round(p.x), Round(p.y), Mathf.Max(1, 4 - s / 2), Fade(s < 2 ? White : Hex(0xc8d2e0), .55f * (1f - s / 6f)));
        }
        if (x >= length) return;
        Vector2 b = At(x);
        int bx = Round(b.x), by = Round(b.y);
        Dot(g, bx, by, 4, Hex(0x141a2a));
        Dot(g, bx, by, 3, Hex(0x3a4660));
        g.Fill(bx - 2, by - 2, 2, 1, Hex(0xc8d6ea));
        g.Fill(bx - 2, by - 1, 1, 1, Hex(0xc8d6ea));
    }

    private static void Beam(IBlockArmadaCanvas g, bool row, int i, int n, float age)
    {
        for (int j = 0; j < n; j++)
        {
            float a = age - (20f + j * C + Mid) / C * BlockArmadaClearRules.ShotMsPerCell;
            if (a < 0f) break;
            float lit = a < 70f ? 1f : Mathf.Max(0f, 1f - (a - 70f) / (BlockArmadaClearRules.BeamFadeMs - 70f));
            if (lit <= 0f) continue;
            float x0 = row ? j * C - .5f : i * C, y0 = row ? i * C : j * C - .5f;
            Strip(g, row, x0, y0, Tile, Fade(Bubble, .16f * lit));
            Strip(g, row, x0, y0, 9f, Fade(Hex(0xe8fbff), .3f * lit));
            Strip(g, row, x0, y0, 4f, Fade(White, .65f * lit));
            Strip(g, row, x0, y0, 1f, Fade(White, lit));
            for (int k = 0; k < 3; k++)                          // sparks drifting off it
            {
                float u = Hash(j * 7 + k, i * 13 + (row ? 1 : 2)), d = (Hash(k * 31 + j, i + 5) - .5f) * (Tile - 2f) * (.6f + a / 600f);
                float along = Round(u * (C - 1f) * 2f) / 2f, across = Round((Mid + d) * 2f) / 2f;
                g.Fill(x0 + (row ? along : across), y0 + (row ? across : along), .5f, .5f, Fade(White, lit));
            }
        }
    }

    private static void Strip(IBlockArmadaCanvas g, bool row, float x0, float y0, float w, Color32 color)
    {
        if (row) g.Fill(x0, y0 + Mid - w / 2f, C, w, color);
        else g.Fill(x0 + Mid - w / 2f, y0, w, C, color);
    }

    /// <summary>
    /// What is drawn over a gem as it goes: the streak through it, its white flash and shrinking
    /// spark, then a ring of eight sparks. The gem itself is scaled by GemSize.
    /// </summary>
    public static void GemPop(IBlockArmadaCanvas g, int col, int row, bool alongRow, bool alongColumn, float age, Color32 light)
    {
        if (age <= -50f || age >= BlockArmadaClearRules.PopMs) return;
        float x = col * C, y = row * C, cx = x + Mid, cy = y + Mid;

        if (age >= 0f && age < 150f)
        {
            float size = GemSize(age), alpha = age < 30f ? .45f : age < 70f ? .8f : .85f;
            float left = cx - size / 2f, top = cy - size / 2f;
            Color32 c = Fade(White, alpha);
            g.Fill(left + 1, top, size - 2, 1, c);
            g.Fill(left, top + 1, size, size - 2, c);
            g.Fill(left + 1, top + size - 1, size - 2, 1, c);
        }
        else if (age >= 150f)
        {
            float t = (age - 150f) / 140f, rad = 5f + 8f * EaseOut(t), z = t < .45f ? 2f : 1f;
            Color32 c = t < .45f ? White : light;
            for (int i = 0; i < 8; i++)
            {
                float an = i * Mathf.PI / 4f, q = i % 2 != 0 ? rad * .8f : rad;
                g.Fill(Round(cx + Mathf.Cos(an) * q - z / 2f), Round(cy + Mathf.Sin(an) * q - z / 2f), z, z, c);
            }
            if (t < .3f)
            {
                g.Fill(Round(cx) - 3, Round(cy), 7, 1, c);
                g.Fill(Round(cx), Round(cy) - 3, 1, 7, c);
            }
        }

        if (age < 80f)
        {
            Color32 c = Fade(White, age < 0f ? .5f : .9f * (1f - age / 80f));
            if (alongRow) g.Fill(x - 1, y + Round(Mid) - 2, Tile + 2, 3, c);
            if (alongColumn) g.Fill(x + Round(Mid) - 2, y - 1, 3, Tile + 2, c);
        }
    }

    /// <summary>How big a popping gem is drawn, in px (19 is its own size); 0 once it has burst.</summary>
    public static float GemSize(float age)
    {
        if (age < 30f) return 19f;
        if (age < 70f) return 21f;
        if (age < 150f) return Round(17f - 9f * EaseOut((age - 70f) / 80f));
        return 0f;
    }

    // ---- big words ----

    public static readonly Color32[] Gold = Ramp(0xfff6c4, 0xffe98f, 0xffd84a, 0xffd84a, 0xf5a90c, 0xe07800, 0xc45a00);
    public static readonly Color32[] Green = Ramp(0xf0ffe0, 0xc6f7a0, 0x9cee78, 0x6ae06a, 0x3fd277, 0x22b26a, 0x14905a);
    private static readonly Color32[] Ember = Ramp(0xfff0c8, 0xffd98a, 0xffb84a, 0xff9a2e, 0xff7a1a, 0xe8560c, 0xb83a00);
    private static readonly Color32[] Scarlet = Ramp(0xffe6d0, 0xffb8a0, 0xff8a78, 0xff5a52, 0xf03038, 0xc81428, 0x960a20);
    private static readonly Color32[] Violet = Ramp(0xfbeaff, 0xecc4ff, 0xd896ff, 0xc068ff, 0xa444f0, 0x8428d0, 0x6414a4);
    private static readonly Color32[] Rainbow = Ramp(0xff8a8a, 0xffb84a, 0xffe45a, 0x7cf08a, 0x4ae0f0, 0x7a9cff, 0xd07aff);

    /// <summary>The letters of COMBO n: gold, ember, scarlet, violet and at last every colour (ComboLadder.Tier).</summary>
    public static readonly Color32[][] ComboLetters = { Gold, Ember, Scarlet, Violet, Rainbow };
    /// <summary>The burst behind COMBO n, by tier.</summary>
    public static readonly Color32[] ComboStar = { Hex(0xff8ad8), Hex(0xffd84a), Hex(0xffb03a), Hex(0x7cf0ff), Hex(0xfff6c4) };

    private static Color32[] Ramp(params int[] rgb)
    {
        var c = new Color32[rgb.Length];
        for (int i = 0; i < rgb.Length; i++) c[i] = Hex(rgb[i]);
        return c;
    }

    private static readonly Color32 Outline = Hex(0x12060a);
    private static readonly Vector2Int[] ThickEdge =
    {
        new Vector2Int(-2, 0), new Vector2Int(2, 0), new Vector2Int(0, -2), new Vector2Int(0, 2), new Vector2Int(-2, -2),
        new Vector2Int(2, -2), new Vector2Int(-2, 2), new Vector2Int(2, 2), new Vector2Int(-1, -2), new Vector2Int(1, 2)
    };
    private static readonly Vector2Int[] ThinEdge =
    {
        new Vector2Int(-1, 0), new Vector2Int(1, 0), new Vector2Int(0, -1), new Vector2Int(0, 1), new Vector2Int(-1, -1), new Vector2Int(1, -1),
        new Vector2Int(-1, 1), new Vector2Int(1, 1), new Vector2Int(0, 2), new Vector2Int(-1, 2), new Vector2Int(1, 2)
    };

    /// <summary>
    /// A big word on a ragged star: lands large, settles, and blinks out at the end. Centred on
    /// (cx, cy), never wider than maxWidth; age and duration in ms.
    /// </summary>
    public static void BigWord(IBlockArmadaCanvas g, string word, string sub, float cx, float cy, float maxWidth,
        Color32[] letters, Color32 shadow, Color32 star, Color32 subColor, float age, float duration)
    {
        if (age < 0f || age >= duration) return;
        if (age > duration - 220f && Mathf.FloorToInt(age / 55f) % 2 != 0) return;
        int k = age < 70f ? 5 : age < 140f ? 4 : 3;
        while (k > 1 && BlockArmadaPixelFont.Width(word, k) > maxWidth) k--;
        if (age < 560f)
        {
            float r = 24f + 4f * k + Mathf.Min(10f, age / 14f), turn = age / 900f;
            Star(g, cx, cy, r, r * .55f, 14, turn, star, 7);
            Star(g, cx, cy, r * .7f, r * .4f, 14, -turn, White, 9);
        }
        Letters(g, word, cx, cy, k, letters, shadow);

        if (string.IsNullOrEmpty(sub) || age <= 140f) return;
        float sx = Round(cx - BlockArmadaPixelFont.Width(sub, 1) / 2f), sy = Round(cy - 3.5f * k) + 7 * k + 7;
        foreach (Vector2Int d in ThinEdge) BlockArmadaPixelFont.Draw(g, sub, sx + d.x, sy + d.y, 1, Outline);
        BlockArmadaPixelFont.Draw(g, sub, sx, sy, 1, subColor);
    }

    /// <summary>The letters of a big word at size k, with their thick outline and shadow, centred on (cx, cy).</summary>
    public static void Letters(IBlockArmadaCanvas g, string word, float cx, float cy, int k, Color32[] letters, Color32 shadow)
    {
        float x = Round(cx - BlockArmadaPixelFont.Width(word, k) / 2f), y = Round(cy - 3.5f * k);
        BlockArmadaPixelFont.Draw(g, word, x + k, y + k + 1, k, shadow);
        foreach (Vector2Int d in ThickEdge) BlockArmadaPixelFont.Draw(g, word, x + d.x, y + d.y, k, Outline);
        BlockArmadaPixelFont.Draw(g, word, x, y, k, letters);
    }

    /// <summary>A short outlined text, centred on cx, its top at y.</summary>
    public static void Text(IBlockArmadaCanvas g, string s, float cx, float y, int k, Color32 color, Color32 outline)
    {
        float x = Round(cx - BlockArmadaPixelFont.Width(s, k) / 2f);
        y = Round(y);
        foreach (Vector2Int d in ThinEdge) BlockArmadaPixelFont.Draw(g, s, x + d.x, y + d.y, k, outline);
        BlockArmadaPixelFont.Draw(g, s, x, y, k, color);
    }

    // ---- the painted wave line of the background, in half game pixels, column by column ----

    private static readonly int[] CrestTop =
    {
        240, 240, 240, 240, 240, 240, 240, 240, 240, 241, 241, 241, 242, 242, 242, 242, 242, 243, 243, 243, 243, 243, 244, 244, 244, 244, 245, 245, 245, 245,
        246, 246, 247, 247, 247, 248, 248, 249, 249, 249, 250, 250, 250, 251, 251, 252, 252, 253, 253, 254, 254, 254, 255, 255, 256, 256, 256, 257, 257, 258,
        258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 259, 259, 259, 259, 259, 259, 259, 259, 259, 259, 259, 259, 259, 259, 259, 259, 259, 259, 259, 259,
        259, 259, 260, 260, 260, 260, 260, 260, 260, 260, 260, 260, 260, 260, 260, 260, 260, 260, 260, 260, 260, 259, 259, 259, 259, 259, 259, 259, 259, 259,
        259, 259, 259, 258, 258, 258, 258, 257, 257, 257, 256, 256, 256, 256, 256, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 255, 256, 256, 256,
        256, 257, 257, 257, 257, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258,
        259, 259, 259, 259, 259, 259, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 259, 259, 259, 259, 260, 260, 260, 260, 260, 260,
        261, 261, 261, 261, 261, 261, 262, 262, 262, 262, 262, 262, 262, 262, 262, 262, 262, 262, 262, 262, 262, 262, 262, 262, 261, 261, 261, 260, 260, 260,
        260, 260, 259, 259, 259, 259, 258, 258, 258, 258, 258, 258, 257, 257, 257, 256, 256, 256, 255, 255, 255, 255, 255, 255, 255, 255, 254, 254, 254, 253,
        253, 253, 252, 252, 252, 252, 252, 252, 252, 252, 252, 252, 252, 252, 252, 252, 252, 252, 252, 252, 252, 252, 253, 253, 253, 253, 253, 253, 253, 253,
        254, 254, 254, 254, 254, 254, 254, 255, 255, 255, 255, 255, 255, 256, 256, 256, 256, 256, 256, 257, 257, 257, 257, 257, 257, 257, 257, 256, 256, 256,
        256, 255, 255, 255, 254, 254, 254, 254, 253, 253, 253, 253, 252, 252, 252, 252, 251, 251, 251, 251, 250, 250, 250, 249, 249, 249, 248, 248, 247, 247,
        247, 246, 246, 246, 246, 246, 245, 245, 245, 245, 245, 244, 244, 244, 244, 244, 243, 243, 243, 243, 243, 243, 243, 243, 243, 243, 243, 243, 243, 243
    };

    private static readonly int[] CrestBottom =
    {
        244, 244, 244, 244, 244, 244, 244, 244, 244, 245, 245, 245, 245, 245, 245, 245, 245, 245, 246, 246, 246, 247, 247, 247, 248, 248, 248, 248, 248, 248,
        248, 249, 249, 250, 251, 252, 252, 253, 254, 254, 255, 255, 255, 256, 256, 257, 257, 258, 258, 258, 259, 259, 259, 259, 259, 260, 260, 260, 260, 260,
        260, 260, 260, 260, 260, 261, 261, 261, 261, 261, 261, 261, 261, 261, 262, 262, 262, 263, 263, 264, 264, 264, 265, 265, 266, 266, 266, 267, 267, 267,
        268, 268, 268, 268, 268, 268, 268, 269, 269, 269, 269, 270, 270, 270, 270, 270, 270, 270, 270, 270, 270, 270, 270, 270, 270, 270, 270, 270, 270, 270,
        270, 270, 270, 270, 270, 269, 269, 268, 267, 267, 266, 266, 266, 265, 265, 265, 265, 265, 265, 265, 265, 265, 265, 265, 265, 265, 265, 265, 265, 264,
        264, 264, 264, 264, 264, 264, 264, 264, 264, 264, 264, 263, 263, 263, 263, 263, 263, 263, 262, 262, 262, 262, 262, 262, 262, 262, 261, 261, 261, 261,
        261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 262, 262, 262, 262, 262, 262, 262, 262, 262, 262, 262,
        263, 263, 263, 263, 263, 263, 263, 263, 263, 263, 263, 263, 263, 263, 263, 263, 263, 263, 263, 263, 263, 262, 262, 262, 262, 262, 262, 262, 262, 262,
        262, 262, 262, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261,
        261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 261, 260, 260, 260, 259,
        259, 259, 259, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 258, 257, 257, 257,
        257, 257, 257, 257, 257, 257, 257, 257, 257, 257, 257, 256, 256, 256, 255, 255, 254, 254, 254, 253, 253, 253, 253, 253, 252, 252, 251, 251, 250, 250,
        250, 250, 250, 249, 249, 249, 249, 248, 248, 248, 248, 247, 247, 247, 247, 246, 246, 246, 246, 246, 246, 246, 246, 246, 246, 246, 246, 246, 246, 246
    };
}
