using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The first-launch tutorial, in every mode: the screen goes dim and a finger takes a piece from the
// tray and carries it to the board, again and again, until the player places a piece. It steps aside
// while the player holds a piece, and once a piece is placed it never comes back.
// Attached by BlockArmadaHud.
public class BlockArmadaFirstMove : MonoBehaviour
{
    public const string SeenPref = "ba_first_move_seen";
    /// <summary>Set by the tutorial this one replaced: that player already knows the game.</summary>
    public const string OldTutorialPref = "DidCompleteTutorial";

    private const float QuietFor = 0.7f;       // the board and the tray settle first

    private static BlockArmadaFirstMove current;

    /// <summary>The player has not placed a first piece yet: the clock, the enemies and the other tutorials wait.</summary>
    public static bool Showing => current != null;

    private struct Part { public RectTransform rt; public Vector2 offset, size; }

    private readonly List<Part> parts = new List<Part>();
    private CanvasGroup carried;
    private BlockArmadaFinger finger;
    private ShapeTrayManager tray;
    private GridPlacer placer;
    private GridBoard board;
    private float quiet, clock;

    private Shape piece;
    private Vector2Int place;
    private Vector3 centre;         // the piece's middle, in the tray
    private Bounds bounds;

    /// <summary>Starts it if this player has never placed a piece.</summary>
    public static void AttachIfNew(GameObject host)
    {
        if (PlayerPrefs.GetInt(SeenPref, 0) == 1 || PlayerPrefs.GetInt(OldTutorialPref, 0) == 1) return;
        current = host.AddComponent<BlockArmadaFirstMove>();
    }

    private void Start()
    {
        tray = FindFirstObjectByType<ShapeTrayManager>();
        placer = FindFirstObjectByType<GridPlacer>();
        board = FindFirstObjectByType<GridBoard>();
        if (tray == null || placer == null || board == null)
        {
            Stop();
            return;
        }
        placer.OnShapePlaced += HandlePlaced;
        finger = BlockArmadaFinger.Create("FirstMove");
    }

    private void OnDestroy()
    {
        if (current == this) current = null;
        if (placer != null) placer.OnShapePlaced -= HandlePlaced;
        if (finger != null) finger.Leave();
    }

    private void HandlePlaced(Shape _)
    {
        PlayerPrefs.SetInt(SeenPref, 1);
        PlayerPrefs.Save();
        AnalyticsManager.instance?.SendEvent(
            AnalyticsManager.AnalyticsEvent.TutorialStep.ToString(),
            AnalyticsManager.AnalyticsParam.Of("StepIndex", 0));
        Stop();
    }

    // The others go on at once, not when Unity gets to destroying this.
    private void Stop()
    {
        if (current == this) current = null;
        Destroy(this);
    }

    private void Update()
    {
        if (finger == null) return;

        quiet = Quiet() ? quiet + Time.unscaledDeltaTime : 0f;
        finger.Show = quiet >= QuietFor && (piece != null || Choose());
        if (!finger.Show)
        {
            // Faded out: the next show starts over, with the board and tray as they are then.
            if (finger.Hidden) Forget();
            return;
        }

        clock += Time.unscaledDeltaTime;
        Play(BlockArmadaFirstMoveRules.At(clock));
    }

    // Nothing is over the game and every piece lies in the tray.
    private bool Quiet()
    {
        if (ShapeDragHandler.InputBlocked || BlockArmadaFx.PopupShowing() || BlockArmadaEndScreen.Showing) return false;
        bool any = false;
        foreach (Shape shape in tray.GetAvailableShapes())
        {
            if (!shape.TryGetComponent(out ShapeDragHandler handler)) continue;
            if (!handler.IsResting) return false;
            any = true;
        }
        return any;
    }

    // ---- what to show ----

    private bool Choose()
    {
        Forget();
        float best = float.MinValue;
        var cells = new List<(int x, int y)>();
        foreach (Shape shape in tray.GetAvailableShapes())
        {
            Vector2Int[] offsets = shape.GetCells(board.cellSize);
            if (offsets.Length == 0) continue;
            for (int x = 0; x < board.width; x++)
                for (int y = 0; y < board.height; y++)
                {
                    var at = new Vector2Int(x, y);
                    if (!placer.CanPlaceShape(shape, at)) continue;
                    cells.Clear();
                    foreach (Vector2Int o in offsets) cells.Add((x + o.x, y + o.y));
                    float score = BlockArmadaFirstMoveRules.Score(board.width, board.height,
                        (cx, cy) => board.IsOccupied(new Vector2Int(cx, cy)), cells);
                    if (score <= best) continue;
                    best = score;
                    piece = shape;
                    place = at;
                }
        }
        if (piece == null) return false;
        Copy();
        return parts.Count > 0;
    }

    private void Forget()
    {
        piece = null;
        clock = 0f;
        parts.Clear();
        if (carried != null) Destroy(carried.gameObject);
        carried = null;
    }

    // A picture of the piece for the finger to carry; the real one stays in the tray.
    private void Copy()
    {
        var renderers = new List<SpriteRenderer>();
        foreach (SpriteRenderer r in piece.GetComponentsInChildren<SpriteRenderer>())
            if (r.enabled && r.sprite != null) renderers.Add(r);
        if (renderers.Count == 0) return;
        renderers.Sort((a, b) => a.sortingOrder.CompareTo(b.sortingOrder));

        bounds = renderers[0].bounds;
        foreach (SpriteRenderer r in renderers) bounds.Encapsulate(r.bounds);
        centre = bounds.center;

        carried = new GameObject("Piece", typeof(RectTransform)).AddComponent<CanvasGroup>();
        var root = (RectTransform)carried.transform;
        root.SetParent(finger.Content, false);
        root.anchorMin = root.anchorMax = root.sizeDelta = Vector2.zero;
        foreach (SpriteRenderer r in renderers)
        {
            var img = new GameObject("Block", typeof(RectTransform)).AddComponent<Image>();
            img.sprite = r.sprite;
            img.color = r.color;
            img.raycastTarget = false;
            RectTransform rt = img.rectTransform;
            rt.SetParent(root, false);
            rt.localRotation = r.transform.rotation;
            rt.localScale = new Vector3(r.flipX ? -1f : 1f, r.flipY ? -1f : 1f, 1f);
            Bounds own = r.localBounds;
            Vector3 scale = r.transform.lossyScale;
            parts.Add(new Part
            {
                rt = rt,
                offset = r.transform.TransformPoint(own.center) - centre,
                size = new Vector2(own.size.x * Mathf.Abs(scale.x), own.size.y * Mathf.Abs(scale.y))
            });
        }
    }

    // ---- the show ----

    private void Play(BlockArmadaFirstMoveRules.Moment m)
    {
        Camera cam = Camera.main;
        if (cam == null) return;

        // From its size in the tray to its size on the board.
        float grown = GameSettings.GetFloat(RemoteConfigKeys.DragHeldScale) /
                      Mathf.Max(0.01f, GameSettings.GetFloat(RemoteConfigKeys.DragTrayScale));
        Vector3 goal = board.GridToWorld(place) + (centre - piece.transform.position) * grown;

        // Held, the piece floats over the fingertip, as in the game.
        float full = bounds.extents.y * grown + board.cellSize * 0.3f;
        Vector3 tip = Vector3.Lerp(centre, goal + Vector3.down * full, m.Travel);
        Vector3 middle = m.Travel < 1f ? tip + Vector3.up * (full * m.Lift) : goal;

        float unit = Vector2.Distance(cam.WorldToScreenPoint(middle), cam.WorldToScreenPoint(middle + Vector3.right));
        float scale = Mathf.Lerp(1f, grown, m.Travel > 0f ? 1f : m.Lift) * unit;
        ((RectTransform)carried.transform).anchoredPosition = cam.WorldToScreenPoint(middle);
        carried.alpha = m.Piece;
        foreach (Part p in parts)
        {
            p.rt.anchoredPosition = p.offset * scale;
            p.rt.sizeDelta = p.size * scale;
        }

        finger.Tip = cam.WorldToScreenPoint(tip);
        finger.Press = m.Press;
        finger.FingerAlpha = m.Finger;

        // The piece is bright in the tray until it is taken; its place on the board always is.
        finger.Windows.Clear();
        if (m.Piece < 1f) finger.Windows.Add(OnScreen(cam, bounds.center, bounds.size + Vector3.one * (board.cellSize * 0.2f)));
        finger.Marks.Clear();
        foreach (Vector2Int o in piece.GetCells(board.cellSize))
            finger.Marks.Add(OnScreen(cam, board.GridToWorld(place + o), Vector3.one * board.cellSize));
    }

    private static Rect OnScreen(Camera cam, Vector3 middle, Vector3 size)
    {
        Vector2 a = cam.WorldToScreenPoint(middle - size * 0.5f), b = cam.WorldToScreenPoint(middle + size * 0.5f);
        return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }
}
