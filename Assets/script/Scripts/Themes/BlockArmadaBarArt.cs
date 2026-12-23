using UnityEngine;

// The time bar of Pirate mode, painted as the HTML game paints it: water running out towards the
// brass porthole on the right, over a striped danger stretch. All in game pixels, times in ms.
public static class BlockArmadaBarArt
{
    public const float Width = 180f, Height = 15f;

    /// <summary>The middle of the porthole, from the bar's top left.</summary>
    public static readonly Vector2 Porthole = new Vector2(Width - 11f, Height * .5f);

    private static readonly Color32 Edge = BlockArmadaPixelArt.Hex(0x06142a), Rim = BlockArmadaPixelArt.Hex(0x7fd8f5);
    private static readonly Color32 SeaMid = BlockArmadaPixelArt.Hex(0x1b6fb8), SeaLow = BlockArmadaPixelArt.Hex(0x13549a);
    private static readonly Color32 Pale = BlockArmadaPixelArt.Hex(0xbfeeff);
    private static readonly Color32[] Green = Ramp(0xf0ffe0, 0xc6f7a0, 0x9cee78, 0x6ae06a, 0x3fd277, 0x22b26a, 0x14905a, 0x0e6a4a);
    private static readonly Color32[] Yellow = Ramp(0xfffbe0, 0xfff0a0, 0xffe066, 0xffd84a, 0xf5b01e, 0xf5a90c, 0xd98a00, 0xa86400);
    private static readonly Color32[] Red = Ramp(0xfff0ec, 0xffb8ae, 0xff8a80, 0xff6a6a, 0xf04656, 0xe0364a, 0xb8243c, 0x86142c);

    private static Color32[] Ramp(params int[] rgb)
    {
        var c = new Color32[rgb.Length];
        for (int i = 0; i < rgb.Length; i++) c[i] = BlockArmadaPixelArt.Hex(rgb[i]);
        return c;
    }

    private static float Half(float v) => BlockArmadaPixelArt.Round(v * 2f) * .5f;

    /// <summary>The bar with this part of the time left (0 to 1). In danger the water and the glass are red; lit is the bright half of the blink.</summary>
    public static void Bar(IBlockArmadaCanvas g, float x, float y, float left, bool danger, bool lit, float now)
    {
        BlockArmadaPixelArt.RoundRect(g, x - 2f, y - 2f, Width + 4f, Height + 4f, 4f, Edge);
        BlockArmadaPixelArt.RoundRect(g, x - 1f, y - 1f, Width + 2f, Height + 2f, 3.5f, Rim);
        BlockArmadaPixelArt.RoundRect(g, x, y, Width, Height, 3f, BlockArmadaPixelArt.Hex(0x061c38), BlockArmadaPixelArt.Hex(0x0a2a52), 1.5f);

        // The water's stretch: from ix to end, and on behind the porthole.
        float ix = x + 2f, end = x + Width - 18f, span = end - ix, top = y + 2f, h = Height - 4f;
        DangerStretch(g, end - BlockArmadaPixelArt.Round(span * .25f), end + 9f, top, h);
        for (int q = 1; q < 4; q++)
        {
            float mark = Half(end - span * q * .25f);
            g.Fill(mark, y + 1.5f, .5f, 1.5f, BlockArmadaPixelArt.Hex(0x3d6ea8));
            g.Fill(mark, y + Height - 2.5f, .5f, 1.5f, BlockArmadaPixelArt.Hex(0x3d6ea8));
        }
        Water(g, ix, Half(ix + (1f - Mathf.Clamp01(left)) * span), end + 9f, top, h,
            left > .5f ? Green : left > .25f ? Yellow : Red, danger && lit ? 2 : 0, now);
        PortholeRing(g, x + Porthole.x, y + Porthole.y, danger);
    }

    private static void DangerStretch(IBlockArmadaCanvas g, float from, float to, float y, float h)
    {
        g.Fill(from, y, to - from, h, BlockArmadaPixelArt.Hex(0x4a1226));
        for (float stripe = from; stripe < to + h; stripe += 4f)
            for (int j = 0; j < h * 2f; j++)
            {
                float a = Mathf.Max(from, stripe - j * .5f), b = Mathf.Min(to, stripe - j * .5f + 1f);
                g.Fill(a, y + j * .5f, b - a, .5f, BlockArmadaPixelArt.Hex(0x6e1a30));
            }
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

    /// <summary>The whole bar lighting up in a colour, fading over 320 ms.</summary>
    public static void Flash(IBlockArmadaCanvas g, float x, float y, Color32 color, float age)
    {
        if (age < 0f || age >= 320f) return;
        g.Fill(x + 3f, y + 2f, Width - 24f, Height - 4f, BlockArmadaPixelArt.Fade(color, .65f * (1f - age / 320f)));
    }

    /// <summary>Thin red lines above and below the bar.</summary>
    public static void DangerLines(IBlockArmadaCanvas g, float x, float y)
    {
        g.Fill(x + 2f, y - 1f, Width - 22f, 1f, BlockArmadaPixelArt.Hex(0xff5a5a));
        g.Fill(x + 2f, y + Height, Width - 22f, 1f, BlockArmadaPixelArt.Hex(0xff5a5a));
    }

    /// <summary>The wave's small tag, sitting on the left end of the bar whose top left is (x, y).</summary>
    public static void WaveTag(IBlockArmadaCanvas g, float x, float y, string text)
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
