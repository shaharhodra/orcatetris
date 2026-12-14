using UnityEngine;
using UnityEngine.UI;

// Draws the two Block Armada ships over the top of the game background:
// ours on the left, the pirate on the right, both riding a gentle swell.
// Everything is placed in the background's own pixel grid (195x422 game
// pixels). The board in this game sits higher than in Block Armada, so the
// background is raised until its waterline meets the top of the board, and the
// ships shrink if needed to stay clear of the HUD.
// ThemeManager adds this only while the Block Armada themes are on.
public class BlockArmadaShips : MonoBehaviour
{
    private const float BgW = 195f, BgH = 422f;
    private const float WaterLine = 117f;          // the ships are clipped here, as in Block Armada
    // Game px kept free at the top of the screen for the HUD; the timer adds a time bar row under it.
    private static float HudBottom => BlockArmadaFeatures.Timer ? 60f : 38f;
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
        ships.Layout();
        return ships;
    }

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

        background.anchorMin = Vector2.zero;
        background.anchorMax = new Vector2(1f, 1f + raise);
        background.offsetMin = background.offsetMax = Vector2.zero;

        float bgScale = 1f + raise;                          // background height in screen heights
        float roomForShip = (float.IsNaN(boardTop) ? w : boardTop) - HudBottom / BgH;
        shipScale = Mathf.Clamp(roomForShip / (HeroRect.height / BgH * bgScale), 0.55f, 1f);
    }

    // The top edge of the board, as a fraction of the screen height measured
    // from the top; NaN if it cannot be found.
    private float BoardTopFromScreenTop()
    {
        Camera cam = Camera.main;
        if (board == null || cam == null) return float.NaN;
        float topY = board.transform.position.y + board.height * board.cellSize * 0.5f + BoardFrameWorld;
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

        // A one-pixel swell, the pirate a little out of step with us.
        Place(heroRt, HeroRect, Mathf.Round(Mathf.Sin(t * 2.4f)));
        Place(pirateRt, PirateRect, Mathf.Round(Mathf.Sin(t * 2.4f + 2.1f)));
    }

    private static void SetFrame(Image img, Sprite[] frames, int index)
    {
        if (img == null || frames == null || frames.Length == 0) return;
        Sprite s = frames[((index % frames.Length) + frames.Length) % frames.Length];
        if (img.sprite != s) img.sprite = s;
    }
}
