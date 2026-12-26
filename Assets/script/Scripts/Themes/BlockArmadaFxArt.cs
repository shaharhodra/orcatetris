using UnityEngine;

// The enemies' and the powers' code-drawn pictures in Pirate mode, as the HTML game paints them.
// In game pixels from the board's top left cell corner (a cell is 22), ages in ms.
public static class BlockArmadaFxArt
{
    private const float Cell = BlockArmadaPixelLayer.Cell, Tile = Cell - 1f;

    private static Color32 Hex(int rgb) => BlockArmadaPixelArt.Hex(rgb);
    private static Color32 Hex(int rgb, float alpha) => BlockArmadaPixelArt.Fade(BlockArmadaPixelArt.Hex(rgb), alpha);
    private static int Round(float v) => BlockArmadaPixelArt.Round(v);

    /// <summary>A disc with a ragged edge, jag px deep; checkered paints every other pixel only.</summary>
    public static void Disc(IBlockArmadaCanvas g, float cx, float cy, float r, Color32 color, float jag = 0f, int seed = 0, bool checkered = false)
    {
        if (r < .5f) return;
        int x = Round(cx), y = Round(cy), reach = Mathf.CeilToInt(r);
        for (int j = -reach; j <= reach; j++)
        {
            if (Mathf.Abs(j) > r) continue;
            float half = jag > 0f ? Mathf.Sqrt(r * r - j * j) + (BlockArmadaPixelArt.Hash(j + 99, seed) - .5f) * jag * 2f
                : Mathf.Sqrt((r + .5f) * (r + .5f) - j * j) - .5f;
            int w = Mathf.Max(0, Round(half));
            if (!checkered) g.Fill(x - w, y + j, 2 * w + 1, 1f, color);
            else
                for (int i = -w; i <= w; i++)
                    if (((i + j + seed) & 1) == 0) g.Fill(x + i, y + j, 1f, 1f, color);
        }
    }

    // ---- the ships' shots ----

    /// <summary>A cannonball from ship to ship, this high at its middle; fire shot burns. t goes 0 to 1, age is from the firing.</summary>
    public static void Shell(IBlockArmadaCanvas g, Vector2 from, Vector2 to, float height, float t, float age, bool fire)
    {
        for (int i = 1; i < 6; i++)
        {
            Vector2 p = Arc(from, to, height, Mathf.Max(0f, t - i * .035f));
            float w = fire && i < 4 ? 2f : 1f;
            g.Fill(Round(p.x), Round(p.y), w, w, Hex(!fire ? 0xe2e8f4 : i < 3 ? 0xffd84a : 0xff7a28));
        }
        Vector2 at = Arc(from, to, height, t);
        if (fire) Disc(g, at.x, at.y, 4f, Hex(0xff7a28), 1f, Mathf.FloorToInt(age / 40f));
        Disc(g, at.x, at.y, 2.5f, Hex(fire ? 0xffe98f : 0x1b2233));
        g.Fill(Round(at.x - 1f), Round(at.y - 1f), 1f, 1f, fire ? BlockArmadaPixelArt.White : Hex(0x8c98b0));
        if (age < 90f) BlockArmadaPixelArt.Dot(g, Round(from.x), Round(from.y), 3, Hex(0xffe98f));
    }

    /// <summary>The pirates' aim closing on our ship, with the seconds left to stop it; closed goes 0 to 1.</summary>
    public static void AimAtShip(IBlockArmadaCanvas g, Vector2 at, float closed, int seconds, float age)
    {
        float r = Round(26f - 11f * closed), blinkMs = closed > .6f ? 90f : 180f;
        Color32 c = Mathf.FloorToInt(age / blinkMs) % 2 != 0 ? BlockArmadaPixelArt.White : Hex(0xff5a5a);
        float x = Round(at.x), y = Round(at.y);
        for (int pass = 0; pass < 2; pass++)                    // a dark edge, then the brackets
        {
            float o = pass == 0 ? 1f : 0f;
            Color32 color = pass == 0 ? Hex(0x06142a) : c;
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 != 0 ? x + r - 7f : x - r, sy = i > 1 ? y + r - 1f : y - r;
                g.Fill(sx - o, sy - o, 8f + 2f * o, 2f + 2f * o, color);
                g.Fill((i % 2 != 0 ? x + r - 1f : x - r) - o, (i > 1 ? y + r - 7f : y - r) - o, 2f + 2f * o, 8f + 2f * o, color);
            }
        }
        if (seconds > 0) BlockArmadaPixelArt.Text(g, seconds.ToString(), x, y - 7f, 2, BlockArmadaPixelArt.White, Hex(0x7a1020));
    }

    /// <summary>A place on a throw from one point to another, this high at its middle.</summary>
    public static Vector2 Arc(Vector2 from, Vector2 to, float height, float t) =>
        Vector2.LerpUnclamped(from, to, t) - new Vector2(0f, Mathf.Sin(t * Mathf.PI) * height);

    // ---- the shark ----

    /// <summary>Where the fin is as it circles a gem once (620 ms), from the gem's middle: the fin's top left.</summary>
    public static Vector2 FinAt(Vector2 gem, float age, out bool towards)
    {
        float turn = age / 620f * Mathf.PI * 2f - Mathf.PI / 2f;
        towards = Mathf.Sin(turn) > 0f;
        return new Vector2(Round(gem.x + Mathf.Cos(turn) * 15f) - 5f, Round(gem.y + Mathf.Sin(turn) * 10f) - 6f);
    }

    /// <summary>The foam line under the fin.</summary>
    public static void FinWake(IBlockArmadaCanvas g, Vector2 fin, bool towards)
    {
        g.Fill(fin.x - 1f, fin.y + 9f, 13f, 1f, BlockArmadaPixelArt.White);
        g.Fill(fin.x + (towards ? 12f : -4f), fin.y + 9f, 3f, 1f, Hex(0xbfeeff));
    }

    /// <summary>The jaws are shut this long after they start to close.</summary>
    public const float JawsShut = 170f, JawsLife = 600f;

    /// <summary>Jaws snapping shut round a gem.</summary>
    public static void Jaws(IBlockArmadaCanvas g, Vector2 gem, float age)
    {
        if (age > JawsLife || (age > 440f && Mathf.FloorToInt(age / 50f) % 2 != 0)) return;
        float shut = age < JawsShut ? Mathf.Pow(age / JawsShut, 2f) : 1f;
        int gap = Round(26f - 23f * shut), rattle = age > JawsShut && age < 380f ? Round(Mathf.Sin(age / 14f) * 1.5f) : 0;
        float x = Round(gem.x) + rattle, y = Round(gem.y);
        if (age < 175f) g.Fill(x - 15f, y - gap, 31f, 2 * gap, Hex(0x3a0812, .5f));
        for (int side = -1; side <= 1; side += 2)
        {
            float gum = y + side * gap;
            g.Fill(x - 18f, side < 0 ? gum - 8f : gum + 2f, 37f, 7f, Hex(0x5a0a18));
            g.Fill(x - 17f, side < 0 ? gum - 7f : gum + 3f, 35f, 5f, Hex(0x9e1a32));
            g.Fill(x - 16f, side < 0 ? gum - 7f : gum + 3f, 33f, 1f, Hex(0xe0364a));
            for (int i = 0; i < 6; i++)
            {
                float tx = x - 16f + i * 6f + (side > 0 ? 3f : 0f);
                for (int k = 0; k < 3; k++)
                {
                    float ty = side < 0 ? gum - 1f + k : gum + 1f - k;
                    g.Fill(tx + k, ty, 5f - 2f * k, 1f, BlockArmadaPixelArt.White);
                    if (k < 2) g.Fill(tx + 4f - k, ty, 1f, 1f, Hex(0xbcc8dc));
                }
            }
        }
    }

    // ---- the orca ----

    /// <summary>
    /// The two columns and two rows she will smash, lit outwards from where they cross, the rest of
    /// the board dimmed. age is from when the aim came here; taken tells the cells with a gem.
    /// </summary>
    public static void Cross(IBlockArmadaCanvas g, int col, int row, int columns, int rows, System.Func<int, int, bool> taken, float age, float now)
    {
        Color32 dim = Hex(0x021226, .55f), gold = Hex(0xffd84a), white = BlockArmadaPixelArt.White;
        g.Fill(-4f, -4f, columns * Cell + 8f, 4f, dim);
        g.Fill(-4f, rows * Cell, columns * Cell + 8f, 4f, dim);
        g.Fill(-4f, 0f, 4f, rows * Cell, dim);
        g.Fill(columns * Cell, 0f, 4f, rows * Cell, dim);
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < columns; c++)
            {
                float x = c * Cell, y = r * Cell;
                bool inRow = r == row || r == row + 1, inCol = c == col || c == col + 1, core = inRow && inCol;
                float d = Mathf.Max(Mathf.Abs(r - row - .5f), Mathf.Abs(c - col - .5f)) - .5f, t = age - d * 26f;
                if ((!inRow && !inCol) || t < 0f)
                {
                    g.Fill(x, y, Cell, Cell, dim);
                    continue;
                }
                float pulse = Mathf.Max(0f, Mathf.Sin(now / 120f - d * .85f));       // keeps running down the arms
                bool pop = t < 90f, hot = pulse > .75f, gem = taken(c, r);
                if (!gem) g.Fill(x, y, Tile, Tile, Hex(core ? 0x5a0a18 : 0x3a0a18));
                if (gem || core || hot || pop)
                {
                    Color32 edge = hot || pop ? white : core ? gold : Hex(0xe0364a);
                    g.Fill(x, y, Tile, 1f, edge);
                    g.Fill(x, y + 20f, Tile, 1f, edge);
                    g.Fill(x, y + 1f, 1f, 19f, edge);
                    g.Fill(x + 20f, y + 1f, 1f, 19f, edge);
                }
                if (gem)
                {
                    if (pop) g.Fill(x, y, Tile, Tile, Hex(0xffffff, .75f));
                    else if (pulse > .5f) g.Fill(x + 1f, y + 1f, 19f, 19f, Hex(0xffffff, (pulse - .5f) * 1.1f));
                    if (hot)
                    {
                        g.Fill(x + 13f, y + 4f, 5f, 1f, white);
                        g.Fill(x + 15f, y + 2f, 1f, 5f, white);
                    }
                    continue;
                }
                Color32 mark = hot ? white : core ? gold : Hex(0x9e1a32);
                g.Fill(x + 10f, y + 8f, 1f, 5f, mark);
                g.Fill(x + 8f, y + 10f, 5f, 1f, mark);
                if (hot) g.Fill(x + 9f, y + 9f, 3f, 3f, mark);
            }

        // Where the blow lands.
        float o = 3f + Round((.5f + .5f * Mathf.Sin(now / 110f)) * 2f), a = col * Cell - o, b = col * Cell + 38f + o, top = row * Cell - o, low = row * Cell + 38f + o;
        Color32 corner = Mathf.FloorToInt(now / 140f) % 2 != 0 ? white : gold;
        for (int i = 0; i < 4; i++)
        {
            bool right = i % 2 != 0, down = i > 1;
            g.Fill(right ? b - 6f : a, down ? low : top, 7f, 2f, corner);
            g.Fill(right ? b : a, down ? low - 6f : top, 2f, 7f, corner);
        }
    }

    /// <summary>The comic burst where she lands (320 ms).</summary>
    public static void Blow(IBlockArmadaCanvas g, Vector2 at, float age)
    {
        if (age >= 320f || (age >= 256f && Mathf.FloorToInt(age / 40f) % 2 == 0)) return;
        float r = 22f + 28f * BlockArmadaPixelArt.EaseOut(age / 120f);
        BlockArmadaPixelArt.Star(g, at.x, at.y, r + 4f, r * .45f, 12, .2f, Hex(0xc41c34), 7);
        BlockArmadaPixelArt.Star(g, at.x, at.y, r, r * .4f, 12, .2f, Hex(0xffd84a), 7);
        BlockArmadaPixelArt.Star(g, at.x, at.y, r * .62f, r * .3f, 12, .2f, BlockArmadaPixelArt.White, 7);
    }

    /// <summary>The gold light round her button, and the arrow that points at it; the button's place is in game px.</summary>
    public static void ButtonGlow(IBlockArmadaCanvas g, Rect button, float now)
    {
        float pulse = (Mathf.Sin(now / 200f) + 1f) / 2f;
        Glow(6f + Round(pulse * 2f), .18f);
        Glow(4f, .3f);
        Glow(2f, .5f);

        float x = button.xMax + 6f + Mathf.FloorToInt(now / 200f) % 2 * 2f, y = Round(button.center.y) - 4f;
        for (int pass = 0; pass < 2; pass++)
            for (int r = 0; r < 9; r++)
            {
                float w = r < 5 ? r + 1f : 9f - r;
                if (pass == 0) g.Fill(x + 6f - w, y + r + 1f, w + 1f, 1f, Hex(0x12060a));
                else g.Fill(x + 5f - w, y + r, w, 1f, Hex(0xffd84a));
            }

        void Glow(float reach, float alpha) => BlockArmadaPixelArt.RoundRect(g, button.x - reach, button.y - reach,
            button.width + 2f * reach, button.height + 2f * reach, 7f + reach, Hex(0xffd84a, alpha));
    }

    // ---- the powers ----

    public const float BoomLife = 460f, TideLife = 460f, TideMsPerCell = 28f;

    /// <summary>The powder keg's fireball, layered and ragged.</summary>
    public static void Boom(IBlockArmadaCanvas g, Vector2 at, float age, int seed)
    {
        float grow = BlockArmadaPixelArt.EaseOut(age / 180f), shrink = age < 200f ? 1f : Mathf.Max(0f, 1f - (age - 200f) / 260f);
        float r = (8f + 22f * grow) * shrink;
        seed += Mathf.FloorToInt(age / 50f);
        if (age < 90f) Disc(g, at.x, at.y, 30f + age / 6f, BlockArmadaPixelArt.White, 2f, seed);
        Disc(g, at.x, at.y, r, Hex(age < 260f ? 0xc41c34 : 0x5a1a1a), 3f, seed);
        Disc(g, at.x, at.y - r * .08f, r * .78f, Hex(age < 300f ? 0xff7a28 : 0x9e3a1a), 3f, seed + 1);
        if (age < 320f) Disc(g, at.x, at.y - r * .15f, r * .5f, Hex(0xffd84a), 2f, seed + 2);
        if (age < 160f) Disc(g, at.x, at.y - r * .2f, r * .26f, BlockArmadaPixelArt.White, 1f, seed + 3);
    }

    /// <summary>Four curling wave fronts racing out from a cell along its row and its column.</summary>
    public static void Tide(IBlockArmadaCanvas g, int col, int row, int columns, int rows, float age)
    {
        float d = age / TideMsPerCell * Cell, cx = (col + .5f) * Cell - .5f, cy = (row + .5f) * Cell - .5f, w = columns * Cell, h = rows * Cell;
        float fade = age < 280f ? 1f : 1f - (age - 280f) / 180f;
        int frame = Mathf.FloorToInt(age / 40f);
        float x0 = Mathf.Max(-2f, cx - d), x1 = Mathf.Min(w + 1f, cx + d), y0 = Mathf.Max(-2f, cy - d), y1 = Mathf.Min(h + 1f, cy + d);
        Color32 water = Hex(0x9fe0ff, .3f * fade);
        g.Fill(Round(x0), row * Cell - 1f, Round(x1 - x0), Tile + 2f, water);
        g.Fill(col * Cell - 1f, Round(y0), Tile + 2f, Round(y1 - y0), water);
        for (int way = 0; way < 4; way++)
        {
            int dx = way == 0 ? 1 : way == 1 ? -1 : 0, dy = way == 2 ? 1 : way == 3 ? -1 : 0;
            float px = cx + dx * d, py = cy + dy * d;
            if (px < -8f || px > w + 8f || py < -8f || py > h + 8f) continue;
            for (int b = -12; b <= 12; b++)
            {
                int f = Round(BlockArmadaPixelArt.Hash(b + 50, frame) * 3f);
                if (Mathf.Abs(b) > 10 && f < 2) continue;
                for (int a = -9; a <= f; a++)
                {
                    if (a <= -5 && ((a + b) & 1) == 0) continue;
                    Color32 c = a <= -5 ? Hex(0x3fe0f5) : a <= -2 ? Hex(0x9fe0ff) : BlockArmadaPixelArt.White;
                    g.Fill(Round(dx != 0 ? px + a * dx : cx + b), Round(dy != 0 ? py + a * dy : cy + b), 1f, 1f, c);
                }
            }
        }
    }

    /// <summary>The streaks behind an anchor falling down a column, from its cell's top to where it is now.</summary>
    public static void AnchorTrail(IBlockArmadaCanvas g, float x, float top, float y, float now)
    {
        g.Fill(x + 7f, top, 5f, y - top + 4f, Hex(0xffffff, .5f));
        g.Fill(x + 3f, top, 13f, y - top, Hex(0xffffff, .25f));
        for (int i = 0; i < 5; i++)
            g.Fill(x + 1f + (i * 7 + Mathf.FloorToInt(now / 30f)) % 18, Round(y - 10f - BlockArmadaPixelArt.Hash(i, Mathf.FloorToInt(now / 40f)) * 40f),
                1f, 10f, Hex(0xffffff, .7f));
    }

    /// <summary>The starfish's turning rays; k goes 0 to 1 as they grow.</summary>
    public static void StarRays(IBlockArmadaCanvas g, Vector2 at, float k, float age)
    {
        for (int i = 0; i < 10; i++)
        {
            float a = i * Mathf.PI / 5f + age / 600f;
            for (float q = 22f; q < 22f + 26f * k; q += 2f)
            {
                float w = 1f + Mathf.Floor(q / 18f);
                g.Fill(Round(at.x + Mathf.Cos(a) * q), Round(at.y + Mathf.Sin(a) * q), w, w, Hex(i % 2 != 0 ? 0xffe98f : 0xffffff, .55f * k));
            }
        }
    }

    /// <summary>Light streaming up out of the opened treasure chest.</summary>
    public static void ChestLight(IBlockArmadaCanvas g, Vector2 at, float alpha)
    {
        const int reach = 34, rays = 22;
        const float step = 2f * Mathf.PI / rays;
        float x0 = Round(at.x), y0 = Round(at.y);
        for (int y = -reach; y <= 0; y++)
            for (int x = -reach; x <= reach; x++)
            {
                float d = Mathf.Sqrt(x * x + y * y);
                if (d < 4f || d > reach) continue;
                float a = Mathf.Atan2(y, x) + Mathf.PI / 2f;                  // from straight up
                if (Mathf.Abs(a) > 1.1f) continue;
                int i = Round(a / step);
                if (Mathf.Abs(a / step - i) * step * d > .8f + d * .07f) continue;
                g.Fill(x0 + x, y0 + y, 1f, 1f, Hex(i % 2 == 0 ? 0xffe98f : 0xfff4c2, alpha));
            }
    }

    /// <summary>A flying thing's trail: count dots at earlier moments of its flight, the nearest ones light.</summary>
    public static void Trail(IBlockArmadaCanvas g, Vector2 from, Vector2 to, float height, float t, int count, float gap, Color32 light, Color32 deep)
    {
        for (int i = 1; i <= count; i++)
        {
            float u = Mathf.Max(0f, t - i * gap);
            Vector2 p = Thrown(from, to, height, u);
            g.Fill(Round(p.x), Round(p.y), 2f, 2f, i < 3 ? light : deep);
        }
    }

    /// <summary>A throw that starts fast and lands softly.</summary>
    public static Vector2 Thrown(Vector2 from, Vector2 to, float height, float t) =>
        Vector2.LerpUnclamped(from, to, BlockArmadaPixelArt.EaseOut(t)) - new Vector2(0f, Mathf.Sin(t * Mathf.PI) * height);

    // ---- a special charging up before it goes off ----

    /// <summary>How a special's tile sits while it charges (t from 0 to 1): moved by offset and this much larger.</summary>
    public static float WindUpPose(BlockArmadaSpecial type, int col, int row, float t, float now, out Vector2 offset)
    {
        offset = Vector2.zero;
        switch (type)
        {
            case BlockArmadaSpecial.Bomb:
                offset.x = Round((BlockArmadaPixelArt.Hash(Mathf.FloorToInt(now / 30f), col * 9 + row) - .5f) * 4f * t);
                return 1f + .4f * t * t;
            case BlockArmadaSpecial.Anchor:
                offset = new Vector2(t > .5f ? Round(Mathf.Sin(now / 12f)) : 0f, Round(-7f * BlockArmadaPixelArt.EaseOut(t)));
                return 1f + .1f * t;
            case BlockArmadaSpecial.Tide:
                return 1f + .25f * Mathf.Sin(t * Mathf.PI);
            default:
                return 1f + .2f * t;
        }
    }

    /// <summary>What is painted over the charging tile.</summary>
    public static void WindUp(IBlockArmadaCanvas g, BlockArmadaSpecial type, int col, int row, float t, float now)
    {
        float cx = (col + .5f) * Cell - .5f, cy = (row + .5f) * Cell - .5f;
        float scale = WindUpPose(type, col, row, t, now, out Vector2 offset);
        int size = Round(19f * scale);
        switch (type)
        {
            case BlockArmadaSpecial.Bomb:
                if (Mathf.FloorToInt(t * 10f) % 2 != 0)
                    g.Fill(Round(cx - 9.5f * scale) + offset.x, Round(cy - 9.5f * scale), size, size, Hex(t > .6f ? 0xffffff : 0xff5a3a, .5f + .3f * t));
                int spark = Mathf.FloorToInt(now / 40f);
                for (int i = 0; i < 4; i++)                                    // the fuse
                    g.Fill(Round(cx + 2f + (BlockArmadaPixelArt.Hash(i, spark) - .5f) * 10f), Round(cy - 10f * scale - BlockArmadaPixelArt.Hash(i + 9, spark) * 6f),
                        1f, 1f, Hex(0xffe98f));
                break;
            case BlockArmadaSpecial.Anchor:
                g.Fill(col * Cell + 4f, row * Cell + 18f, 11f, 1f, Hex(0xffffff, .4f * t));
                break;
            case BlockArmadaSpecial.Tide:
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6f + t * 2f, r = 6f + 10f * t;
                    g.Fill(Round(cx + Mathf.Cos(a) * r), Round(cy + Mathf.Sin(a) * r), 1f, 1f, Hex(0xd8fbff));
                }
                break;
            default:
                g.Fill(Round(cx - size / 2f), Round(cy - size / 2f), size, size, Hex(0xffffff, .6f * t));
                break;
        }
    }
}
