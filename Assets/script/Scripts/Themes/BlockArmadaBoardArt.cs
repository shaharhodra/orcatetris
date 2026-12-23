using UnityEngine;

// What Pirate mode paints on and around the board and the tray, as the HTML game paints it: the gold
// bulbs of a combo, the hint's marching dashes and the light behind the tray's pieces. In game pixels
// from the board's top left cell corner (a cell is 22), times in ms.
public static class BlockArmadaBoardArt
{
    private const float Cell = BlockArmadaPixelLayer.Cell, Tile = Cell - 1f;

    /// <summary>How long the bulbs shine at this strength (1 to 3).</summary>
    public static float LightsLife(int strength) => 900f + 200f * strength;

    /// <summary>A gold frame with marching bulbs around a board this many cells wide and high.</summary>
    public static void Lights(IBlockArmadaCanvas g, int columns, int rows, int strength, float age)
    {
        float life = LightsLife(strength);
        if (age < 0f || age > life) return;
        float alpha = age < life - 220f ? 1f : (life - age) / 220f;
        const float a = -4f;
        float w = columns * Cell + 8f, h = rows * Cell + 8f;
        Color32 gold = BlockArmadaPixelArt.Fade(BlockArmadaPixelArt.Hex(0xffd84a), alpha);
        g.Fill(a, a, w, 1f, gold);
        g.Fill(a, a + h - 1f, w, 1f, gold);
        g.Fill(a, a + 1f, 1f, h - 2f, gold);
        g.Fill(a + w - 1f, a + 1f, 1f, h - 2f, gold);

        int phase = Mathf.FloorToInt(age / 80f), k = 0;
        for (float i = 0f; i < 2f * (w + h - 2f); i += 6f, k++)
        {
            Vector2 p = Around(i, a, w - 1f, h - 1f);
            int on = (k + phase) % 3;
            Color32 bulb = BlockArmadaPixelArt.Hex(on == 0 ? 0xffffff : on == 1 ? 0xffe98f : 0xf5a90c);
            g.Fill(p.x - 1f, p.y - 1f, 2f, 2f, BlockArmadaPixelArt.Fade(bulb, alpha));
            if (on != 0) continue;
            g.Fill(p.x - 1.5f, p.y - .5f, 3f, 1f, BlockArmadaPixelArt.Fade(bulb, alpha * .5f));
            g.Fill(p.x - .5f, p.y - 1.5f, 1f, 3f, BlockArmadaPixelArt.Fade(bulb, alpha * .5f));
        }
    }

    // A place on the frame, i px clockwise from its top left corner.
    private static Vector2 Around(float i, float a, float w, float h)
    {
        if (i < w) return new Vector2(a + i, a);
        i -= w;
        if (i < h) return new Vector2(a + w, a + i);
        i -= h;
        if (i < w) return new Vector2(a + w - i, a + h);
        return new Vector2(a, a + h - (i - w));
    }

    /// <summary>One cell of the suggested spot; dashes only on the sides where the piece ends.</summary>
    public static void Hint(IBlockArmadaCanvas g, int col, int row, bool above, bool below, bool before, bool after, float now)
    {
        float x = col * Cell, y = row * Cell;
        Color32 light = BlockArmadaPixelArt.Hex(0xffe98f), dark = BlockArmadaPixelArt.Hex(0x7a3b00);
        g.Fill(x, y, Tile, Tile, BlockArmadaPixelArt.Fade(light, .16f + .1f * (Mathf.FloorToInt(now / 240f) % 2)));
        int march = Mathf.FloorToInt(now / 120f) % 4;
        for (int i = 0; i < 21; i++)
        {
            Color32 c = (i + march) % 4 < 2 ? light : dark;
            if (!above) g.Fill(x + i, y, 1f, 1f, c);
            if (!below) g.Fill(x + 20 - i, y + 20f, 1f, 1f, c);
            if (!before) g.Fill(x, y + 20 - i, 1f, 1f, c);
            if (!after) g.Fill(x + 20f, y + i, 1f, 1f, c);
        }
    }

    /// <summary>The arrow over the piece to play, pointing down at (x, y + 4).</summary>
    public static void HintArrow(IBlockArmadaCanvas g, float x, float y)
    {
        Color32 dark = BlockArmadaPixelArt.Hex(0x0b2f58), light = BlockArmadaPixelArt.Hex(0xffe98f);
        g.Fill(x - 4f, y - 1f, 9f, 3f, dark);
        for (int i = 0; i < 3; i++) g.Fill(x - 3f + i, y + 2f + i, 7f - 2f * i, 1f, dark);
        for (int i = 0; i < 4; i++) g.Fill(x - 3f + i, y + i, 7f - 2f * i, 1f, light);
    }

    private static readonly int[] HaloColors = { 0x3fe0f5, 0x9fe0ff, 0xd8f4ff };

    /// <summary>A piece's drop shadow on the seabed: one of its tiles, its top left at (x, y).</summary>
    public static void TrayShadow(IBlockArmadaCanvas g, float x, float y, float size) =>
        g.Fill(x + 1f, y + 3f, size, size, BlockArmadaPixelArt.Fade(BlockArmadaPixelArt.Hex(0x021226), .45f));

    /// <summary>One of the three layers (0 the widest) of the light behind a tile; pulse goes 0 to 1.</summary>
    public static void TrayHalo(IBlockArmadaCanvas g, float x, float y, float size, int ring, float pulse)
    {
        float grow = 3f - ring;
        float alpha = ring == 0 ? .1f + .08f * pulse : ring == 1 ? .22f + .12f * pulse : .5f + .2f * pulse;
        g.Fill(x - grow, y - grow, size + 2f * grow, size + 2f * grow, BlockArmadaPixelArt.Fade(BlockArmadaPixelArt.Hex(HaloColors[ring]), alpha));
    }
}
