using UnityEngine;

// The two bars of Pirate mode's battle, on the board's top edge: our ship's hearts on the left, and on
// the right the pirates' strength, red water running out towards their brass porthole. Painted in the
// manner of the HTML game's time bar. All in game pixels, times in ms.
public static class BlockArmadaBarArt
{
    public const float Width = 180f, Height = 15f;
    /// <summary>How long each of the two is.</summary>
    public const float Side = 86f;
    /// <summary>Where the pirates' bar starts, from ours.</summary>
    public const float TheirsAt = Width - Side;

    /// <summary>The middle of the porthole, from the bar's top left.</summary>
    public static readonly Vector2 Porthole = new Vector2(Width - 11f, Height * .5f);

    private static readonly Color32 Edge = BlockArmadaPixelArt.Hex(0x06142a), Rim = BlockArmadaPixelArt.Hex(0x7fd8f5);
    private static readonly Color32 SeaMid = BlockArmadaPixelArt.Hex(0x1b6fb8), SeaLow = BlockArmadaPixelArt.Hex(0x13549a);
    private static readonly Color32 Pale = BlockArmadaPixelArt.Hex(0xbfeeff);
    private static readonly Color32[] Red = Ramp(0xfff0ec, 0xffb8ae, 0xff8a80, 0xff6a6a, 0xf04656, 0xe0364a, 0xb8243c, 0x86142c);

    private static Color32[] Ramp(params int[] rgb)
    {
        var c = new Color32[rgb.Length];
        for (int i = 0; i < rgb.Length; i++) c[i] = BlockArmadaPixelArt.Hex(rgb[i]);
        return c;
    }

    private static float Half(float v) => BlockArmadaPixelArt.Round(v * 2f) * .5f;

    private static void Glass(IBlockArmadaCanvas g, float x, float y)
    {
        BlockArmadaPixelArt.RoundRect(g, x - 2f, y - 2f, Side + 4f, Height + 4f, 4f, Edge);
        BlockArmadaPixelArt.RoundRect(g, x - 1f, y - 1f, Side + 2f, Height + 2f, 3.5f, Rim);
        BlockArmadaPixelArt.RoundRect(g, x, y, Side, Height, 3f, BlockArmadaPixelArt.Hex(0x061c38), BlockArmadaPixelArt.Hex(0x0a2a52), 1.5f);
    }

    /// <summary>Our ship's hearts, out of the most it can have; on the last one it blinks.</summary>
    public static void Ours(IBlockArmadaCanvas g, float x, float y, int hearts, int most, bool lit)
    {
        Glass(g, x, y);
        float step = (Side - 4f) / Mathf.Max(1, most);
        for (int i = 0; i < most; i++)
        {
            float left = x + 2f + i * step;
            bool full = i < hearts;
            Color32 color = full ? hearts == 1 && lit ? BlockArmadaPixelArt.White : BlockArmadaPixelArt.Hex(0xff4a5e) : BlockArmadaPixelArt.Hex(0x1d3f6e);
            if (step < 10f)                                    // too many for hearts: plain blocks
            {
                g.Fill(Half(left), y + 3f, Mathf.Max(.5f, Half(step - 1f)), Height - 6f, color);
                continue;
            }
            Heart(g, Half(left + (step - 9f) * .5f), y + 3.5f, color, full);
        }
    }

    private static readonly int[] HeartRows = { 0b011000110, 0b111101111, 0b111111111, 0b111111111, 0b011111110, 0b001111100, 0b000111000, 0b000010000 };

    private static void Heart(IBlockArmadaCanvas g, float x, float y, Color32 color, bool full)
    {
        for (int r = 0; r < HeartRows.Length; r++)
            for (int c = 0; c < 9; c++)
                if ((HeartRows[r] >> (8 - c) & 1) != 0) g.Fill(x + c, y + r, 1f, 1f, color);
        if (!full) return;
        g.Fill(x + 2f, y + 1f, 1f, 2f, BlockArmadaPixelArt.Hex(0xffc9b8));
        g.Fill(x + 6f, y + 4f, 1f, 1f, BlockArmadaPixelArt.Hex(0xb8243c));
        g.Fill(x + 5f, y + 5f, 1f, 1f, BlockArmadaPixelArt.Hex(0xb8243c));
    }

    /// <summary>The pirates' strength (0 to 1, and as a number); their porthole is red while they aim. x is the pair's left.</summary>
    public static void Theirs(IBlockArmadaCanvas g, float x, float y, float left, int number, bool aiming, float now)
    {
        float start = x + TheirsAt;
        Glass(g, start, y);
        float ix = start + 2f, end = x + Width - 18f;
        Water(g, ix, Half(ix + (1f - Mathf.Clamp01(left)) * (end - ix)), end + 9f, y + 2f, Height - 4f, Red, 0, now);
        if (number > 0) BlockArmadaPixelArt.Text(g, number.ToString(), Half((ix + end) * .5f), y + 4f, 1, BlockArmadaPixelArt.White, Edge);
        PortholeRing(g, x + Porthole.x, y + Porthole.y, aiming);
    }

    // Six clean steps, deep on the right to light on the left, cut at the front.
    private static void Water(IBlockArmadaCanvas g, float start, float front, float end, float y, float h, Color32[] ramp, int lift, float now)
    {
        float w = end - front;
        if (w <= 3f) return;
        float step = (end - start) / 6f;
        for (int k = 0; k < 6; k++)
        {
            float a = Mathf.Max(front, Half(start + step * k)), b = Half(start + step * (k + 1));
            if (b <= a) continue;
            int tone = Mathf.Clamp(k + 1 - lift, 1, 6);
            g.Fill(a, y, b - a, h, ramp[tone]);
            g.Fill(a, y, b - a, 1f, ramp[tone - 1]);
            g.Fill(a, y + h - 1f, b - a, 1f, ramp[tone + 1]);
        }
        // The current runs towards the porthole.
        for (int i = 0; i < 6; i++)
        {
            float at = Half((i * 31 + now / 34f) % (w + 20f) - 6f);
            if (at > 5f && at < w - 10f) g.Fill(front + at, y + 5f + i % 3 * .5f, i % 2 != 0 ? 3f : 1.5f, .5f, ramp[0]);
        }
        // White foam along the front, and bubbles breaking off it.
        g.Fill(front, y, 1f, h, BlockArmadaPixelArt.White);
        for (int i = 0; i < 3; i++)
        {
            float t = (now / 420f + i / 3f) % 1f;
            float bx = Half(front - 2f - t * 8f), by = Half(y + 2.5f + i * 2.5f - Mathf.Sin(t * Mathf.PI) * 3f);
            if (t < .45f) BlockArmadaPixelArt.HalfRing(g, bx, by, 1f, BlockArmadaPixelArt.White);
            else g.Fill(bx, by, .5f, .5f, BlockArmadaPixelArt.White);
        }
    }

    private static void PortholeRing(IBlockArmadaCanvas g, float x, float y, bool danger)
    {
        BlockArmadaPixelArt.Disc(g, x, y, 11.5f, Edge);
        BlockArmadaPixelArt.Disc(g, x, y, 10.5f, BlockArmadaPixelArt.Hex(0xb97800));
        BlockArmadaPixelArt.Disc(g, x, y, 10.5f, BlockArmadaPixelArt.Hex(0xf5a90c), y - 1f);
        BlockArmadaPixelArt.Disc(g, x, y, 10.5f, BlockArmadaPixelArt.Hex(0xffd84a), y - 6.5f);
        for (int i = 0; i < 4; i++)
        {
            float rx = Half(x + (i % 2 == 0 ? -6.6f : 6.6f)) - .5f, ry = Half(y + (i < 2 ? -6.6f : 6.6f)) - .5f;
            g.Fill(rx, ry, 1f, 1f, BlockArmadaPixelArt.Hex(0x7a4a00));
            g.Fill(rx, ry, .5f, .5f, BlockArmadaPixelArt.Hex(0xfff6c4));
        }
        BlockArmadaPixelArt.Disc(g, x, y, 8.5f, BlockArmadaPixelArt.Hex(0x5a3400));
        BlockArmadaPixelArt.Disc(g, x, y, 7.5f, BlockArmadaPixelArt.Hex(danger ? 0x9e1a32 : 0x1b62c4));
        BlockArmadaPixelArt.Disc(g, x, y, 7.5f, BlockArmadaPixelArt.Hex(danger ? 0xe0364a : 0x2f86e6), y + 2f);
        BlockArmadaPixelArt.Disc(g, x, y, 7.5f, BlockArmadaPixelArt.Hex(danger ? 0xffc9b8 : 0x9fe0ff), y - 1f);
        g.Fill(x - 5.5f, y - 6f, 1.5f, .5f, BlockArmadaPixelArt.White);
        g.Fill(x - 6f, y - 5.5f, .5f, 1f, BlockArmadaPixelArt.White);
    }

    /// <summary>One of the bars lighting up in a colour, fading over 320 ms. x is the bar's own left.</summary>
    public static void Flash(IBlockArmadaCanvas g, float x, float y, float width, Color32 color, float age)
    {
        if (age < 0f || age >= 320f) return;
        g.Fill(x + 2f, y + 2f, width, Height - 4f, BlockArmadaPixelArt.Fade(color, .65f * (1f - age / 320f)));
    }

    /// <summary>Thin red lines above and below our bar.</summary>
    public static void DangerLines(IBlockArmadaCanvas g, float x, float y)
    {
        g.Fill(x + 2f, y - 1f, Side - 4f, 1f, BlockArmadaPixelArt.Hex(0xff5a5a));
        g.Fill(x + 2f, y + Height, Side - 4f, 1f, BlockArmadaPixelArt.Hex(0xff5a5a));
    }

    /// <summary>A small tag (our ship's level), sitting on the left end of the bar whose top left is (x, y).</summary>
    public static void Tag(IBlockArmadaCanvas g, float x, float y, string text)
    {
        x += 2f;
        y -= 13f;
        float letters = BlockArmadaPixelFont.Width(text, 1), w = Mathf.Ceil(letters) + 10f;
        BlockArmadaPixelArt.RoundRect(g, x - 1.5f, y - 1.5f, w + 3f, 13f, 5f, Edge);
        BlockArmadaPixelArt.RoundRect(g, x - .5f, y - .5f, w + 1f, 11f, 4.5f, Rim);
        BlockArmadaPixelArt.RoundRect(g, x, y, w, 10f, 4f, SeaMid, SeaLow, 5f);
        float tx = Half(x + (w - letters) * .5f);
        BlockArmadaPixelFont.Draw(g, text, tx, y + 2.5f, 1, Edge);
        BlockArmadaPixelFont.Draw(g, text, tx, y + 1.5f, 1, Pale);
    }
}
