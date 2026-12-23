using System;
using UnityEngine;
using UnityEngine.UI;

// The orca's call in Pirate mode, over the whole screen, as in the HTML game: a red field slams in
// from both sides in stripes, she rises on a comic burst, ORCAAA! lands letter by letter, she winds
// up and shoots off, and the red tears away. Runs on unscaled time.
public class BlockArmadaOrcaScene : MonoBehaviour, IBlockArmadaCanvas
{
    private const float W = 195f, DesignH = 422f, Stripe = 16f, BarHeight = 46f;
    private const float Rises = 120f, WordAt = 430f, LetterStep = 78f, WindsUp = 1080f, Goes = 1300f, End = 1520f;
    private const string Call = "ORCAAA!";
    private const int SortingOrder = 1000;

    private static Texture2D field;

    private BlockArmadaPixelLayer lines, front;
    private RawImage[] stripes;
    private Image[] trail;
    private Image shadow, orca, flash;
    private Action done;
    private Canvas canvas;
    private GraphicRaycaster catcher;                    // takes the touches meant for what is under it
    private float played, height, slide;                 // played in ms
    private BlockArmadaPixelLayer paintOn;
    private Vector2 kick;

    /// <summary>Paints the red field ahead of time, so that the call does not stutter.</summary>
    public static void Prepare()
    {
        if (field == null) field = PaintField();
    }

    public static GameObject Play(RectTransform root, Sprite orcaFront, Action done)
    {
        Prepare();
        var go = new GameObject("BA_OrcaScene", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster), typeof(RectMask2D));
        var rt = (RectTransform)go.transform;
        rt.SetParent(root, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var scene = go.AddComponent<BlockArmadaOrcaScene>();
        scene.done = done;
        // Over everything, also what is on other canvases, such as the home button.
        scene.canvas = go.GetComponent<Canvas>();
        scene.catcher = go.GetComponent<GraphicRaycaster>();
        scene.canvas.overrideSorting = true;
        scene.canvas.sortingOrder = SortingOrder;
        scene.Build(root, orcaFront);
        scene.Update();
        BlockArmadaSound.Play("orcaCall");
        return go;
    }

    private void Build(RectTransform root, Sprite sprite)
    {
        height = W * root.rect.height / Mathf.Max(1f, root.rect.width);
        stripes = new RawImage[Mathf.CeilToInt(height / Stripe)];
        for (int i = 0; i < stripes.Length; i++)
        {
            stripes[i] = new GameObject("Red", typeof(RectTransform)).AddComponent<RawImage>();
            stripes[i].rectTransform.SetParent(transform, false);
            stripes[i].texture = field;
            stripes[i].raycastTarget = false;
        }
        lines = BlockArmadaPixelLayer.Create(transform, "Lines", new Vector2(W, height));
        trail = new[] { NewOrca(sprite, true), NewOrca(sprite, true) };
        shadow = NewOrca(sprite, true);
        orca = NewOrca(sprite, false);
        flash = NewOrca(sprite, true);
        front = BlockArmadaPixelLayer.Create(transform, "Letters", new Vector2(W, height));

        var shield = new GameObject("Shield", typeof(RectTransform)).AddComponent<Image>();
        shield.rectTransform.SetParent(transform, false);
        shield.color = Color.clear;
        SetRect(shield.rectTransform, 0f, 0f, W, height);
    }

    private Image NewOrca(Sprite sprite, bool silhouette)
    {
        var image = new GameObject("Orca", typeof(RectTransform)).AddComponent<Image>();
        image.rectTransform.SetParent(transform, false);
        image.sprite = silhouette ? BlockArmadaStage.Silhouette(sprite) : sprite;
        image.raycastTarget = false;
        image.enabled = false;
        return image;
    }

    private void Update()
    {
        // It waits, out of sight, while the pause screen or a popup is up.
        bool covered = BlockArmadaFx.PopupShowing() || BlockArmadaEndScreen.Showing || BlockArmadaTutorial.Showing;
        canvas.enabled = catcher.enabled = !covered;
        if (covered) return;
        played += Mathf.Min(Time.unscaledDeltaTime, .05f) * 1000f;
        float age = played;
        if (age >= End)
        {
            Action after = done;
            done = null;
            Destroy(gameObject);
            after?.Invoke();
            return;
        }

        // The red slams in, and tears away in stripes, every other one to the other side.
        float tear = age > Goes + 60f ? Mathf.Pow((age - Goes - 60f) / (End - Goes - 60f), 2f) : 0f;
        slide = Mathf.Max(1f - BlockArmadaPixelArt.EaseOut(age / 150f), tear);
        int hit = age >= WordAt ? Mathf.FloorToInt((age - WordAt) / LetterStep) : -1;       // each letter knocks the picture
        bool knocked = hit >= 0 && hit < Call.Length && age - WordAt - hit * LetterStep < 60f;
        kick = knocked ? new Vector2(hit % 2 != 0 ? 2f : -2f, 2f) : Vector2.zero;

        for (int i = 0; i < stripes.Length; i++) PlaceStripe(i);
        float middle = (height - DesignH) * .5f;             // the picture is made for a screen 422 px high
        float y = OrcaY(age) + middle;
        DrawLines(age, y);
        PlaceOrca(age, y);
        DrawFront(age, middle);
    }

    // ---- the parts ----

    private static float OrcaY(float age)
    {
        const float rest = 148f, below = 430f;
        float now = Time.unscaledTime * 1000f, y;
        if (age < Rises) y = below;
        else if (age < WindsUp) y = below + (rest - below) * BlockArmadaPixelArt.EaseBack((age - Rises) / 330f) + Mathf.Round(Mathf.Sin(now / 170f) * 2f);
        else if (age < Goes) y = rest + Mathf.Round(7f * BlockArmadaPixelArt.EaseOut((age - WindsUp) / (Goes - WindsUp)));
        else y = rest + 7f - Mathf.Pow((age - Goes) / 200f, 2f) * 520f;
        return Mathf.Round(y);
    }

    private void PlaceStripe(int i)
    {
        float dx = StripeShift(i), x0 = Mathf.Clamp(dx, 0f, W), x1 = Mathf.Clamp(dx + W, 0f, W), y0 = i * Stripe, y1 = Mathf.Min(height, y0 + Stripe);
        RawImage stripe = stripes[i];
        stripe.enabled = x1 > x0;
        if (!stripe.enabled) return;
        stripe.uvRect = Rect.MinMaxRect((x0 - kick.x) / W, 1f - (y1 - kick.y) / height, (x1 - kick.x) / W, 1f - (y0 - kick.y) / height);
        SetRect(stripe.rectTransform, x0, y0, x1 - x0, y1 - y0);
    }

    private float StripeShift(int i) => Mathf.Round((i % 2 != 0 ? 1f : -1f) * W * slide);

    private void SetRect(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(x / W, 1f - (y + h) / height);
        rt.anchorMax = new Vector2((x + w) / W, 1f - y / height);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private void DrawLines(float age, float orcaY)
    {
        float now = Time.unscaledTime * 1000f;
        paintOn = lines;
        lines.Begin();
        for (int i = 0; i < 30; i++)
        {
            float y = 50f + i * 53 % Mathf.Max(60, (int)height - 102), speed = .5f + i % 5 * .22f, length = 18f + i * 13 % 46;
            float x = W - (now * speed + i * 71f) % (W + length);
            Fill(BlockArmadaPixelArt.Round(x), y, length, i % 4 != 0 ? 1f : 2f, BlockArmadaPixelArt.Hex(i % 3 != 0 ? 0xff7a84 : 0xffffff));
        }
        if (age > Rises + 200f && age < Goes)
        {
            float r = 62f + Mathf.Round(Mathf.Sin(now / 90f) * 3f), turn = now / 2400f % (Mathf.PI * 2f);
            BlockArmadaPixelArt.Star(this, 98f, orcaY + 40f, r + 5f, 34f, 14, turn, BlockArmadaPixelArt.Hex(0x7a0c1e), 5);
            BlockArmadaPixelArt.Star(this, 98f, orcaY + 40f, r, 32f, 14, turn, BlockArmadaPixelArt.Hex(0xffd84a), 5);
            BlockArmadaPixelArt.Star(this, 98f, orcaY + 40f, r * .7f, 26f, 14, turn, BlockArmadaPixelArt.Hex(0xfff6c4), 5);
        }
        lines.End();
    }

    private void PlaceOrca(float age, float y)
    {
        const float x = 98f - 39f;
        bool gone = age >= Goes;
        PlaceImage(trail[0], x, y + 90f, new Color(1f, 1f, 1f, .3f), gone);
        PlaceImage(trail[1], x, y + 45f, new Color(1f, 1f, 1f, .55f), gone);
        PlaceImage(shadow, x + 4f, y + 4f, BlockArmadaPixelArt.Hex(0x3a0610), true);
        PlaceImage(orca, x, y, Color.white, true);
        PlaceImage(flash, x, y, Color.white, age >= Rises + 280f && age < Rises + 360f);     // she flashes as she lands
    }

    private void PlaceImage(Image image, float x, float y, Color color, bool show)
    {
        image.enabled = show && image.sprite != null;
        image.color = color;
        SetRect(image.rectTransform, x + kick.x, y + kick.y, 79f, 82f);
    }

    private void DrawFront(float age, float middle)
    {
        float now = Time.unscaledTime * 1000f;
        paintOn = front;
        front.Begin();
        float glint = age - Rises - 420f;
        if (glint >= 0f && glint < 320f)                     // a glint in her eye
        {
            float k = 1f - Mathf.Abs(glint / 320f * 2f - 1f), x = 98f - 39f + 21f, y = OrcaY(age) + middle + 35f, l = Mathf.Round(2f + 7f * k);
            Fill(x - l, y, 2f * l + 1f, 1f, BlockArmadaPixelArt.White);
            Fill(x, y - l, 1f, 2f * l + 1f, BlockArmadaPixelArt.White);
            Fill(x - 1f, y - 1f, 3f, 3f, BlockArmadaPixelArt.White);
        }

        // Dark bars with a gold edge; on a short screen they are thinner.
        float bar = Mathf.Max(8f, BarHeight + middle);
        Color32 dark = BlockArmadaPixelArt.Hex(0x12060a), gold = BlockArmadaPixelArt.Hex(0xffd84a);
        Fill(-4f, -4f, W + 8f, bar + 4f, dark);
        Fill(-4f, height - bar, W + 8f, bar + 4f, dark);
        Fill(-4f, bar, W + 8f, 2f, gold);
        Fill(-4f, height - bar - 2f, W + 8f, 2f, gold);

        // The word, centred: a letter lands large, then the whole word trembles.
        float at = Mathf.Round(98f - BlockArmadaPixelFont.Width(Call, 4) * .5f), top = 268f + middle;
        bool whole = age > WordAt + Call.Length * LetterStep;
        for (int i = 0; i < Call.Length; i++)
        {
            float landed = age - WordAt - i * LetterStep;
            if (landed < 0f) break;
            string letter = Call.Substring(i, 1);
            int k = landed < 60f ? 6 : 4;
            float wide = BlockArmadaPixelFont.Width(letter, 4);
            float x = Mathf.Round(at + (wide - BlockArmadaPixelFont.Width(letter, k)) * .5f);
            float y = Mathf.Round(top + 14f - 3.5f * k) + (whole && age < Goes ? Mathf.Round(Mathf.Sin(now / 40f + i)) : 0f);
            BlockArmadaPixelFont.Draw(this, letter, x + 3f, y + 4f, k, gold);
            for (int dx = -2; dx <= 2; dx += 2)
                for (int dy = -2; dy <= 2; dy += 2)
                    if (dx != 0 || dy != 0) BlockArmadaPixelFont.Draw(this, letter, x + dx, y + dy, k, dark);
            BlockArmadaPixelFont.Draw(this, letter, x, y, k,
                landed < 60f ? gold : whole && Mathf.FloorToInt(now / 70f) % 2 != 0 ? BlockArmadaPixelArt.Hex(0xfff6c4) : BlockArmadaPixelArt.White);
            at += wide;
        }
        front.End();
    }

    /// <summary>Paints on the layer being drawn, cut to the stripes as they stand now.</summary>
    public void Fill(float x, float y, float w, float h, Color32 color)
    {
        x += kick.x;
        y += kick.y;
        if (slide <= 0f)
        {
            paintOn.Fill(x, y, w, h, color);
            return;
        }
        for (int i = Mathf.Max(0, Mathf.FloorToInt(y / Stripe)); i * Stripe < y + h && i < stripes.Length; i++)
        {
            float dx = StripeShift(i), x0 = Mathf.Max(x, dx), x1 = Mathf.Min(x + w, dx + W);
            float y0 = Mathf.Max(y, i * Stripe), y1 = Mathf.Min(y + h, (i + 1) * Stripe);
            paintOn.Fill(x0, y0, x1 - x0, y1 - y0, color);
        }
    }

    // A red field with comic rays from its middle and dithered, darker ends.
    private static Texture2D PaintField()
    {
        const int w = 195, h = 422;
        int[] dither = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
        Color32 deep = BlockArmadaPixelArt.Hex(0xc41c34), light = BlockArmadaPixelArt.Hex(0xe0364a), dark = BlockArmadaPixelArt.Hex(0x7a0c1e);
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            float edge = Mathf.Max(0f, 1f - Mathf.Min(y - 30f, 392f - y) / 110f) * 17f;
            for (int x = 0; x < w; x++)
            {
                float dx = x - 98f, dy = y - 190f;
                bool ray = Mathf.FloorToInt((Mathf.Atan2(dy, dx) + Mathf.PI) / (2f * Mathf.PI) * 40f) % 2 != 0 && dx * dx + dy * dy > 34f * 34f;
                px[(h - 1 - y) * w + x] = edge > dither[(y & 3) * 4 + (x & 3)] + 1 ? dark : ray ? light : deep;
            }
        }
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "BA_OrcaField" };
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return tex;
    }
}
