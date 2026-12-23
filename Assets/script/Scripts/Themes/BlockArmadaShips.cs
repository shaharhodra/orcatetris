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

        Place(heroRt, heroAt, heroDy);
        Place(pirateRt, pirateAt, pirateDy);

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
        sea.End();

        front.Begin();
        if (hero != null && hero.enabled)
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
        front.End();
    }

    private static void SetFrame(Image img, Sprite[] frames, int index)
    {
        if (img == null || frames == null || frames.Length == 0) return;
        Sprite s = frames[((index % frames.Length) + frames.Length) % frames.Length];
        if (img.sprite != s) img.sprite = s;
    }
}
