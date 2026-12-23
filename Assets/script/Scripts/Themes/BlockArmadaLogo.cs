using System.Collections.Generic;
using UnityEngine;

// The title's chunky letters (BLOCK, ARMADA and the pause screen's PAUSED), one picture each so that
// they can drop in on their own: banded face, bevel, an extruded side and a dark outline, as the HTML
// game builds them. A letter is a grid of cells, 13 high; a cell is cellSize half game pixels.
public static class BlockArmadaLogo
{
    public enum Paint { Gold, Aqua }

    /// <summary>The outline and the start of the side round a letter, in cells: one before it and three after.</summary>
    private const int Before = 1, After = 3, Side = 2;

    private class Colors
    {
        public Color32[] face, side;
        public Color32 shine, lit, shade, outline;
    }

    private static readonly Colors gold = new Colors
    {
        face = Hexes(0xfff6c4, 0xffe98f, 0xffe98f, 0xffd84a, 0xffd84a, 0xffd84a, 0xf5c02a, 0xf5a90c, 0xf5a90c, 0xef9a08, 0xe88a06, 0xe07800, 0xd66a00),
        shine = BlockArmadaPixelArt.White, lit = BlockArmadaPixelArt.Hex(0xfff6c4), shade = BlockArmadaPixelArt.Hex(0xc45a00),
        side = Hexes(0xb84e00, 0x8a3400, 0x6a2200), outline = BlockArmadaPixelArt.Hex(0x2a0a06)
    };

    private static readonly Colors aqua = new Colors
    {
        face = Hexes(0xe6ffff, 0xbff4ff, 0x9cf0ff, 0x7ae8fa, 0x5fe0f6, 0x3fd0f0, 0x34c2ec, 0x28b2e6, 0x1ba8e0, 0x1597d4, 0x1088c8, 0x0e7fc0, 0x0b70b0),
        shine = BlockArmadaPixelArt.White, lit = BlockArmadaPixelArt.Hex(0xe6ffff), shade = BlockArmadaPixelArt.Hex(0x0a5aa0),
        side = Hexes(0x0a4c8c, 0x083872, 0x06265a), outline = BlockArmadaPixelArt.Hex(0x06102a)
    };

    private static readonly Dictionary<(char, Paint, int), Sprite> made = new Dictionary<(char, Paint, int), Sprite>();

    private static Color32[] Hexes(params int[] rgb) => System.Array.ConvertAll(rgb, BlockArmadaPixelArt.Hex);

    /// <summary>The light colour of a paint, for the sparks of a letter landing.</summary>
    public static Color32 Light(Paint paint) => Of(paint).lit;

    private static Colors Of(Paint paint) => paint == Paint.Gold ? gold : aqua;

    /// <summary>How many cells a letter is wide.</summary>
    public static int Cells(char letter) => letters[letter][0].Length;

    /// <summary>How many cells a word is wide, a cell between its letters.</summary>
    public static int Cells(string word)
    {
        int cells = -1;
        foreach (char c in word) cells += Cells(c) + 1;
        return cells;
    }

    /// <summary>
    /// Where a letter's picture goes when the letter's own top left is at (x, y), in game pixels.
    /// </summary>
    public static Rect Place(char letter, int cellSize, float x, float y)
    {
        float cell = cellSize * .5f;
        return new Rect(x - Before * cell, y - Before * cell, (Cells(letter) + Before + After) * cell, (letters[letter].Length + Before + After) * cell);
    }

    /// <summary>A letter's picture, made the first time it is asked for.</summary>
    public static Sprite Letter(char letter, Paint paint, int cellSize)
    {
        if (made.TryGetValue((letter, paint, cellSize), out Sprite sprite) && sprite != null) return sprite;
        Color32[] pixels = Draw(letter, paint, cellSize, out int w, out int h);
        var flipped = new Color32[pixels.Length];                    // a texture's first row is its lowest
        for (int y = 0; y < h; y++) System.Array.Copy(pixels, y * w, flipped, (h - 1 - y) * w, w);
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "BA_Letter_" + letter };
        tex.SetPixels32(flipped);
        tex.Apply(false, true);
        return made[(letter, paint, cellSize)] = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 100f);
    }

    /// <summary>Paints a letter, rows from the top.</summary>
    public static Color32[] Draw(char letter, Paint paint, int cell, out int width, out int height)
    {
        Colors p = Of(paint);
        bool[,] grid = Grid(letters[letter]);
        int columns = grid.GetLength(0), rows = grid.GetLength(1), depth = Side * cell;
        int w = (columns + Before + After) * cell, h = (rows + Before + After) * cell;

        var face = new bool[w * h];
        for (int y = 0; y < rows * cell; y++)
            for (int x = 0; x < columns * cell; x++)
                face[(y + cell) * w + x + cell] = grid[x / cell, y / cell];
        bool Face(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && face[y * w + x];

        var side = new int[w * h];                                   // how far along the side each pixel of it is
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                for (int d = 1; d <= depth && !Face(x, y); d++)
                    if (Face(x - d, y - d))
                    {
                        side[y * w + x] = d;
                        break;
                    }
        bool Body(int x, int y) => Face(x, y) || (x >= 0 && y >= 0 && x < w && y < h && side[y * w + x] > 0);

        var pixels = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (face[i])
                {
                    Color32 c = p.face[(y - cell) / cell];
                    if (!Face(x + 1, y) || !Face(x + 2, y) || !Face(x, y + 1) || !Face(x, y + 2)) c = p.shade;
                    if (!Face(x - 1, y) || !Face(x - 2, y) || !Face(x, y - 2)) c = p.lit;
                    if (!Face(x, y - 1)) c = p.shine;
                    pixels[i] = c;
                }
                else if (side[i] > 0)
                    pixels[i] = p.side[Mathf.Min(2, (side[i] > depth / 2 ? 1 : 0) + (Face(x - side[i], y - side[i] + 1) ? 0 : 1))];
                else if (NearBody(x, y))
                    pixels[i] = p.outline;
            }

        // A glint in each inner corner.
        bool On(int x, int y) => x >= 0 && y >= 0 && x < columns && y < rows && grid[x, y];
        for (int y = 1; y < rows; y++)
            for (int x = 1; x < columns; x++)
                if (On(x, y) && !On(x - 1, y - 1) && On(x - 1, y) && On(x, y - 1) && !On(x, y - 2))
                    for (int k = 0; k < 4; k++)
                        pixels[((y + 1) * cell + k / 2) * w + (x + 1) * cell + k % 2] = p.shine;

        width = w;
        height = h;
        return pixels;

        bool NearBody(int x, int y)
        {
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                    if (Body(x + dx, y + dy)) return true;
            return false;
        }
    }

    // The letter's cells, [column, row], without its outer corners.
    private static bool[,] Grid(string[] rows)
    {
        int w = rows[0].Length, h = rows.Length;
        bool On(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && rows[y][x] == '1';
        var grid = new bool[w, h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                bool corner = (!On(x, y - 1) || !On(x, y + 1)) && (!On(x - 1, y) || !On(x + 1, y));
                grid[x, y] = On(x, y) && !(corner && (x == 0 || x == w - 1 || y == 0 || y == h - 1));
            }
        return grid;
    }

    private static readonly Dictionary<char, string[]> letters = new Dictionary<char, string[]>
    {
        { 'B', new[] { "11111111100", "11111111110", "11111111111", "11110001111", "11110001111", "11111111110", "11111111100", "11111111110", "11110001111", "11110001111", "11111111111", "11111111110", "11111111100" } },
        { 'L', new[] { "11110000000", "11110000000", "11110000000", "11110000000", "11110000000", "11110000000", "11110000000", "11110000000", "11110000000", "11110000000", "11111111111", "11111111111", "11111111111" } },
        { 'O', new[] { "11111111111", "11111111111", "11111111111", "11110001111", "11110001111", "11110001111", "11110001111", "11110001111", "11110001111", "11110001111", "11111111111", "11111111111", "11111111111" } },
        { 'C', new[] { "11111111111", "11111111111", "11111111111", "11110000000", "11110000000", "11110000000", "11110000000", "11110000000", "11110000000", "11110000000", "11111111111", "11111111111", "11111111111" } },
        { 'K', new[] { "11110001111", "11110011111", "11110111110", "11111111100", "11111111000", "11111110000", "11111110000", "11111111000", "11111111100", "11110111110", "11110011111", "11110001111", "11110001111" } },
        { 'A', new[] { "11111111111", "11111111111", "11111111111", "11110001111", "11110001111", "11110001111", "11111111111", "11111111111", "11111111111", "11110001111", "11110001111", "11110001111", "11110001111" } },
        { 'R', new[] { "11111111110", "11111111111", "11111111111", "11110001111", "11110001111", "11111111111", "11111111110", "11111111100", "11110111110", "11110011111", "11110001111", "11110001111", "11110001111" } },
        { 'M', new[] { "1111000001111", "1111100011111", "1111110111111", "1111111111111", "1111111111111", "1111111111111", "1111011101111", "1111001001111", "1111000001111", "1111000001111", "1111000001111", "1111000001111", "1111000001111" } },
        { 'D', new[] { "11111111100", "11111111110", "11111111111", "11110001111", "11110001111", "11110001111", "11110001111", "11110001111", "11110001111", "11110001111", "11111111111", "11111111110", "11111111100" } },
        { 'P', new[] { "11111111110", "11111111111", "11111111111", "11110001111", "11110001111", "11110001111", "11111111111", "11111111111", "11111111110", "11110000000", "11110000000", "11110000000", "11110000000" } },
        { 'U', new[] { "11110001111", "11110001111", "11110001111", "11110001111", "11110001111", "11110001111", "11110001111", "11110001111", "11110001111", "11110001111", "11111111111", "11111111111", "11111111111" } },
        { 'S', new[] { "11111111111", "11111111111", "11111111111", "11110000000", "11110000000", "11111111111", "11111111111", "11111111111", "00000001111", "00000001111", "11111111111", "11111111111", "11111111111" } },
        { 'E', new[] { "11111111111", "11111111111", "11111111111", "11110000000", "11110000000", "11111111000", "11111111000", "11111111000", "11110000000", "11110000000", "11111111111", "11111111111", "11111111111" } },
    };
}
