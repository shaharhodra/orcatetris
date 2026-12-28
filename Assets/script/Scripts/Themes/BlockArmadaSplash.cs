using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The opening screen, as in the HTML game: an orca's fin swims across a dark sea, ORCAAA! comes out
// behind it and lands with a small punch, and it all fades over the home screen. A tap skips it.
// It starts in the loading scene and stays up while the home screen is loaded under it.
// Measured on a screen 390 wide with the water 440 down; times in seconds.
public class BlockArmadaSplash : MonoBehaviour
{
    private const float W = 390f, H = 844f, Water = 440f;
    private const float Lasts = 3.3f, SkipAfter = .4f, Fades = .42f, GiveUpAfter = 10f;
    private const float SwimsAt = .15f, SwimsFor = 2.1f, DivesAt = 2.05f, DivesFor = .32f, LandsAt = 2.15f;
    private const float LogoLeft = 31.2f, LogoWidth = 327.6f, LogoTop = -136.2f;           // the logo's place, from the water line
    private const int Drops = 9;

    private static BlockArmadaSplash current;

    private CanvasGroup group;
    private Canvas canvas;
    private Sheet sea, foam;
    private Image back, logo;
    private RectTransform fin;
    private float played, fadedFor;
    private bool over;
    private int homeScene = -1, framesHome;

    /// <summary>The opening is on the screen, also while it fades.</summary>
    public static bool Showing => current != null;

    /// <summary>It is time to load the home screen: the opening is over, or was skipped.</summary>
    public static bool WantsHome => current == null || current.over;

    public static void Play()
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        if (current != null || decor == null || decor.splashLogo == null) return;
        var go = new GameObject("BA_Splash", typeof(Canvas), typeof(GraphicRaycaster), typeof(CanvasGroup));
        DontDestroyOnLoad(go);
        current = go.AddComponent<BlockArmadaSplash>();
        current.Build(decor);
    }

    private void Build(BlockArmadaDecor decor)
    {
        homeScene = SceneManager.GetActiveScene().handle;
        canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue - 1;
        PhoneFrame.KeepWhole(canvas);              // the sea goes on over the sides
        group = GetComponent<CanvasGroup>();

        back = BlockArmadaLayout.MakeImage(transform, "Back", decor.splashBackground, raycast: true);
        foam = Sheet.Create(transform, "Foam");
        sea = Sheet.Create(transform, "Sea");
        fin = BlockArmadaLayout.MakeImage(transform, "Fin", decor.splashFin).rectTransform;
        logo = BlockArmadaLayout.MakeImage(transform, "Logo", decor.splashLogo);
        logo.type = Image.Type.Filled;
        logo.fillMethod = Image.FillMethod.Horizontal;
        logo.fillAmount = 0f;
        Show(0f);
    }

    private void OnDestroy()
    {
        if (current == this) current = null;
    }

    private void Update()
    {
        played += Mathf.Min(Time.unscaledDeltaTime, .05f);
        bool tapped = Input.GetMouseButtonDown(0) && played > SkipAfter;
        if (tapped || played > Lasts) over = true;
        Show(played);
        if (!over) return;

        // It fades once the home screen has come up under it.
        if (SceneManager.GetActiveScene().handle != homeScene) framesHome++;
        fadedFor += Mathf.Min(Time.unscaledDeltaTime, .05f);
        if (framesHome < 3 && fadedFor < GiveUpAfter) return;
        group.alpha -= Mathf.Min(Time.unscaledDeltaTime, .05f) / Fades;
        if (group.alpha <= 0f) Destroy(gameObject);
    }

    // ---- the picture at a moment ----

    private static float EaseOut(float t) => BlockArmadaPixelArt.EaseOut(t);

    private static float EaseInOut(float t)
    {
        t = Mathf.Clamp01(t);
        return t < .5f ? 4f * t * t * t : 1f - Mathf.Pow(2f - 2f * t, 3f) / 2f;
    }

    // The water at x, from the water line.
    private static float Wave(float x, float t) => Mathf.Sin(x / 38f + t * 3.2f) * 4f + Mathf.Sin(x / 17f - t * 2.1f) * 1.6f;

    private void Show(float t)
    {
        float unit = PhoneFrame.Area.width / W / Mathf.Max(.0001f, canvas.scaleFactor), high = Screen.height / Mathf.Max(.0001f, canvas.scaleFactor);
        float water = high * Water / H;                                    // from the top
        float side = PhoneFrame.Area.x / PhoneFrame.Area.width * W;        // left of the opening on a wide screen

        // The background covers the screen.
        float cover = Mathf.Max(unit * (W + 2f * side) / W, high / H);
        RectTransform b = back.rectTransform;
        b.anchorMin = b.anchorMax = new Vector2(.5f, .5f);
        b.sizeDelta = new Vector2(W, H) * cover;

        float swim = (t - SwimsAt) / SwimsFor, dive = Mathf.Clamp01((t - DivesAt) / DivesFor);
        float x = -70f + (W + 110f) * (.15f * EaseInOut(swim) + .85f * Mathf.Clamp01(swim));

        fin.gameObject.SetActive(dive < 1f);
        // The picture is 60 x 65 of its own units, drawn 1.5 times as large; the fin stands on (30, 62).
        fin.pivot = new Vector2(.5f, 3f / 65f);
        fin.sizeDelta = new Vector2(60f, 65f) * 1.5f * unit;
        Put(fin, x, Wave(x, t) + 2f + Mathf.Sin(t * 9f) * 2.2f + dive * 70f);
        fin.localRotation = Quaternion.Euler(0f, 0f, 4f - Mathf.Sin(t * 9f + 1f) * 3f - dive * 25f);

        // The logo comes out right behind the fin.
        float punch = t > LandsAt ? Mathf.Exp((LandsAt - t) * 7f) * Mathf.Sin((t - LandsAt) * 26f) * .05f : 0f;
        RectTransform l = logo.rectTransform;
        float logoHeight = LogoWidth * logo.sprite.rect.height / logo.sprite.rect.width;
        l.sizeDelta = new Vector2(LogoWidth, logoHeight) * unit;
        l.localScale = Vector3.one * (1f + punch);
        Put(l, LogoLeft + LogoWidth * .5f, LogoTop + logoHeight * .5f + (1f - EaseOut((t - .2f) / 1.2f)) * 10f);
        logo.fillAmount = Mathf.Clamp01((x - W * .08f) / (W * .84f));

        DrawFoam(t, x, unit, water, side);
        DrawSea(t, unit, water, high, side);

        void Put(RectTransform rt, float px, float py)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2((side + px) * unit, -water - py * unit);
        }
    }

    // The dashed wake behind the fin, and the spray as it dives.
    private void DrawFoam(float t, float finX, float unit, float water, float side)
    {
        foam.Begin(unit, water, side);
        float alpha = .9f * Mathf.Clamp01(t / .3f) * (1f - Mathf.Clamp01((t - 2.4f) / .5f));
        float length = 170f * Mathf.Clamp01(t / .5f) * (1f - Mathf.Clamp01((t - 2.25f) / .6f));
        const float step = 2f;
        if (alpha > 0f)
            for (float d = 0f; d < length; d += step)
                if (Mathf.Repeat(d - t * 60f, 16f) < 10f)
                    foam.Line(WakeAt(d), WakeAt(Mathf.Min(length, d + step)), 3f, new Color(1f, 1f, 1f, alpha));

        float since = t - DivesAt;
        if (since > 0f && since < .8f)
            for (int i = 0; i < Drops; i++)
            {
                float a = -Mathf.PI / 2f + (i - 4) * .28f, v = 70f + i % 4 * 25f;
                foam.Dot(new Vector2(W - 18f + Mathf.Cos(a) * v * since, -2f + Mathf.Sin(a) * v * since + 260f * since * since),
                    2f + i % 3, new Color(1f, 1f, 1f, 1f - since / .8f));
            }
        foam.End();

        Vector2 WakeAt(float d)
        {
            float i = length > 0f ? d / length * 20f : 0f, wx = finX - 34f - d;
            return new Vector2(wx, Wave(wx, t) + 1f + Mathf.Sin(i * 1.3f - t * 14f) * (1.5f + i * .12f));
        }
    }

    private void DrawSea(float t, float unit, float water, float high, float side)
    {
        const float step = 6f;
        Color deep = BlockArmadaPixelArt.Fade(BlockArmadaPixelArt.Hex(0x0b3557), .55f), line = BlockArmadaPixelArt.Fade(BlockArmadaPixelArt.Hex(0xbfe9ff), .7f);
        sea.Begin(unit, water, side);
        float bottom = (high - water) / unit;
        for (float x = -side; x < W + side; x += step)
        {
            Vector2 a = new Vector2(x, Wave(x, t)), b = new Vector2(x + step, Wave(x + step, t));
            sea.Quad(a, b, new Vector2(b.x, bottom), new Vector2(a.x, bottom), deep);
        }
        for (float x = -side; x < W + side; x += step) sea.Line(new Vector2(x, Wave(x, t)), new Vector2(x + step, Wave(x + step, t)), 2.5f, line);
        sea.End();
    }

    // Smooth shapes on one mesh, in the opening's own units from the left end of the water line, y down.
    // On a wide screen that end is not the screen's: the sea goes on past it, to negative x.
    private class Sheet : MaskableGraphic
    {
        private readonly List<Vector2> corners = new List<Vector2>();
        private readonly List<Color32> colors = new List<Color32>();         // one to a quad
        private float unit = 1f, water, side;

        public static Sheet Create(Transform parent, string name)
        {
            var sheet = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer)).AddComponent<Sheet>();
            sheet.raycastTarget = false;
            RectTransform rt = sheet.rectTransform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            return sheet;
        }

        public void Begin(float unitSize, float waterLine, float left)
        {
            unit = unitSize;
            water = waterLine;
            side = left;
            corners.Clear();
            colors.Clear();
        }

        public void End() => SetVerticesDirty();

        public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            corners.Add(a);
            corners.Add(b);
            corners.Add(c);
            corners.Add(d);
            colors.Add(color);
        }

        /// <summary>A nearly level piece of a line.</summary>
        public void Line(Vector2 a, Vector2 b, float thick, Color color)
        {
            var half = new Vector2(0f, thick * .5f);
            Quad(a - half, b - half, b + half, a + half, color);
        }

        public void Dot(Vector2 at, float r, Color color)
        {
            const int slices = 6;
            for (int i = 0; i < slices; i++)
            {
                float y0 = Mathf.Cos(Mathf.PI * i / slices) * r, y1 = Mathf.Cos(Mathf.PI * (i + 1) / slices) * r;
                float w0 = Mathf.Sin(Mathf.PI * i / slices) * r, w1 = Mathf.Sin(Mathf.PI * (i + 1) / slices) * r;
                Quad(at + new Vector2(-w0, y0), at + new Vector2(w0, y0), at + new Vector2(w1, y1), at + new Vector2(-w1, y1), color);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            for (int i = 0; i < corners.Count; i++)
                vh.AddVert(new Vector3(r.xMin + (side + corners[i].x) * unit, r.yMax - water - corners[i].y * unit), colors[i / 4], Vector4.zero);
            for (int v = 0; v < corners.Count; v += 4)
            {
                vh.AddTriangle(v, v + 1, v + 2);
                vh.AddTriangle(v + 2, v + 3, v);
            }
        }
    }
}
