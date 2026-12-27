using UnityEngine;
using UnityEngine.UI;

// Draws the two Block Armada ships over the top of the game background:
// ours on the left, the pirate on the right, both riding a gentle swell.
// Everything is placed in the background's own pixel grid (195x422 game
// pixels). The board in this game sits higher than in Block Armada, so the
// background is raised until its waterline meets the top of the board, and the
// ships shrink if needed to stay clear of the HUD.
// The sea around them is alive too: foam on the waves and along the hulls, glints and bubbles.
// In Pirate mode the two fight (BlockArmadaBattleRun): our ship's looks and guns go by its level, each
// pirate ship is another one, and they are shaken by hits, sink, and the next one sails in.
// ThemeManager adds this only while the Block Armada themes are on.
public class BlockArmadaShips : MonoBehaviour
{
    private const float BgW = 195f, BgH = 422f;
    private const float WaterLine = 117f;          // the ships are clipped here, as in Block Armada
    // Game px kept free at the top of the screen for the HUD (Pirate mode has no coins row under it).
    private static float HudBottom => BlockArmadaFeatures.Battle ? 30f : 38f;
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

    // Pirate mode: the whole pirate ship is on the screen, this far from its edge; the first is a small one.
    private const float PirateFromEdge = 2f, HitTime = 0.3f, TiltAsSinking = 24f;
    private static readonly Rect SloopRect = new Rect(137f, 67f, 52f, 53f);
    private const float SeaRedrawTime = 0.05f, BubbleTick = 0.09f;

    private struct Bubble { public float x, y, v; public int size; }
    private struct Gun { public float at; public int port; }

    private readonly Bubble[] bubbles = new Bubble[12];
    private readonly System.Collections.Generic.List<Gun> guns = new System.Collections.Generic.List<Gun>();
    private BlockArmadaPixelLayer sea, front;      // behind and in front of the ships
    private Rect heroNow = HeroRect, pirateNow = PirateRect;    // as drawn: scaled, in background px
    private float oursHitAt = float.NegativeInfinity, piratesHitAt = float.NegativeInfinity;
    private float piratesSinkSince = -1f;          // under 0: afloat
    private float piratesComeAt = float.NegativeInfinity, piratesComeTime = 1f;
    private float seaDrawnAt = -1f;

    // ---- the orca in the sea between the ships, in front of them (Pirate mode) ----

    private const float OrcaW = 38f, OrcaH = 41f, WinkMs = 1150f, LeapMs = 700f;
    // Her left edge: she is in the middle of the water between our bow and the pirates', where no ship hides her.
    private float OrcaX => Mathf.Round((HeroRect.x + HeroRect.width * shipScale + BgW - PirateRect.width * shipScale - PirateFromEdge - OrcaW * shipScale) * .5f);
    private Image orca, winking;
    private RectTransform orcaRt, winkingRt;
    private bool orcaHere;
    private float orcaCameAt, winkAt = float.NegativeInfinity;      // unscaled seconds
    private Vector2 gun = new Vector2(171f, 91f);

    /// <summary>The pirates' gun on the screen, in its pixels.</summary>
    public Vector2 PirateGun => OnScreen(gun);
    /// <summary>Where the orca leaps out of the sea and dives back in, on the screen, in its pixels.</summary>
    public Vector2 OrcaPlace => OnScreen(new Vector2(OrcaX + OrcaW * .5f * shipScale, WaterLine - 17f * shipScale));

    /// <summary>She leaps out of the water and stays between the ships.</summary>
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
    public void Sink(bool sinks)
    {
        if (!sinks) sinksSince = -1f;
        else if (sinksSince < 0f) sinksSince = Time.unscaledTime;
    }

    // How far down our ship is, in game px.
    private float Sunk => sinksSince < 0f ? 0f : Mathf.Min(SunkAt, Mathf.Round((Time.unscaledTime - sinksSince) * SinkPxPerSecond));

    // ---- the battle (Pirate mode) ----

    private static BlockArmadaBattleRun Run => BlockArmadaBattleRun.Current;

    /// <summary>A place on our ship, on the screen in its pixels; parts of the ship from its top left.</summary>
    public Vector2 OnOurs(float fx, float fy) => OnScreen(new Vector2(heroNow.x + heroNow.width * fx, heroNow.y + heroNow.height * fy));
    /// <summary>A place on the pirates' ship, likewise.</summary>
    public Vector2 OnPirates(float fx, float fy) => OnScreen(new Vector2(pirateNow.x + pirateNow.width * fx, pirateNow.y + pirateNow.height * fy));
    /// <summary>The gun that fires shot number n of a volley.</summary>
    public Vector2 OurGun(int n) => OnScreen(GunAt(PortFor(n)));

    public void OursHit() => oursHitAt = Time.time;
    public void PiratesHit() => piratesHitAt = Time.time;
    public void PiratesSink() => piratesSinkSince = Time.time;

    /// <summary>The next pirate ship sails in from the right.</summary>
    public void PiratesCome(float seconds)
    {
        piratesSinkSince = -1f;
        piratesComeAt = Time.time;
        piratesComeTime = Mathf.Max(.01f, seconds);
    }

    /// <summary>A new run: they are in their place at once.</summary>
    public void PiratesAreHere()
    {
        piratesSinkSince = -1f;
        piratesComeAt = piratesHitAt = oursHitAt = float.NegativeInfinity;
    }

    // Without a battle the guns take turns from the middle; in one, the ship's bow gun is its first.
    private static int PortFor(int n)
    {
        if (Run == null) return GunOrder[n % GunOrder.Length];
        return 2 - n % BlockArmadaBattle.GunsAt(Run.Battle.Level);
    }

    private Vector2 GunAt(int port) => new Vector2(heroNow.x + (20f + port * 16f) * shipScale, heroNow.y + 64f * shipScale);

    // A ship that was just hit jolts to and fro.
    private static float Jolt(float hitAt)
    {
        float age = Time.time - hitAt;
        return age < 0f || age > HitTime ? 0f : Mathf.Round(3f * (1f - age / HitTime) * Mathf.Cos(age * 55f));
    }

    private Sprite[] OurFrames()
    {
        Sprite[] frames = Run != null ? BlockArmadaFleet.Ours(Run.Battle.Level) : null;
        return frames ?? decor.heroShip;
    }

    private Sprite[] PirateFrames()
    {
        if (Run == null) return decor.pirateShip;
        if (SmallPirate) return decor.pirateShipHome;
        return BlockArmadaFleet.Pirates(Run.Battle.FoeKind) ?? decor.pirateShip;
    }

    private bool SmallPirate => Run != null && Run.Battle.FoeKind == 0 && decor.pirateShipHome != null && decor.pirateShipHome.Length > 0;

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
        ships.hero = ships.MakeShip("HeroShip", decor.heroShip, out ships.heroRt);
        ships.pirate = ships.MakeShip("PirateShip", decor.pirateShip, out ships.pirateRt);

        ships.orca = ships.MakeShip("Orca", new[] { decor.orcaSwim }, out ships.orcaRt);     // after the ships: in front of them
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
    public void Fire(int i, float delay) => guns.Add(new Gun { at = Time.time + delay, port = PortFor(i) });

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

    // The waterline: the top edge of the board (Pirate mode: a little above it, over the ships' bars), as a fraction of the screen height measured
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

        SetFrame(hero, OurFrames(), Mathf.FloorToInt(t / frameTime));
        SetFrame(pirate, PirateFrames(), Mathf.FloorToInt(t / frameTime) + 3);

        // A one-pixel swell, the pirate a little out of step with us; our ship kicks back as it fires.
        Rect heroAt = HeroRect, pirateAt = SmallPirate ? SloopRect : PirateRect;
        float heroDy = Mathf.Round(Mathf.Sin(t * 2.4f)), pirateDy = Mathf.Round(Mathf.Sin(t * 2.4f + 2.1f));
        for (int i = guns.Count - 1; i >= 0; i--)
        {
            float age = Time.time - guns[i].at;
            if (age >= 0f && age < 0.12f) heroAt.x = HeroRect.x - 1f;
            if (age > 0.7f) guns.RemoveAt(i);
        }
        float tilt = 0f;
        bool danger = Run != null && Run.Aiming;
        if (Run != null)
        {
            heroAt.x += Jolt(oursHitAt);
            pirateAt.x = Mathf.Round(BgW - pirateAt.width * shipScale - PirateFromEdge) + Jolt(piratesHitAt);
            float coming = (Time.time - piratesComeAt) / piratesComeTime;
            if (coming < 1f) pirateAt.x += Mathf.Round(Mathf.Pow(1f - Mathf.Clamp01(coming), 2f) * 90f);
            if (piratesSinkSince >= 0f)
            {
                float sinking = Time.time - piratesSinkSince;
                pirateDy += Mathf.Min(90f, Mathf.Round(sinking * SinkPxPerSecond * 1.3f));
                tilt = -TiltAsSinking * Mathf.Clamp01(sinking / 1.2f);
            }
        }

        Place(heroRt, heroAt, heroDy + Sunk);
        Place(pirateRt, pirateAt, pirateDy);
        pirateRt.localRotation = Quaternion.Euler(0f, 0f, tilt);
        heroNow = Drawn(heroAt, heroDy);
        pirateNow = Drawn(pirateAt, pirateDy);
        gun = new Vector2(pirateNow.x + 4f * shipScale, pirateNow.y + pirateNow.height * (49f / 77f));
        MoveOrca(heroDy);

        MoveBubbles();
        if (t - seaDrawnAt >= SeaRedrawTime)
        {
            seaDrawnAt = t;
            DrawSea(t * 1000f, heroAt, heroDy, pirateAt, pirateDy, danger);
        }
    }

    // A ship's place once it is scaled about its bottom left corner.
    private Rect Drawn(Rect r, float dy) =>
        new Rect(r.x, r.yMax + dy - r.height * shipScale, r.width * shipScale, r.height * shipScale);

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
        if (pirate != null && pirate.enabled && piratesSinkSince < 0f)
            BlockArmadaPixelArt.HullFoam(front, pirateAt.x + pirateAt.width * (17f / 76f) * shipScale, pirateAt.x + pirateAt.width * (64f / 76f) * shipScale, ms + 400f, WaterLine - 1f, 0.55f * shipScale, -1);

        foreach (Gun gun in guns)
        {
            Vector2 at = GunAt(gun.port);
            BlockArmadaPixelArt.Muzzle(front, at.x, at.y, (Time.time - gun.at) * 1000f);
        }

        if (piratesSinkSince >= 0f && Time.time - piratesSinkSince < 1.7f)
            for (int i = 0; i < 7; i++)
                front.Fill(pirateAt.x + pirateAt.width * (.2f + i * .1f) * shipScale, Mathf.Round(WaterLine - 1f - Mathf.Repeat(ms / 300f + i / 7f, 1f) * 10f), 2f, 2f, BlockArmadaPixelArt.Hex(0xd8f6ff));

        if (danger && Mathf.FloorToInt(ms / 220f) % 2 != 0)
        {
            // Over the pirates' mast, but never up under the HUD.
            float pirateTop = pirateAt.yMax + pirateDy - pirateAt.height * shipScale;
            float hud = (HudFraction() + bgRaise) / (1f + bgRaise) * BgH;
            BlockArmadaPixelArt.WarningMark(front, Mathf.Round(pirateAt.x + (pirateAt.width * .5f - 3f) * shipScale), Mathf.Round(Mathf.Max(hud + 2f, pirateTop - 5f)));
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
