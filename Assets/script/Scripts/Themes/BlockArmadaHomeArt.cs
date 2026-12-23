using UnityEngine;

// The home screen's code-drawn pictures, as the HTML game paints them: the gun fire between the two
// ships, the sparks of the title's letters, the play button and small tags. In game pixels, mostly
// on the half pixel grid; times are ages in ms or go from 0 to 1.
public static class BlockArmadaHomeArt
{
    private static readonly Color32 White = BlockArmadaPixelArt.White;
    private static Color32 Hex(int rgb) => BlockArmadaPixelArt.Hex(rgb);
    private static int Round(float v) => BlockArmadaPixelArt.Round(v);

    // ---- the battle, over and over ----

    /// <summary>One exchange of fire, in ms: the pirate shoots and falls short, then our broadside answers.</summary>
    public const float BattleLasts = 4200f;
    private const float PirateFires = 600f, ShotFlies = 640f, ShotLands = 1500f, WeFire = 2400f;

    /// <summary>Our ship kicks back as its guns go off.</summary>
    public static float Recoil(float battle) => battle > WeFire && battle < WeFire + 120f ? -2f : 0f;

    /// <summary>The pirate's shot; x, y is the ship's place on the screen.</summary>
    public static void PirateFire(IBlockArmadaCanvas g, float battle, float x, float y)
    {
        if (battle > PirateFires && battle < PirateFires + 400f)
        {
            float k = (battle - PirateFires) / 400f;
            Smoke(g, x - 3f, y + 60f, k, .7f);
            if (k < .12f) Flash(g, x - 3f, y + 60f, .55f);
        }
        if (battle > ShotFlies && battle < ShotLands)
        {
            float k = (battle - ShotFlies) / (ShotLands - ShotFlies);
            CannonBall(g, x - 4f - k * 70f, 196f - Mathf.Sin(k * Mathf.PI) * 40f + k * 26f);
        }
        if (battle > ShotLands && battle < ShotLands + 400f) Splash(g, x - 74f, 221f, (battle - ShotLands) / 400f);
    }

    /// <summary>Our broadside; x, y is our ship's place, its recoil in it.</summary>
    public static void Broadside(IBlockArmadaCanvas g, float battle, float x, float y)
    {
        if (battle <= WeFire || battle >= WeFire + 800f) return;
        float k = (battle - WeFire) / 800f;
        for (int port = 0; port <= 2; port += 2)
        {
            float mx = x + 45.5f + port * 30f, my = y + 146.5f;
            Smoke(g, mx + 2f, my - 1f, k, 1.25f);
            if (k < .1f) Flash(g, mx, my, 1f);
        }
    }

    // Each puff: where it bursts to, and its size.
    private static readonly Vector3[] puffs =
        { new Vector3(0f, 0f, 1f), new Vector3(-5f, -2f, .75f), new Vector3(4f, -3f, .7f), new Vector3(-2f, -7f, .65f), new Vector3(3f, -8f, .5f) };
    private static readonly Color32[] fresh = { White, Hex(0xe2e8f2), Hex(0xb4c0d2) }, old = { Hex(0xe2e8f2), Hex(0xc4cedc), Hex(0x97a3b8) };

    // Puffs burst out, rise and drift to the left, then shrink away.
    private static void Smoke(IBlockArmadaCanvas g, float cx, float cy, float k, float size)
    {
        for (int i = puffs.Length - 1; i >= 0; i--)
        {
            float late = i * .05f, t = Mathf.Clamp01((k - late) / (1f - late));
            if (t <= 0f) continue;
            float r = size * puffs[i].z * (2f + 4f * Mathf.Min(1f, t / .3f)) * (t > .5f ? 1f - (t - .5f) / .5f : 1f), spread = .4f + .9f * t;
            Puff(g, cx + (puffs[i].x * spread - t * 12f) * size, cy + (puffs[i].y * spread - t * 14f) * size, r, t > .6f ? old : fresh);
        }
    }

    // A round puff lit from the top left, in three flat colours.
    private static void Puff(IBlockArmadaCanvas g, float cx, float cy, float r, Color32[] colors)
    {
        int x0 = Round(cx * 2f), y0 = Round(cy * 2f), R = Round(r * 2f);
        if (R < 1) return;
        for (int dy = -R; dy <= R; dy++)
        {
            int half = Mathf.FloorToInt(Mathf.Sqrt(R * R - dy * dy) + .3f), run = -1, from = 0;
            for (int dx = -half; dx <= half + 1; dx++)
            {
                float t = (dx + dy * 1.2f) / R;
                int color = dx > half ? -1 : t < -.5f ? 0 : t > .4f ? 2 : 1;
                if (color == run) continue;
                if (run >= 0) g.Fill((x0 + from) * .5f, (y0 + dy) * .5f, (dx - from) * .5f, .5f, colors[run]);
                run = color;
                from = dx;
            }
        }
    }

    private static void Flash(IBlockArmadaCanvas g, float cx, float cy, float size)
    {
        int x = Round(cx * 2f), y = Round(cy * 2f), l = Mathf.Max(2, Round(5f * size));
        Color32 gold = Hex(0xffd84a), tip = Hex(0xf5a90c);
        Half(x - l, y, 2 * l + 2, 2, gold);
        Half(x, y - l, 2, 2 * l + 2, gold);
        Half(x - l, y, 1, 2, tip);
        Half(x + l + 1, y, 1, 2, tip);
        Half(x, y - l, 2, 1, tip);
        Half(x, y + l + 1, 2, 1, tip);
        Half(x - 1, y - 1, 4, 4, gold);
        Half(x, y, 2, 2, White);

        void Half(int hx, int hy, int w, int h, Color32 c) => g.Fill(hx * .5f, hy * .5f, w * .5f, h * .5f, c);
    }

    private static void CannonBall(IBlockArmadaCanvas g, float cx, float cy)
    {
        float x = Round(cx * 2f) * .5f, y = Round(cy * 2f) * .5f;
        Color32 iron = Hex(0x141a2a);
        g.Fill(x + .5f, y, 1f, .5f, iron);
        g.Fill(x, y + .5f, 2f, 1f, iron);
        g.Fill(x + .5f, y + 1.5f, 1f, .5f, iron);
        g.Fill(x + .5f, y + .5f, .5f, .5f, Hex(0x5a6478));
    }

    // Drops thrown up in arcs, and a ring of foam that breaks up.
    private static void Splash(IBlockArmadaCanvas g, float cx, float cy, float k)
    {
        float x = cx * 2f, y = cy * 2f;
        for (int i = 0; i < 12; i++)
        {
            if (k > .85f && i % 2 != 0) continue;
            float a = (i / 11f - .5f) * 2f, high = Mathf.Sin(k * Mathf.PI) * (12f + i % 4 * 6f) * (1f - Mathf.Abs(a) * .5f);
            g.Fill(Round(x + a * (4f + k * 14f)) * .5f, Round(y - high) * .5f, .5f, i % 4 == 0 && k < .5f ? 1f : .5f,
                i % 3 != 0 ? White : BlockArmadaPixelArt.FoamLight);
        }
        float rx = 4f + k * 16f, ry = rx * .28f;
        for (int j = 0; j < 28; j++)
        {
            if (k > .5f && j * 7 % 10 / 10f < (k - .5f) * 2f) continue;
            float a = j / 28f * 2f * Mathf.PI;
            g.Fill(Round(x + Mathf.Cos(a) * rx) * .5f, Round(y + Mathf.Sin(a) * ry) * .5f, .5f, .5f, Mathf.Sin(a) > 0f ? White : BlockArmadaPixelArt.FoamLight);
        }
    }

    // ---- the title ----

    /// <summary>Two sparks fly off from the sides of a letter as it lands (140 ms).</summary>
    public static void LetterSparks(IBlockArmadaCanvas g, float left, float right, float y, float age, Color32 light)
    {
        float q = age / 140f, away = Round(q * 12f) * .5f;
        if (q < 0f || q >= .8f) return;
        for (int side = 0; side < 2; side++)
        {
            float x = side == 0 ? left - away : right + away;
            g.Fill(x, y, .5f, .5f, White);
            if (q >= .45f) continue;
            g.Fill(x - .5f, y, .5f, .5f, light);
            g.Fill(x + .5f, y, .5f, .5f, light);
            g.Fill(x, y - .5f, .5f, .5f, light);
            g.Fill(x, y + .5f, .5f, .5f, light);
        }
    }

    // ---- the buttons ----

    /// <summary>How far the play arrow is nudged, 0 to 2 px, every now and then.</summary>
    public static int Nudge(float now)
    {
        float k = now % 1800f;
        return k < 140f ? Round(BlockArmadaPixelArt.EaseOut(k / 140f) * 2f)
            : k < 520f ? Round((1f - BlockArmadaPixelArt.EaseOut((k - 140f) / 380f)) * 2f) : 0;
    }

    /// <summary>The green button's play arrow in its round socket, centred on a point.</summary>
    public static void PlaySocket(IBlockArmadaCanvas g, float cx, float cy, int nudge)
    {
        BlockArmadaPixelArt.Disc(g, cx + .5f, cy + .5f, 9.5f, Hex(0x18724b));
        BlockArmadaPixelArt.Disc(g, cx + .5f, cy + 1.5f, 8.5f, Hex(0x1baf4f));
        float x = cx - 4f + nudge, y = cy - 5f;
        if (nudge > 0) Arrow(x - 3f, y, Hex(0x99e895));
        Arrow(x + 1f, y + 1f, Hex(0x0b4a2c));
        Arrow(x, y, White);

        void Arrow(float ax, float ay, Color32 color)
        {
            const int w = 18, h = 20;
            for (int j = 0; j < h; j++)
            {
                int run = Round((w - 1) * (1f - Mathf.Abs(j + .5f - h * .5f) / (h * .5f)));
                g.Fill(ax + .5f, ay + j * .5f, run * .5f, .5f, color);
            }
        }
    }

    /// <summary>A glint that comes every 2.6 seconds.</summary>
    public static void Glint(IBlockArmadaCanvas g, float x, float y, float now)
    {
        float k = now % 2600f;
        if (k > 320f) return;
        Cross(g, x, y, Round(Mathf.Sin(k / 320f * Mathf.PI) * 3f), White);
    }

    /// <summary>A thin cross of light with arms this long.</summary>
    public static void Cross(IBlockArmadaCanvas g, float x, float y, int arm, Color32 color)
    {
        if (arm < 1) return;
        g.Fill(x - arm, y, 2f * arm + 1f, 1f, color);
        g.Fill(x, y - arm, 1f, 2f * arm + 1f, color);
    }

    // ---- tags ----

    /// <summary>How wide a tag is, its rims not counted; icon is the width kept for a picture before the words.</summary>
    public static float TagWidth(string text, float icon = 0f) => BlockArmadaPixelFont.Width(text, 1) + 14f + (icon > 0f ? icon + 4f : 0f);

    /// <summary>A small rounded tag with words in it, centred on cx; returns the left of what is in it.</summary>
    public static float Tag(IBlockArmadaCanvas g, string text, float cx, float y, Color32 back, Color32 color, float icon = 0f)
    {
        float w = TagWidth(text, icon), x = Round(cx - w * .5f);
        Color32 edge = Hex(0x06142a);
        BlockArmadaPixelArt.RoundRect(g, x - 2f, y - 2f, w + 4f, 17f, 8f, edge);
        BlockArmadaPixelArt.RoundRect(g, x - 1f, y - 1f, w + 2f, 15f, 7f, Hex(0x7fd8f5));
        BlockArmadaPixelArt.RoundRect(g, x - .5f, y - .5f, w + 1f, 14f, 6.5f, edge);
        BlockArmadaPixelArt.RoundRect(g, x, y, w, 13f, 6f, back);
        BlockArmadaPixelFont.Draw(g, text, x + 7f + (icon > 0f ? icon + 4f : 0f), y + 3f, 1, color);
        return x + 7f;
    }
}
