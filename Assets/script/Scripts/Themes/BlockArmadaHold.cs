using DG.Tweening;
using TMPro;
using UnityEngine;

// Block Armada's save box in Classic: clearing a
// treasure chest opens it under the tray. Drop a piece in it to keep it for later, then drag
// it out and play it; the box goes once its piece is played. Built by BlockArmadaHud.
// See BlockArmadaHoldRules.
public class BlockArmadaHold : MonoBehaviour
{
    public static BlockArmadaHold Current { get; private set; }

    /// <summary>The box is under the tray (a chest was cleared and its piece not played yet).</summary>
    public bool IsOpen { get; private set; }
    /// <summary>The piece kept in the box, if any.</summary>
    public Shape Held { get; private set; }

    // Where the box sits, as a fraction of the camera view.
    private static readonly Vector2 BoxView = new Vector2(0.4f, 0.085f);
    private static readonly Vector2 PieceView = new Vector2(0.58f, 0.085f);
    private const float PieceScale = 0.45f;     // the saved piece, smaller than in the tray

    private TMP_FontAsset font;
    private GridBoard board;
    private GridPlacer placer;
    private ShapeTrayManager tray;

    private Transform root;
    private SpriteRenderer chest;
    private TextMeshPro label;
    private float boxSize = 1f;
    private bool hovered;
    private bool shown;                         // the chest has flown to its place: the box can be used

    public void Init(TMP_FontAsset font) => this.font = font;

    private void Awake() => Current = this;

    private void Start()
    {
        board = FindFirstObjectByType<GridBoard>();
        placer = FindFirstObjectByType<GridPlacer>();
        tray = FindFirstObjectByType<ShapeTrayManager>();
        if (placer != null) placer.OnLinesCleared += HandleLinesCleared;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent += HandleRestart;
        Build();
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (placer != null) placer.OnLinesCleared -= HandleLinesCleared;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent -= HandleRestart;
    }

    // In Pirate mode the box has its own place under the tray, wherever the camera puts the board.
    private Vector3 World(Vector2 view)
    {
        if (BlockArmadaFeatures.InPirate && board != null)
        {
            float px = board.cellSize / 22f;
            float down = 92f + BlockArmadaLayout.FrameToTray + BlockArmadaLayout.TrayToBox;
            return new Vector3(board.transform.position.x + (view.x - 0.5f) * 195f * px, board.transform.position.y - down * px, 0f);
        }
        Camera cam = Camera.main;
        if (cam == null) return Vector3.zero;
        Vector3 p = cam.ViewportToWorldPoint(new Vector3(view.x, view.y, Mathf.Abs(cam.transform.position.z)));
        p.z = 0f;
        return p;
    }

    private void Build()
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        root = new GameObject("BA_SaveBox").transform;
        root.SetParent(transform, false);
        root.position = World(BoxView);

        var go = new GameObject("Chest");
        go.transform.SetParent(root, false);
        chest = go.AddComponent<SpriteRenderer>();
        chest.sprite = decor != null ? decor.dockChestOpen : null;
        chest.sortingOrder = 18;
        float cell = board != null ? board.cellSize : 1f;
        if (chest.sprite != null)
            boxSize = cell * 1.3f / Mathf.Max(0.0001f, chest.sprite.bounds.size.x);
        go.transform.localScale = Vector3.one * boxSize;

        var textGo = new GameObject("SaveText", typeof(RectTransform));
        textGo.transform.SetParent(root, false);
        label = textGo.AddComponent<TextMeshPro>();
        if (font != null) label.font = font;
        label.text = "SAVE A PIECE";
        label.alignment = TextAlignmentOptions.Left;
        label.enableAutoSizing = true;
        label.fontSizeMin = 0.1f;
        label.fontSizeMax = 40f;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = new Color(1f, 0.91f, 0.56f);
        label.outlineWidth = 0.25f;
        label.outlineColor = new Color32(18, 6, 10, 255);
        label.rectTransform.sizeDelta = new Vector2(cell * 3.2f, cell * 0.6f);
        label.rectTransform.pivot = new Vector2(0f, 0.5f);
        label.transform.localPosition = new Vector3(cell * 0.85f, 0f, 0f);
        label.sortingOrder = 18;

        root.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!IsOpen || root == null) return;
        // The empty box bobs and invites a piece; the label blinks.
        if (Held == null)
        {
            float bob = Mathf.Sin(Time.time * 3.3f) * 0.04f;
            chest.transform.localPosition = new Vector3(0f, bob, 0f);
            label.enabled = Mathf.FloorToInt(Time.time * 2f) % 2 == 0;
        }
        float want = boxSize * (hovered ? 1.25f : 1f);
        chest.transform.localScale = Vector3.Lerp(chest.transform.localScale, Vector3.one * want, Time.deltaTime * 14f);
    }

    // ---- the chest opens the box ----

    private void HandleLinesCleared(LineClearResult result)
    {
        if (result.ChestsFired <= 0 || IsOpen || root == null) return;
        IsOpen = true;
        Held = null;
        if (BlockArmadaStage.Current == null) Arrive();      // otherwise when the chest has flown there
    }

    /// <summary>Where the box sits.</summary>
    public Vector3 BoxPlace => World(BoxView);

    /// <summary>The treasure chest has landed: the box shows.</summary>
    public void Arrive()
    {
        if (!IsOpen || shown || root == null) return;
        shown = true;
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        if (decor != null) chest.sprite = decor.dockChestOpen;
        root.gameObject.SetActive(true);
        label.enabled = true;
        root.localScale = Vector3.zero;
        root.DOKill();
        root.DOScale(1f, 0.32f).SetEase(Ease.OutBack).SetLink(root.gameObject);
        SoundManager.instance?.PlayButtonClick();
        BlockArmadaTutorial.Demonstrate(BlockArmadaTutorialRules.ChestDemo);
    }

    /// <summary>The box is in its place and empty.</summary>
    public bool WaitsForPiece => IsOpen && shown && Held == null;

    /// <summary>The box and its words, in the world.</summary>
    public Bounds Area
    {
        get
        {
            float cell = board != null ? board.cellSize : 1f;
            return new Bounds(root.position + new Vector3(cell * 1.55f, 0f, 0f), new Vector3(cell * 5.1f, cell * 1.9f, 0f));
        }
    }

    /// <summary>Blocks cleared another way (the orca strike): a chest among them opens the box.</summary>
    public void Cleared(LineClearResult result) => HandleLinesCleared(result);

    // ---- the drag handler asks these ----

    /// <summary>A tray piece is dragged: the box grows when the finger is over it.</summary>
    public void Hover(Shape shape, Vector3 pointerWorld) =>
        hovered = shape != null && CanTake(shape) && IsOver(pointerWorld);

    public void EndHover() => hovered = false;

    private bool CanTake(Shape shape) => IsOpen && shown && Held == null && shape != null;

    private bool IsOver(Vector3 pointerWorld)
    {
        if (root == null) return false;
        float cell = board != null ? board.cellSize : 1f;
        Vector3 d = pointerWorld - root.position;
        return Mathf.Abs(d.x) < cell * 1.5f && d.y < cell * 1.3f && d.y > -cell * 2f;
    }

    /// <summary>A tray piece dropped over the empty box goes in it. Returns whether it did.</summary>
    public bool TryStash(Shape shape, Vector3 pointerWorld)
    {
        hovered = false;
        if (!CanTake(shape) || !IsOver(pointerWorld)) return false;

        shape.transform.SetParent(root, true);
        Keep(shape);
        chest.transform.DOKill(true);
        chest.transform.DOPunchScale(Vector3.one * boxSize * 0.25f, 0.25f, 6, 0.5f);
        BlockArmadaSound.Play("stash");

        if (tray != null) tray.ReleaseShape(shape);
        return true;
    }

    private void Keep(Shape shape)
    {
        Held = shape;
        var drag = shape.GetComponent<ShapeDragHandler>();
        if (drag != null) drag.SetHome(World(PieceView), PieceScale);

        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        if (decor != null) chest.sprite = decor.dockChestClosed;
        chest.transform.localPosition = Vector3.zero;
        label.enabled = false;
    }

    // ---- a game left in the middle (SavedGameKeeper) ----

    public void Save(SavedPirateGame game)
    {
        game.boxOpen = IsOpen;
        if (Held != null && tray != null) game.boxed.Add(tray.SavePiece(Held));
    }

    public void Restore(SavedPirateGame game)
    {
        if (!game.boxOpen || root == null) return;
        IsOpen = shown = true;
        root.localScale = Vector3.one;
        root.gameObject.SetActive(true);
        Shape shape = game.boxed.Count > 0 && tray != null ? tray.SpawnPiece(game.boxed[0], root) : null;
        if (shape != null)
        {
            tray.DressPiece(shape, game.boxed[0]);
            Keep(shape);
        }
        else BlockArmadaTutorial.Demonstrate(BlockArmadaTutorialRules.ChestDemo);
    }

    /// <summary>The saved piece is being played: the box's one use is spent.</summary>
    public void Played(Shape shape)
    {
        if (shape == null || shape != Held) return;
        Held = null;
        Close(true);
    }

    /// <summary>For the no-moves check: does the box still give a move?</summary>
    public bool GivesMove(int trayPieces, System.Func<Shape, bool> fits) =>
        BlockArmadaHoldRules.BoxGivesMove(IsOpen, Held != null, Held != null && fits(Held), trayPieces);

    private void Close(bool poof)
    {
        IsOpen = false;
        shown = false;
        hovered = false;
        if (root == null) return;
        root.DOKill();
        if (poof) BlockArmadaSound.Play("boxPoof");
        if (poof)
            root.DOScale(0f, 0.25f).SetEase(Ease.InBack).SetLink(root.gameObject)
                .OnComplete(() => { if (!IsOpen) root.gameObject.SetActive(false); });
        else
            root.gameObject.SetActive(false);
    }

    private void HandleRestart(LevelData _)
    {
        if (Held != null) Destroy(Held.gameObject);
        Held = null;
        Close(false);
    }
}
