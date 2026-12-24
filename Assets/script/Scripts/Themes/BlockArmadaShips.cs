using UnityEngine;
using UnityEngine.UI;

// Draws the two Block Armada ships over the top of the game background:
// ours on the left, the pirate on the right, both riding a gentle swell.
// Everything is placed in the background's own pixel grid (195x422 game
// pixels). The board in this game sits higher than in Block Armada, so the
// background is raised until its waterline meets the top of the board, and the
// ships shrink if needed to stay clear of the HUD.
// The sea around them is alive too: foam on the waves and along the hulls, glints and bubbles.
// In Pirate mode the pirates close in on us as the time runs out, as in the HTML game, and our
// guns flash when a line is cleared.
// ThemeManager adds this only while the Block Armada themes are on.
public class BlockArmadaShips : MonoBehaviour
{
    private const float BgW = 195f, BgH = 422f;
    private const float WaterLine = 117f;          // the ships are clipped here, as in Block Armada
    // Game px kept free at the top of the screen for the HUD (Pirate mode has no coins row under it).
    private static float HudBottom => BlockArmadaFeatures.Timer ? 30f : 38f;
    private const float BoardFrameWorld = 0.12f;   // the board frame reaches this far above the top cells

    private static readonly Rect HeroRect = new Rect(7f, 32f, 78f, 87f);
    private static readonly Rect PirateRect = new Rect(137f, 42f, 76f, 77f);

    private BlockArmadaDecor decor;
    private RectTransform background;
    private GridBoard board;
    private Image hero, pirate;
    private RectTransform heroRt, pirateRt;
    private float shipScale = 1f;
    private Vector2Int laidOutFor;
    private float laidOutBoardTop = float.NaN;
    private float bgRaise;                         // how far the background's top is above the screen, in screen heights

    public static BlockArmadaShips Current { get; private set; }

    // Pirate mode: where the pirates are with all the time left, and the gap left when it is out.
    private const float PirateFarX = 167f, PirateGap = 4f, DangerFraction = 0.25f;
    private const float SeaRedrawTime = 0.05f, BubbleTick = 0.09f;

    private struct Bubble { public float x, y, v; public int size; }
    private struct Gun { public float at; public int port; }

    private readonly Bubble[] bubbles = new Bubble[12];
    private readonly System.Collections.Generic.List<Gun> guns = new System.Collections.Generic.List<Gun>();
    private BlockArmadaPixelLayer sea, front;      // behind and in front of the ships
    private float timeShown = 1f;                  // the time left, sliding rather than jumping
    private float outFor;                          // seconds since the time ran out
    private float seaDrawnAt = -1f;

    // ---- the orca in the sea by our ship (Pirate mode) ----

    private const float OrcaX = 4f, OrcaW = 38f, OrcaH = 41f, WinkMs = 1150f, LeapMs = 700f;
    private Image orca, winking;
    private RectTransform orcaRt, winkingRt;
    private bool orcaHere;
    private float orcaCameAt, winkAt = float.NegativeInfinity;      // unscaled seconds
    private Vector2 gun = new Vector2(171f, 91f);

    /// <summary>The pirates' gun on the screen, in its pixels.</summary>
    public Vector2 PirateGun => OnScreen(gun);
    /// <summary>Where the orca leaps out of the sea and dives back in, on the screen, in its pixels.</summary>
    public Vector2 OrcaPlace => OnScreen(new Vector2(OrcaX + OrcaW * .5f * shipScale, WaterLine - 17f * shipScale));

    /// <summary>She leaps out of the water and stays by our ship.</summary>
    public void OrcaComes()
    {
        orcaHere = true;
        orcaCameAt = Time.unscaledTime;
    }

    public void OrcaGoes() => orcaHere = false;

    /// <summary>She is back in the sea: she surfaces, winks, and is gone.</summary>
    public void OrcaWinks() => winkAt = Time.unscaledTime;

    /// <summary>A new run: no orca.</summary>
    public void OrcaReset()
    {
        orcaHere = false;
        winkAt = float.NegativeInfinity;
    }

    // ---- the end of a run ----

    private const float SinkPxPerSecond = 1000f / 22f, SunkAt = 70f;
    private float sinksSince = -1f;                // unscaled seconds; under 0: afloat

    /// <summary>Our ship goes down, or is afloat again.</summary>
    public void Sink(bool sinks) => sinksSince = sinks ? Time.unscaledTime : -1f;

    // How far down our ship is, in game px.
    private float Sunk => sinksSince < 0f ? 0f : Mathf.Min(SunkAt, Mathf.Round((Time.unscaledTime - sinksSince) * SinkPxPerSecond));

    // A place on the background, in its pixels, as a place on the screen.
    private Vector2 OnScreen(Vector2 at)
    {
        Rect r = background.rect;
        Vector3 world = background.TransformPoint(new Vector3(r.xMin + at.x / BgW * r.width, r.yMax - at.y / BgH * r.height, 0f));
        Canvas canvas = background.GetComponentInParent<Canvas>();
        Canvas on = canvas != null ? canvas.rootCanvas : null;
        return RectTransformUtility.WorldToScreenPoint(on == null || on.renderMode == RenderMode.ScreenSpaceOverlay ? null : on.worldCamera, world);
    }

    private void MoveOrca(float swell)
    {
        float t = Time.unscaledTime * 1000f, here = t - orcaCameAt * 1000f, wink = t - winkAt * 1000f;
        orca.enabled = orcaHere && orca.sprite != null;
        winking.enabled = !orcaHere && wink < WinkMs && winking.sprite != null;
        if (orca.enabled)
        {
            // Out of the water in one great leap, then small ones while she waits to be called.
            float y = 74f + swell + Mathf.Round(Mathf.Sin(t / 420f) * 1.5f);
            if (here < LeapMs)
            {
                float k = here / LeapMs;
                y = 104f - Mathf.Round(70f * Mathf.Sin(k * Mathf.PI)) + Mathf.Round(30f * k);
            }
            else if (!BlockArmadaOrca.Busy)
            {
                float k = (here - LeapMs) % 1700f / 520f;
                if (k < 1f) y -= Mathf.Round(16f * Mathf.Sin(k * Mathf.PI));
            }
            Place(orcaRt, new Rect(OrcaX, WaterLine - (WaterLine - y - OrcaH) * shipScale - OrcaH, OrcaW, OrcaH), 0f);
        }
        if (winking.enabled) Place(winkingRt, new Rect(OrcaX, WaterLine - (WaterLine - WinkY(wink) - OrcaH) * shipScale - OrcaH, 39f, OrcaH), 0f);
    }

    private static float WinkY(float age)
    {
        float up = age < 220f ? BlockArmadaPixelArt.EaseBack(age / 220f) : age > WinkMs - 220f ? 1f - Mathf.Pow((age - (WinkMs - 220f)) / 220f, 2f) : 1f;
        return Mathf.Round(WaterLine - 36f * up + (up >= 1f ? Mathf.Sin(Time.unscaledTime * 5f) * 1.5f : 0f));
    }

    // Her golden glow, behind the ships.
    private void DrawOrcaGlow(float ms)
    {
        if (!orcaHere || orca == null || !orca.enabled) return;
        float middle = (1f - (orcaRt.anchorMin.y + orcaRt.anchorMax.y) * .5f) * WaterLine;
        BlockArmadaFxArt.Disc(sea, OrcaX + 19f * shipScale, middle - 2f * shipScale, 24f * shipScale,
            BlockArmadaPixelArt.Fade(BlockArmadaPixelArt.Hex(0xffe98f), .25f + .15f * Mathf.Sin(ms / 160f)));
    }

    // The glint of her wink and the foam round her.
    private void DrawWink(float ms)
    {
        float age = ms - winkAt * 1000f;
        if (orcaHere || age < 0f || age >= WinkMs) return;
        float glint = age - 380f;
        if (glint >= 0f && glint < 300f)
        {
            float l = Mathf.Round(1f + 5f * (1f - Mathf.Abs(glint / 300f * 2f - 1f)));
            float x = Mathf.Round(OrcaX + 10f * shipScale), y = Mathf.Round(WaterLine - (WaterLine - WinkY(age) - 17f) * shipScale);
            front.Fill(x - l, y, 2f * l + 1f, 1f, BlockArmadaPixelArt.White);
            front.Fill(x, y - l, 1f, 2f * l + 1f, BlockArmadaPixelArt.White);
        }
        for (int i = 0; i < 6; i++)
            front.Fill(OrcaX + 2f + i * 6f * shipScale + (Mathf.FloorToInt(ms / 120f) + i) % 3, WaterLine - 1f + i % 2, 3f, 1f, BlockArmadaPixelArt.White);
    }

    public static BlockArmadaShips Attach(RectTransform background, GridBoard board)
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        if (background == null || decor == null) return null;

        var existing = background.GetComponentInChildren<BlockArmadaShips>(true);
        if (existing != null) return existing;

        var go = new GameObject("BlockArmadaShips", typeof(RectTransform), typeof(RectMask2D));
        var rt = (RectTransform)go.transform;
        rt.SetParent(background, false);
        rt.anchorMin = new Vector2(0f, 1f - WaterLine / BgH);
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        var ships = go.AddComponent<BlockArmadaShips>();
        ships.decor = decor;
        ships.background = background;
        ships.board = board;
        ships.orca = ships.MakeShip("Orca", new[] { decor.orcaSwim }, out ships.orcaRt);
        ships.hero = ships.MakeShip("HeroShip", decor.heroShip, out ships.heroRt);
        ships.pirate = ships.MakeShip("PirateShip", decor.pirateShip, out ships.pirateRt);

        ships.winking = ships.MakeShip("OrcaWink", new[] { decor.orcaFrontSmall }, out ships.winkingRt);
        ships.orca.enabled = ships.winking.enabled = false;

        // The sea goes behind the ships and the foam at their hulls in front, both over the whole
        // background, since the waves reach below the line the ships are cut at.
        var size = new Vector2(BgW, BgH);
        ships.sea = BlockArmadaPixelLayer.Create(background, "BlockArmadaSea", size);
        ships.sea.transform.SetSiblingIndex(go.transform.GetSiblingIndex());
        ships.front = BlockArmadaPixelLayer.Create(background, "BlockArmadaFoam", size);
        ships.front.transform.SetSiblingIndex(go.transform.GetSiblingIndex() + 1);
        for (int i = 0; i < ships.bubbles.Length; i++)
            ships.bubbles[i] = new Bubble
            {
                x = (i % 2 != 0 ? 3f : 186f) + Random.value * 6f, y = 165f + Random.value * 255f,
                size = 1 + i % 3, v = 0.5f + Random.value * 0.7f
            };

        ships.Layout();
        return ships;
    }

    private void Awake() => Current = this;

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    /// <summary>One of our guns goes off after the delay (seconds), for line number i of a clear.</summary>
    public void Fire(int i, float delay) => guns.Add(new Gun { at = Time.time + delay, port = GunOrder[i % GunOrder.Length] });

    private static readonly int[] GunOrder = { 1, 0, 2 };

    private Image MakeShip(string shipName, Sprite[] frames, out RectTransform rt)
    {
        var go = new GameObject(shipName, typeof(RectTransform), typeof(Image));
        rt = (RectTransform)go.transform;
        rt.SetParent(transform, false);
        var img = go.GetComponent<Image>();
        img.raycastTarget = false;
        img.sprite = frames != null && frames.Length > 0 ? frames[0] : null;
        img.enabled = img.sprite != null;
        return img;
    }

    // Raises the background so its waterline meets the top of the board, and
    // picks a ship size that fits between the HUD and the board.
    private void Layout()
    {
        laidOutFor = new Vector2Int(Screen.width, Screen.height);
        float boardTop = BoardTopFromScreenTop();
        laidOutBoardTop = boardTop;

        float w = WaterLine / BgH;
        float raise = 0f;                                    // how far the background's top goes above the screen, in screen heights
        if (!float.IsNaN(boardTop) && boardTop < w)
            raise = (w - boardTop) / (1f - w);               // bottom stays on the screen's bottom edge

        bgRaise = raise;

        background.anchorMin = Vector2.zero;
        background.anchorMax = new Vector2(1f, 1f + raise);
        background.offsetMin = background.offsetMax = Vector2.zero;

        float bgScale = 1f + raise;                          // background height in screen heights
        float roomForShip = (float.IsNaN(boardTop) ? w : boardTop) - HudFraction();
        shipScale = Mathf.Clamp(roomForShip / (HeroRect.height / BgH * bgScale), 0.55f, 1f);
    }

    // The bottom of the HUD as a fraction of the screen's height from the top; it is larger on wide screens.
    private static float HudFraction() =>
        1f - BlockArmadaLayout.GameToScreen(new Rect(0f, 0f, BgW, HudBottom)).yMin / Mathf.Max(1, Screen.height);

    // The waterline: the top edge of the board (Pirate mode: a little above it, over the time bar), as a fraction of the screen height measured
    // from the top; NaN if it cannot be found.
    private float BoardTopFromScreenTop()
    {
        Camera cam = Camera.main;
        if (board == null || cam == null) return float.NaN;
        float topY = board.transform.position.y + board.height * board.cellSize * 0.5f + BoardFrameWorld
                     + BlockArmadaLayout.WaterAboveBoard * board.cellSize / 22f;
        Vector3 v = cam.WorldToViewportPoint(new Vector3(board.transform.position.x, topY, 0f));
        return 1f - v.y;
    }

    // Positions a ship given its rect in background pixels (y measured from the
    // top). The ship is scaled about its bottom left corner, so its hull stays
    // on the water.
    private void Place(RectTransform rt, Rect r, float dy)
    {
        float width = r.width * shipScale, height = r.height * shipScale;
        float bottom = r.y + r.height + dy, top = bottom - height;
        rt.anchorMin = new Vector2(r.x / BgW, 1f - bottom / WaterLine);
        rt.anchorMax = new Vector2((r.x + width) / BgW, 1f - top / WaterLine);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private void Update()
    {
        if (decor == null) return;

        if (laidOutFor.x != Screen.width || laidOutFor.y != Screen.height ||
            Mathf.Abs(BoardTopFromScreenTop() - laidOutBoardTop) > 0.002f)
            Layout();

        float t = Time.unscaledTime;
        float frameTime = Mathf.Max(0.02f, decor.frameTime);

        SetFrame(hero, decor.heroShip, Mathf.FloorToInt(t / frameTime));
        SetFrame(pirate, decor.pirateShip, Mathf.FloorToInt(t / frameTime) + 3);

        // A one-pixel swell, the pirate a little out of step with us; our ship kicks back as it fires.
        Rect heroAt = HeroRect, pirateAt = PirateRect;
        float heroDy = Mathf.Round(Mathf.Sin(t * 2.4f)), pirateDy = Mathf.Round(Mathf.Sin(t * 2.4f + 2.1f));
        for (int i = guns.Count - 1; i >= 0; i--)
        {
            float age = Time.time - guns[i].at;
            if (age >= 0f && age < 0.12f) heroAt.x = HeroRect.x - 1f;
            if (age > 0.7f) guns.RemoveAt(i);
        }
        pirateAt.x = PirateX(out bool danger);

        Place(heroRt, heroAt, heroDy + Sunk);
        Place(pirateRt, pirateAt, pirateDy);
        gun = new Vector2(pirateAt.x + 4f * shipScale, pirateAt.yMax + pirateDy - (pirateAt.height - 49f) * shipScale);
        MoveOrca(heroDy);

        MoveBubbles();
        if (t - seaDrawnAt >= SeaRedrawTime)
        {
            seaDrawnAt = t;
            DrawSea(t * 1000f, heroAt, heroDy, pirateAt, pirateDy, danger);
        }
    }

    // The pirates' place across the sea: nearer the less time is left. Without the timer they keep their distance.
    private float PirateX(out bool danger)
    {
        danger = false;
        BlockArmadaTimer timer = BlockArmadaTimer.Current;
        if (timer == null) return PirateRect.x;

        timeShown = Mathf.MoveTowards(timeShown, timer.Clock.Fraction, Mathf.Max(0.05f, Mathf.Abs(timer.Clock.Fraction - timeShown) * 3f) * Time.deltaTime);
        float near = HeroRect.x + HeroRect.width * shipScale + PirateGap;
        float x = Mathf.Round(Mathf.Lerp(near, PirateFarX, timeShown));
        if (timer.Clock.IsOut)
        {
            outFor += Time.deltaTime;
            return x - Mathf.Round(Mathf.Clamp01(outFor / 0.6f) * 8f);      // they reach us
        }
        outFor = 0f;
        danger = timer.Clock.Fraction <= DangerFraction;
        return danger && Mathf.FloorToInt(Time.unscaledTime / BubbleTick) % 4 < 2 ? x + 1f : x;
    }

    private void MoveBubbles()
    {
        for (int i = 0; i < bubbles.Length; i++)
        {
            bubbles[i].y -= bubbles[i].v * Time.unscaledDeltaTime / BubbleTick;
            if (bubbles[i].y < WaterLine + 18f) bubbles[i].y = BgH - 2f;
        }
    }

    private void DrawSea(float ms, Rect heroAt, float heroDy, Rect pirateAt, float pirateDy, bool danger)
    {
        if (sea == null || front == null) return;

        sea.Begin();
        BlockArmadaPixelArt.WaveFoam(sea, ms, default);
        BlockArmadaPixelArt.Glints(sea, ms);
        foreach (Bubble b in bubbles)
        {
            float sway = Mathf.Sin((ms / 90f + b.y) / 6f) * 1.5f;
            BlockArmadaPixelArt.Ring(sea, BlockArmadaPixelArt.Round(b.x + sway), BlockArmadaPixelArt.Round(b.y), b.size, BlockArmadaPixelArt.Bubble);
        }
        DrawOrcaGlow(ms);
        sea.End();

        front.Begin();
        if (Sunk > 0f)
            for (int i = 0; i < 6; i++)                                     // the last of the air
                front.Fill(heroAt.x + (21f + i * 7f) * shipScale, Mathf.Round(WaterLine - 1f - Mathf.Repeat(ms / 300f + i / 6f, 1f) * 10f), 2f, 2f, BlockArmadaPixelArt.Hex(0xd8f6ff));
        else if (hero != null && hero.enabled)
            BlockArmadaPixelArt.HullFoam(front, heroAt.x + 12f * shipScale, heroAt.x + 58f * shipScale, ms, WaterLine - 1f, 0.6f * shipScale, 1);
        if (pirate != null && pirate.enabled)
            BlockArmadaPixelArt.HullFoam(front, pirateAt.x + 17f * shipScale, pirateAt.x + 64f * shipScale, ms + 400f, WaterLine - 1f, 0.55f * shipScale, -1);

        float heroTop = heroAt.yMax + heroDy - heroAt.height * shipScale;
        foreach (Gun gun in guns)
            BlockArmadaPixelArt.Muzzle(front, heroAt.x + (20f + gun.port * 16f) * shipScale, heroTop + 64f * shipScale, (Time.time - gun.at) * 1000f);

        if (danger && Mathf.FloorToInt(ms / 220f) % 2 != 0)
        {
            // Over the pirates' mast, but never up under the HUD.
            float pirateTop = pirateAt.yMax + pirateDy - pirateAt.height * shipScale;
            float hud = (HudFraction() + bgRaise) / (1f + bgRaise) * BgH;
            BlockArmadaPixelArt.WarningMark(front, Mathf.Round(pirateAt.x + 35f * shipScale), Mathf.Round(Mathf.Max(hud + 2f, pirateTop - 5f)));
        }
        DrawWink(ms);
        front.End();
    }

    private static void SetFrame(Image img, Sprite[] frames, int index)
    {
        if (img == null || frames == null || frames.Length == 0) return;
        Sprite s = frames[((index % frames.Length) + frames.Length) % frames.Length];
        if (img.sprite != s) img.sprite = s;
    }
}
