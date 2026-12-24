using System.Collections.Generic;
using UnityEngine;

// What the HTML game draws by code on its end screen: the tag with the reason, the four rows of
// numbers, the gold score plate, the coins, NEW BEST! and the confetti. In game pixels from the top
// left of the panel's body, which is 167 x 222; ages in ms from when the panel comes.
public static class BlockArmadaEndArt
{
    /// <summary>When each part comes and how long its count takes, in ms.</summary>
    public static readonly float[] RowAt = { 550f, 800f, 1050f, 1300f };
    public const float RowCounts = 250f, ScoreAt = 1650f, ScoreCounts = 900f, CoinsAt = 2650f, CoinsCount = 500f, BestAt = 3150f, ButtonsAt = 3500f;

    public const float Width = 167f, Height = 222f;
    private const float Middle = 84f, CardTop = 37f, RowHeight = 13f;
    private static readonly string[] labels = { "LINES", "BEST COMBO", "POWERS USED", "SHOTS BLOCKED" };

    private static Color32 Hex(int rgb) => BlockArmadaPixelArt.Hex(rgb);
    private static int Round(float v) => BlockArmadaPixelArt.Round(v);

    /// <summary>A number on its way up from 0.</summary>
    public static int Count(int value, float age, float from, float lasts) => Round(value * BlockArmadaPixelArt.EaseOut((age - from) / lasts));

    /// <summary>A number with commas, whatever the phone's language.</summary>
    public static string Number(int value) => value.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>Where the picture before a row's words goes: 7 x 7.</summary>
    public static Rect RowIcon(int row, float age) => new Rect(14f - Slide(row, age), CardTop + 5f + row * RowHeight, 7f, 7f);

    private static float Slide(int row, float age) => Round(8f * (1f - BlockArmadaPixelArt.EaseOut((age - RowAt[row]) / 200f)));

    /// <summary>The reason's tag; returns the left of its 7 px wide icon, which for a full board is drawn here.</summary>
    public static float Reason(IBlockArmadaCanvas g, string why, bool boardFull)
    {
        const float y = 18f;
        float x = BlockArmadaHomeArt.Tag(g, why, Middle, y, Hex(0x06142a), Hex(0xffd0cb), 7f);
        if (boardFull)
            for (int i = 0; i < 9; i++)                                     // a small board
                g.Fill(x + i % 3 * 2.5f, y + 3f + i / 3 * 2.5f, 2f, 2f, Hex(0xff8a8a));
        return x;
    }

    /// <summary>One of the four rows: its words, its number and the dots over it. LINES has its icon drawn here.</summary>
    public static void Row(IBlockArmadaCanvas g, int row, int value, float age)
    {
        if (age < RowAt[row]) return;
        float y = CardTop + 5f + row * RowHeight, slide = Slide(row, age);
        if (row > 0)
            for (float x = 14f; x < Width - 14f; x += 3f) g.Fill(x, y - 3f, 1f, 1f, Hex(0x14467c));
        if (row == 0)
            for (int i = 0; i < 3; i++) g.Fill(14f - slide, y + 1f + i * 2f, 7f, 1f, Hex(0x8fd0ff));
        BlockArmadaPixelFont.Draw(g, labels[row], 26f - slide, y, 1, Hex(0xbfe9ff));
        string number = Number(Count(value, age, RowAt[row], RowCounts));
        float left = Width - 16f - BlockArmadaPixelFont.Width(number, 1) + slide;
        BlockArmadaPixelFont.Draw(g, number, left + 1f, y + 1f, 1, Hex(0x06142a));
        BlockArmadaPixelFont.Draw(g, number, left, y, 1, BlockArmadaPixelArt.White);
    }

    private static readonly Color32[] engraved = { Hex(0x7a4a00), Hex(0x5a3400), Hex(0x5a3400), Hex(0x3a2400) }, lit = { BlockArmadaPixelArt.White };

    /// <summary>The gold plate with the score engraved in it.</summary>
    public static void Score(IBlockArmadaCanvas g, int score, float age, float now)
    {
        if (age < ScoreAt - 150f) return;
        string number = Number(Count(score, age, ScoreAt, ScoreCounts));
        float since = age - ScoreAt - ScoreCounts;                          // since the count ended
        bool flash = since > 0f && since < 100f;
        float bump = since > 0f && since < 180f ? -Round(Mathf.Sin(since / 180f * Mathf.PI) * 2f) : 0f;

        float w = Mathf.Max(96f, BigWidth(number) + 30f), x = Round(Middle - w * .5f);
        const float y = 100f;
        BlockArmadaPixelArt.RoundRect(g, x - 1f, y - 1f, w + 2f, 40f, 9f, Hex(0x5a3400));
        BlockArmadaPixelArt.RoundRect(g, x, y, w, 37f, 8f, Hex(0xe07800));
        BlockArmadaPixelArt.RoundRect(g, x, y, w, 34f, 8f, Hex(0xffd84a));
        BlockArmadaPixelArt.RoundRect(g, x + 2f, y + 2f, w - 4f, 14f, 7f, Hex(0xffe98f));
        g.Fill(x + 8f, y + 1f, w - 16f, 1f, Hex(0xfff6c4));
        BlockArmadaPixelFont.Draw(g, "SCORE", Middle - Round(BlockArmadaPixelFont.Width("SCORE", 1) * .5f), y + 4f, 1, Hex(0xb97800));
        BigNumber(g, number, Middle, y + 13f + bump, flash ? lit : engraved, Hex(0xfff6c4));

        float shine = now % 2800f / 2800f * (w + 60f) - 30f;                // a light running over the plate
        if (since > 0f && shine > 0f && shine < w)
            for (int r = 0; r < 34; r++)
            {
                float from = Mathf.Max(x, Round(x + shine - r * .5f)), to = Mathf.Min(x + w, Round(x + shine - r * .5f) + 2f);
                g.Fill(from, y + r, to - from, 1f, BlockArmadaPixelArt.Fade(BlockArmadaPixelArt.White, .5f));
            }
        if (!flash) return;
        BlockArmadaHomeArt.Cross(g, 20f, 112f, 3, BlockArmadaPixelArt.White);
        BlockArmadaHomeArt.Cross(g, Width - 20f, 132f, 3, BlockArmadaPixelArt.White);
    }

    /// <summary>The coins the run brought.</summary>
    public static void Coins(IBlockArmadaCanvas g, int coins, float age)
    {
        if (age < CoinsAt) return;
        const float y = 145f;
        float x = BlockArmadaHomeArt.Tag(g, "+" + Number(Count(coins, age, CoinsAt, CoinsCount)), Middle, y, Hex(0x3a2400), Hex(0xffd84a), 6f) - 1f;
        BlockArmadaPixelArt.Disc(g, x + 3.5f, y + 6.5f, 3.5f, Hex(0xb97800));
        BlockArmadaPixelArt.Disc(g, x + 3.5f, y + 6.5f, 2.5f, Hex(0xffd84a));
        g.Fill(x + 2f, y + 4.5f, 2f, 1f, Hex(0xfff6c4));
        g.Fill(x + 3f, y + 5.5f, 1f, 2.5f, Hex(0xb97800));
    }

    /// <summary>NEW BEST! on green with sparks at its sides, or the best so far.</summary>
    public static void Best(IBlockArmadaCanvas g, bool isNew, int best, float age, float now)
    {
        float since = age - BestAt;
        if (since < 0f) return;
        if (!isNew)
        {
            string text = "BEST " + Number(best);
            BlockArmadaPixelFont.Draw(g, text, Middle - Round(BlockArmadaPixelFont.Width(text, 1) * .5f), 167f, 1, Hex(0x8fd0ff));
            return;
        }
        float pop = since < 120f ? 1f + .4f * Mathf.Sin(since / 120f * Mathf.PI) : 1f;
        float w = Round(96f * pop), h = Round(17f * pop), x = Round(Middle - w * .5f), y = 162f - Round((h - 17f) * .5f);
        BlockArmadaPixelArt.RoundRect(g, x - 2f, y - 2f, w + 4f, h + 4f, 9f, Hex(0x06142a));
        BlockArmadaPixelArt.RoundRect(g, x, y, w, h, 7f, Hex(0x3fd277));
        g.Fill(x + 6f, y + 1f, w - 12f, 2f, Hex(0x8dffb0));
        float left = Round(Middle - BlockArmadaPixelFont.Width("NEW BEST!", 1) * .5f), top = y + Round(h * .5f) - 4f;
        BlockArmadaPixelFont.Draw(g, "NEW BEST!", left, top + 1f, 1, Hex(0x0b4a2c));
        BlockArmadaPixelFont.Draw(g, "NEW BEST!", left, top, 1, BlockArmadaPixelArt.White);
        Spark(x - 6f, y + 3f, 0f);
        Spark(x + w + 5f, y + 12f, 1.7f);

        void Spark(float sx, float sy, float phase) =>
            BlockArmadaHomeArt.Cross(g, sx, sy, Round(1f + 1.5f * (Mathf.Sin(now / 160f + phase) + 1f)), BlockArmadaPixelArt.White);
    }

    // ---- confetti ----

    public struct Paper { public Vector2 p, v; public Color32 color; public float phase, life; }
    private static readonly Color32[] papers = { Hex(0xffd84a), Hex(0xff6a6a), Hex(0x3fe0f5), Hex(0x7cf0a2), Hex(0xb25bff), BlockArmadaPixelArt.White };

    /// <summary>A handful of confetti thrown up from a place.</summary>
    public static void Throw(List<Paper> into, Vector2 from, int count)
    {
        for (int i = 0; i < count; i++)
            into.Add(new Paper
            {
                p = from + new Vector2((Random.value - .5f) * 40f, 0f),
                v = new Vector2((Random.value - .5f) * .28f, -.1f - Random.value * .22f),
                color = papers[i % papers.Length], phase = Random.value * 6f, life = 1800f + Random.value * 900f
            });
    }

    /// <summary>Moves the confetti on by dt ms and paints it.</summary>
    public static void Confetti(IBlockArmadaCanvas g, List<Paper> all, float now, float dt)
    {
        float drag = Mathf.Pow(.99f, dt / 16.7f);
        for (int i = all.Count - 1; i >= 0; i--)
        {
            Paper c = all[i];
            c.life -= dt;
            if (c.life <= 0f)
            {
                all.RemoveAt(i);
                continue;
            }
            c.p += new Vector2(c.v.x + Mathf.Sin(now / 200f + c.phase) * .02f, c.v.y) * dt;
            c.v = new Vector2(c.v.x * drag, Mathf.Min(.05f, c.v.y + .0004f * dt));
            all[i] = c;
            if (c.life < 300f && Mathf.FloorToInt(c.life / 60f) % 2 != 0) continue;
            bool flat = Mathf.Sin(now / 90f + c.phase) > 0f;
            g.Fill(Round(c.p.x), Round(c.p.y), flat ? 2f : 1f, flat ? 1f : 2f, c.color);
        }
    }

    // ---- the big digits, each square 2 px ----

    private const float Square = 2f;

    private static float BigWidth(string number)
    {
        float w = -Square;
        foreach (char c in number) if (digits.TryGetValue(c, out string[] d)) w += (d[0].Length + 1) * Square;
        return w;
    }

    private static void BigNumber(IBlockArmadaCanvas g, string number, float cx, float y, Color32[] bands, Color32 shadow)
    {
        for (int pass = 0; pass < 2; pass++)
        {
            float x = Round(cx - BigWidth(number) * .5f);
            foreach (char c in number)
            {
                if (!digits.TryGetValue(c, out string[] d)) continue;
                for (int r = 0; r < d.Length; r++)
                    for (int i = 0; i < d[r].Length; i++)
                        if (d[r][i] == '1')
                            g.Fill(x + i * Square, y + r * Square + (pass == 0 ? Square : 0f), Square, Square,
                                pass == 0 ? shadow : bands[Mathf.Min(bands.Length - 1, r * bands.Length / d.Length)]);
                x += (d[0].Length + 1) * Square;
            }
        }
    }

    private static readonly Dictionary<char, string[]> digits = new Dictionary<char, string[]>
    {
        { '0', new[] { "011110", "110011", "110011", "110011", "110011", "110011", "110011", "110011", "011110" } },
        { '1', new[] { "001100", "011100", "111100", "001100", "001100", "001100", "001100", "001100", "111111" } },
        { '2', new[] { "011110", "110011", "000011", "000110", "001100", "011000", "110000", "110000", "111111" } },
        { '3', new[] { "011110", "110011", "000011", "000011", "001110", "000011", "000011", "110011", "011110" } },
        { '4', new[] { "000110", "001110", "011110", "110110", "110110", "111111", "000110", "000110", "000110" } },
        { '5', new[] { "111111", "110000", "110000", "111110", "000011", "000011", "000011", "110011", "011110" } },
        { '6', new[] { "011110", "110000", "110000", "111110", "110011", "110011", "110011", "110011", "011110" } },
        { '7', new[] { "111111", "000011", "000011", "000110", "000110", "001100", "001100", "001100", "001100" } },
        { '8', new[] { "011110", "110011", "110011", "110011", "011110", "110011", "110011", "110011", "011110" } },
        { '9', new[] { "011110", "110011", "110011", "110011", "011111", "000011", "000011", "000011", "011110" } },
        { ',', new[] { "00", "00", "00", "00", "00", "00", "00", "11", "11", "10" } },
    };
}
