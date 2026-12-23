using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Kind = BlockArmadaAlertRules.Kind;

// Block Armada's alert banners in Classic. One at a time
// drops in from the top, holds about two seconds and leaves; while it is in, the sides of the
// screen glow in its colour. The plate, the round badge and its icon are drawn pixel by pixel as
// the HTML game draws them, in game pixels (the screen is 195 wide). Built by BlockArmadaHud.
//
// Raised here: CLOSING IN! when the clock drops into its last quarter, and CLOSE CALL! when lines
// clear with 6 s or less left (both need the timer switch). BlockArmadaOrca raises ORCA IS HERE!.
public class BlockArmadaAlerts : MonoBehaviour
{
    public static BlockArmadaAlerts Current { get; private set; }

    /// <summary>Asks for a banner; false if alert banners are off (the caller can fall back to its own).</summary>
    public static bool Raise(Kind kind)
    {
        if (Current == null) return false;
        Current.queue.Raise(kind);
        return true;
    }

    private const float ScreenW = 195f, ScreenH = 422f, PlateH = 26f;

    private readonly BlockArmadaAlertRules.Queue queue = new BlockArmadaAlertRules.Queue();
    private RectTransform root;
    private TMP_FontAsset font;
    private GridPlacer placer;
    private ReviveManager revive;
    private int zone;
    private float leftLastFrame = BlockArmadaClock.Total;

    // What is on screen for the banner showing now.
    private RectTransform banner, flash, shine;
    private Image glowL, glowR, glowT, glowB;
    private float plateW;
    private bool hot;
    private Color accent;

    private readonly List<Object> made = new List<Object>();

    public void Init(RectTransform canvasRoot, TMP_FontAsset font)
    {
        root = canvasRoot;
        this.font = font;
        BuildGlow();
    }

    private void Awake() => Current = this;

    private void Start()
    {
        placer = FindFirstObjectByType<GridPlacer>();
        revive = FindFirstObjectByType<ReviveManager>();
        if (placer != null) placer.OnLinesCleared += HandleLinesCleared;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent += HandleRestart;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (placer != null) placer.OnLinesCleared -= HandleLinesCleared;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent -= HandleRestart;
        DropBanner();
        foreach (Object o in made) if (o != null) Destroy(o);
        if (glowL != null) Destroy(glowL.transform.parent.gameObject);
    }

    private void HandleRestart(LevelData _)
    {
        queue.Clear();
        DropBanner();
        zone = 0;
        leftLastFrame = BlockArmadaClock.Total;
    }

    private void HandleLinesCleared(LineClearResult result)
    {
        if (BlockArmadaTimer.Current == null) return;
        if (BlockArmadaAlertRules.IsCloseCall(result.LinesCleared, leftLastFrame)) queue.Raise(Kind.Close);
    }

    private void Update()
    {
        BlockArmadaTimer timer = BlockArmadaTimer.Current;
        bool gameOver = (timer != null && timer.Clock.IsOut) || (revive != null && revive.IsPopupOpen);
        if (gameOver)
        {
            queue.Clear();
            DropBanner();
            return;
        }

        if (timer != null)
        {
            int z = BlockArmadaAlertRules.Zone(timer.Clock.Fraction);
            if (BlockArmadaAlertRules.EntersDanger(zone, z)) queue.Raise(Kind.Shark);
            zone = z;
        }

        float now = Time.unscaledTime;
        Kind? started = queue.Tick(now);
        if (!queue.Showing.HasValue) DropBanner();
        if (started.HasValue) Show(started.Value);

        // Out of sight while a popup, the pause screen or a tutorial card is up.
        bool covered = BlockArmadaFx.PopupShowing() || BlockArmadaEndScreen.Showing || BlockArmadaTutorial.Showing;
        if (banner != null) banner.gameObject.SetActive(!covered);
        Animate(covered ? -1f : (now - queue.ShownAt) * 1000f);
    }

    private void LateUpdate()
    {
        if (BlockArmadaTimer.Current != null) leftLastFrame = BlockArmadaTimer.Current.Clock.Left;
    }

    // ---- building one banner ----

    private void Show(Kind kind)
    {
        DropBanner();
        if (root == null) return;
        BlockArmadaAlertRules.Look look = BlockArmadaAlertRules.Looks[kind];
        Color l = Hex(look.Light), a = Hex(look.Accent), b = Hex(look.Base), sh = Hex(look.Shade), d = Hex(look.Dark);
        hot = BlockArmadaAlertRules.IsHot(kind);
        accent = a;
        float k = root.rect.width / ScreenW;

        var go = new GameObject("BA_Alert_" + kind, typeof(RectTransform));
        banner = (RectTransform)go.transform;
        banner.SetParent(root, false);
        banner.SetAsLastSibling();
        banner.anchorMin = banner.anchorMax = new Vector2(0f, 1f);
        banner.pivot = new Vector2(0f, 1f);

        // The words first, to know how wide the plate is: 30 px on the left for the badge, 10 on the right.
        var textGo = new GameObject("Text", typeof(RectTransform));
        var text = textGo.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.text = look.Text;
        text.color = Color.white;
        text.fontSize = 16f * k;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        text.outlineWidth = 0.22f;
        text.outlineColor = d;
        float tw = Mathf.Ceil(text.GetPreferredValues(look.Text).x / k);
        plateW = Mathf.Min(ScreenW - 8f, tw + 40f);
        if (tw + 40f > plateW) { text.enableAutoSizing = true; text.fontSizeMin = 4f; text.fontSizeMax = 16f * k; }

        int w = Mathf.RoundToInt(plateW), h = Mathf.RoundToInt(PlateH);
        banner.sizeDelta = new Vector2((w + 4) * k, (h + 6) * k);

        // The plate, its dark border and the badge, drawn as one picture; a white copy flashes on landing.
        var px = new Pixels(w + 4, h + 6);
        DrawPlate(px, 2, 2, w, h, kind, l, a, b, sh, d);
        Image plate = Child(banner, "Plate", px.ToSprite(made), 0f, 0f, w + 4, h + 6, k);
        plate.color = Color.white;
        flash = Child(banner, "Flash", px.Silhouette(made), 0f, 0f, w + 4, h + 6, k).rectTransform;
        flash.gameObject.SetActive(false);

        // Orca and shark icons are pictures from the art pack.
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        Sprite iconSprite = kind == Kind.Orca && decor != null ? decor.orcaButtonIcon
            : kind == Kind.Shark && decor != null && decor.specialShark != null && decor.specialShark.Length > 0 ? decor.specialShark[0] : null;
        if (iconSprite != null)
        {
            Image icon = Child(banner, "Icon", iconSprite, 2 + 13 - 7, 2 + 13 - 7, 14, 14, k);
            icon.preserveAspect = true;
        }

        // The words.
        var trt = (RectTransform)textGo.transform;
        trt.SetParent(banner, false);
        Place(trt, 2 + 30, 2 + 4, tw > w - 40 ? w - 40 : tw, 16, k);

        // One shine sweeps across, clipped to the plate.
        var clip = new GameObject("Shine", typeof(RectTransform), typeof(RectMask2D));
        var crt = (RectTransform)clip.transform;
        crt.SetParent(banner, false);
        Place(crt, 3, 3, w - 2, h - 2, k);
        shine = Child(crt, "Bar", ShineSprite(h, made), 0f, 0f, 11 + Mathf.CeilToInt(h * 0.6f), h, k).rectTransform;
        shine.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.5f);
        shine.gameObject.SetActive(false);

        foreach (Image g in new[] { glowL, glowR, glowT, glowB }) if (g != null) g.color = new Color(a.r, a.g, a.b, 0f);
        if (glowL != null) glowL.transform.parent.SetAsLastSibling();
        banner.SetAsLastSibling();

        if (!string.IsNullOrEmpty(look.Sound)) BlockArmadaSound.Play(look.Sound);
    }

    private void DropBanner()
    {
        if (banner != null) Destroy(banner.gameObject);
        banner = null;
        flash = shine = null;
        foreach (Object o in made) if (o != null) Destroy(o);
        made.Clear();
        foreach (Image g in new[] { glowL, glowR, glowT, glowB }) if (g != null) g.color = Color.clear;
    }

    // ---- the motion, as in the HTML game (age in ms; below 0 hides the glow) ----

    private const float BannerNeeds = 96f;                 // its lowest place, 66, and its height

    private void Animate(float age)
    {
        if (banner == null || root == null) return;
        float k = root.rect.width / ScreenW;

        // Where it rests: lower when the orca's plaque or her button is showing.
        BlockArmadaOrca orca = BlockArmadaOrca.Current;
        float rest = orca != null && orca.Ready && !BlockArmadaOrca.Busy ? 66f : orca != null && orca.PlaqueShowing ? 52f : 30f;
        // On a short screen there is no room for it over the ships: it comes over the board's top rows instead.
        if (BlockArmadaLayout.BarTop < BannerNeeds) rest = BlockArmadaLayout.BoardTop + 8f;
        float y = age < 320f ? -34f + (rest + 34f) * BackOut(age / 320f)
            : age > 1900f ? rest - 70f * Mathf.Pow((age - 1900f) / 200f, 2f)
            : rest + Mathf.FloorToInt(age / 420f) % 2;
        float x = Mathf.Round((ScreenW - plateW) / 2f);
        if (hot && age > 250f && age < 700f) x += Mathf.Round(Mathf.Sin(age / 22f) * 2f * (1f - (age - 250f) / 450f));   // danger lands with a shudder
        banner.anchoredPosition = new Vector2((x - 2f) * k, -(Mathf.Round(y) - 2f) * k);

        if (flash != null) flash.gameObject.SetActive(age > 260f && age < 420f && Mathf.FloorToInt(age / 55f) % 2 == 1);
        if (flash != null) flash.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.7f);
        if (shine != null)
        {
            bool on = age > 380f && age < 820f;
            shine.gameObject.SetActive(on);
            if (on) shine.anchoredPosition = new Vector2((-13f - PlateH * 0.6f + (age - 380f) / 440f * (plateW + 30f)) * k, 0f);
        }

        // The sides of the screen glow in the banner's colour, pulsing three times.
        float glow = age < 0f || age >= 1500f ? 0f
            : 0.55f * Mathf.Pow(Mathf.Abs(Mathf.Cos(age / 1500f * Mathf.PI * 3f)), 2f) * (1f - age / 1700f) + (age < 150f ? 0.3f : 0f);
        Color c = new Color(accent.r, accent.g, accent.b, Mathf.Clamp01(glow));
        if (glowL != null) glowL.color = glowR.color = c;
        if (glowT != null) glowT.color = glowB.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(glow * 0.5f));
    }

    private static float BackOut(float t)
    {
        const float s = 1.70158f;
        t -= 1f;
        return t * t * ((s + 1f) * t + s) + 1f;
    }

    // ---- the side glow: left and right edges fade in over 26 px, a 3 px line top and bottom ----

    private void BuildGlow()
    {
        if (root == null) return;
        var holder = new GameObject("BA_AlertGlow", typeof(RectTransform));
        var hrt = (RectTransform)holder.transform;
        hrt.SetParent(root, false);
        hrt.anchorMin = Vector2.zero;
        hrt.anchorMax = Vector2.one;
        hrt.offsetMin = hrt.offsetMax = Vector2.zero;

        // Stacked strips 3, 7, 12, 18 and 26 px wide at 1, .6, .38, .2 and .1 of the glow.
        var edge = new Pixels(26, 1);
        var edgeR = new Pixels(26, 1);
        int[] widths = { 3, 7, 12, 18, 26 };
        float[] amounts = { 1f, 0.6f, 0.38f, 0.2f, 0.1f };
        for (int x = 0; x < 26; x++)
        {
            float clear = 1f;
            for (int i = 0; i < widths.Length; i++) if (x < widths[i]) clear *= 1f - amounts[i];
            edge.Set(x, 0, new Color(1f, 1f, 1f, 1f - clear));
            edgeR.Set(25 - x, 0, new Color(1f, 1f, 1f, 1f - clear));
        }
        Sprite left = edge.ToSprite(null);
        glowL = Strip(hrt, "Left", left, new Vector2(0f, 0f), new Vector2(0f, 1f));
        glowR = Strip(hrt, "Right", edgeR.ToSprite(null), new Vector2(1f, 0f), new Vector2(1f, 1f));
        var line = new Pixels(1, 1);
        line.Set(0, 0, Color.white);
        Sprite dot = line.ToSprite(null);
        glowT = Strip(hrt, "Top", dot, new Vector2(0f, 1f), new Vector2(1f, 1f));
        glowB = Strip(hrt, "Bottom", dot, new Vector2(0f, 0f), new Vector2(1f, 0f));
    }

    private Image Strip(RectTransform parent, string name, Sprite sprite, Vector2 min, Vector2 max)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = min;
        rt.anchorMax = max;
        float k = root.rect.width / ScreenW;
        bool vertical = min.y != max.y;
        rt.pivot = new Vector2(min.x, min.y);
        rt.sizeDelta = vertical ? new Vector2(26f * k, 0f) : new Vector2(0f, 3f * k);
        rt.anchoredPosition = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        img.color = Color.clear;
        return img;
    }

    // ---- pixel drawing ----

    private static void DrawPlate(Pixels p, int x, int y, int w, int h, Kind kind, Color l, Color a, Color b, Color sh, Color d)
    {
        p.RoundRect(x - 2, y - 2, w + 4, h + 6, 9, Hex("#06142a"));     // the same thick dark border as every panel
        Color[] bands = { l, a, a, b, b, sh };
        for (int r = 0; r < h; r++)
        {
            Color c = bands[Mathf.Min(bands.Length - 1, r * bands.Length / h)];
            int inset = Pixels.Inset(7, r, h);
            p.Fill(x + inset, y + r, w - 2 * inset, 1, c);
        }
        p.Fill(x + 7, y + 1, w - 14, 1, l);
        p.Blend(x + 7, y + h - 2, w - 14, 1, d, 0.35f);
        if (BlockArmadaAlertRules.IsHot(kind))                                     // hazard stripes along the bottom edge
            for (int sx = x - 8; sx < x + w; sx += 8)
                for (int r = 0; r < 4; r++)
                {
                    int from = Mathf.Max(x + 2, sx + r), to = Mathf.Min(x + w - 2, sx + r + 4);
                    if (to > from) p.Fill(from, y + h - 6 + r, to - from, 1, d);
                }
        p.Fill(x + 30, y + 2, 8, 1, Color.white);
        p.Fill(x + 40, y + 2, 2, 1, Color.white);

        int cx = x + 13, cy = y + 13;                                               // the round badge over the left end
        p.Dot(cx, cy, 13, d);
        p.Dot(cx, cy, 12, Color.white);
        p.Dot(cx, cy, 10, sh);
        p.Dot(cx, cy, 9, b);
        p.Dot(cx, cy, 8, a, -8, -2);
        p.Fill(cx - 3, cy - 8, 4, 1, l);
        p.Fill(cx - 6, cy - 6, 1, 2, l);
        DrawIcon(p, kind, cx, cy, l, d);
    }

    private static void DrawIcon(Pixels p, Kind kind, int cx, int cy, Color l, Color d)
    {
        Color W = Color.white;
        switch (kind)
        {
            case Kind.Hurry:
                p.Dot(cx, cy, 6, W);
                p.Fill(cx, cy - 4, 2, 5, d);
                p.Fill(cx, cy, 4, 2, d);
                break;
            case Kind.Safe:
                p.Pattern(cx - 4, cy - 4, new[] { "........W", ".......WW", "......WWW", "W....WWW.", "WW..WWW..", "WWWWWW...", ".WWWW....", "..WW....." }, W, d);
                break;
            case Kind.Full:
                for (int i = 0; i < 2; i++)
                    for (int j = 0; j < 2; j++)
                    {
                        p.Fill(cx - 5 + i * 6, cy - 5 + j * 6, 5, 5, W);
                        p.Fill(cx - 5 + i * 6, cy - 1 + j * 6, 5, 1, l);
                    }
                break;
            case Kind.Close:
                p.Fill(cx - 4, cy - 3, 3, 2, W); p.Fill(cx + 1, cy - 3, 3, 2, W); p.Fill(cx - 5, cy - 1, 10, 1, W);
                p.Fill(cx - 3, cy + 1, 6, 1, W); p.Fill(cx - 1, cy + 2, 2, 2, W);
                break;
            case Kind.Wave:
                for (int i = -5; i <= 5; i++)
                {
                    int yy = Mathf.RoundToInt(Mathf.Sin(i / 2f) * 2f);
                    p.Fill(cx + i, cy - 1 + yy, 1, 2, W);
                    p.Fill(cx + i, cy + 3 + yy, 1, 1, W);
                }
                break;
            case Kind.Pirate:
                p.Pattern(cx - 4, cy - 4, new[] { ".WWWWWWW.", "WWWWWWWWW", "WKKWWWKKW", "WKKWWWKKW", "WWWWKWWWW", ".WWWWWWW.", "..WKWKW..", "..WWWWW.." }, W, d);
                break;
            // Orca and Shark: a picture from the art pack is laid over the badge.
        }
    }

    private static Sprite ShineSprite(int h, List<Object> owner)
    {
        int w = 11 + Mathf.CeilToInt(h * 0.6f);
        var p = new Pixels(w, h);
        for (int r = 0; r < h; r++)
        {
            int bx = Mathf.RoundToInt(h * 0.6f - r * 0.6f);
            p.Fill(bx, r, 6, 1, Color.white);
            p.Fill(bx + 9, r, 2, 1, Color.white);
        }
        return p.ToSprite(owner);
    }

    // A child image at a rect in game px from the parent's top left.
    private static Image Child(RectTransform parent, string name, Sprite sprite, float x, float y, float w, float h, float k)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        Place(rt, x, y, w, h, k);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        return img;
    }

    private static void Place(RectTransform rt, float x, float y, float w, float h, float k)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x * k, -y * k);
        rt.sizeDelta = new Vector2(w * k, h * k);
    }

    private static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;

    // A small picture drawn pixel by pixel, top row first, as the HTML game draws on its canvas.
    private class Pixels
    {
        private readonly int w, h;
        private readonly Color[] px;

        public Pixels(int w, int h)
        {
            this.w = w;
            this.h = h;
            px = new Color[w * h];
        }

        public void Set(int x, int y, Color c)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            px[(h - 1 - y) * w + x] = c;
        }

        public void Fill(int x, int y, int fw, int fh, Color c)
        {
            for (int j = 0; j < fh; j++)
                for (int i = 0; i < fw; i++) Set(x + i, y + j, c);
        }

        public void Blend(int x, int y, int fw, int fh, Color c, float alpha)
        {
            for (int j = 0; j < fh; j++)
                for (int i = 0; i < fw; i++)
                {
                    int X = x + i, Y = y + j;
                    if (X < 0 || Y < 0 || X >= w || Y >= h) continue;
                    int at = (h - 1 - Y) * w + X;
                    Color under = px[at];
                    px[at] = new Color(Mathf.Lerp(under.r, c.r, alpha), Mathf.Lerp(under.g, c.g, alpha), Mathf.Lerp(under.b, c.b, alpha), under.a);
                }
        }

        // Half-width of a clean pixel circle's row, as the HTML game's cw().
        public static int HalfWidth(int r, int y) =>
            Mathf.Max(0, Mathf.RoundToInt(Mathf.Sqrt((r + 0.5f) * (r + 0.5f) - y * y) - 0.5f));

        // How far a row of a rounded box is pulled in at its corners.
        public static int Inset(int radius, int row, int height)
        {
            int fromEdge = Mathf.Min(row, height - 1 - row);
            if (fromEdge >= radius) return 0;
            int dy = radius - fromEdge;
            return radius - HalfWidth(radius, dy);
        }

        public void RoundRect(int x, int y, int rw, int rh, int radius, Color c)
        {
            for (int r = 0; r < rh; r++)
            {
                int inset = Inset(radius, r, rh);
                Fill(x + inset, y + r, rw - 2 * inset, 1, c);
            }
        }

        public void Dot(int cx, int cy, int r, Color c, int y0 = int.MinValue, int y1 = int.MaxValue)
        {
            for (int y = Mathf.Max(-r, y0); y <= Mathf.Min(r, y1); y++)
            {
                int hw = HalfWidth(r, y);
                Fill(cx - hw, cy + y, 2 * hw + 1, 1, c);
            }
        }

        public void Pattern(int x, int y, string[] rows, Color white, Color dark)
        {
            for (int r = 0; r < rows.Length; r++)
                for (int c = 0; c < rows[r].Length; c++)
                {
                    char ch = rows[r][c];
                    if (ch == 'W') Set(x + c, y + r, white);
                    else if (ch == 'K') Set(x + c, y + r, dark);
                }
        }

        public Sprite ToSprite(List<Object> owner)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels(px);
            tex.Apply();
            Sprite s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            if (owner != null) { owner.Add(tex); owner.Add(s); }
            return s;
        }

        // The same shape, all white.
        public Sprite Silhouette(List<Object> owner)
        {
            var copy = new Pixels(w, h);
            for (int i = 0; i < px.Length; i++) copy.px[i] = px[i].a > 0f ? Color.white : Color.clear;
            return copy.ToSprite(owner);
        }
    }
}
