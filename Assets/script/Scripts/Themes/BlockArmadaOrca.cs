using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Block Armada's orca in Classic (only with the orca switch on): clear the three A tiles to
// spell ORCAAA and call her, once per game. Tap the ORCA! button, then pick a spot on the
// board: she smashes two rows and two columns there. The clock stands still while you aim.
// BlockArmadaHud places the plaque, the button and the hint; this fills them in.
// See BlockArmadaOrcaRules.
public class BlockArmadaOrca : MonoBehaviour
{
    public static BlockArmadaOrca Current { get; private set; }

    /// <summary>Aiming or striking: the clock and the enemies wait.</summary>
    public static bool Busy => Current != null && (Current.aiming || Current.striking);

    public int Collected { get; private set; }
    public bool Ready { get; private set; }
    public bool Used { get; private set; }
    /// <summary>The ORC plaque is up (letters found, orca not here yet).</summary>
    public bool PlaqueShowing => plaque != null && plaque.gameObject.activeSelf;

    private RectTransform root, plaque, button, hint;
    private TMP_FontAsset font;
    private Image buttonImage;
    private TextMeshProUGUI buttonLabel, hintText;
    private readonly Image[] slots = new Image[BlockArmadaOrcaRules.Letters];
    private readonly TextMeshProUGUI[] slotA = new TextMeshProUGUI[BlockArmadaOrcaRules.Letters];
    private float slicedFor = -1f;

    private GridBoard board;
    private GridPlacer placer;
    private bool aiming, striking, pressing;
    private Vector2Int? aimCell;
    private readonly List<SpriteRenderer> marks = new List<SpriteRenderer>();
    private Sprite square;

    private static readonly Color Gold = new Color(1f, 0.85f, 0.29f);
    private static readonly Color Cream = new Color(1f, 0.91f, 0.56f);

    public void Init(RectTransform root, RectTransform plaque, RectTransform button, RectTransform hint, TMP_FontAsset font)
    {
        this.root = root;
        this.plaque = plaque;
        this.button = button;
        this.hint = hint;
        this.font = font;
        BuildPlaque();
        BuildButton();
        hintText = Text(hint, "PICK A SPOT!", Cream, TextAlignmentOptions.Center);
        ShowState();
    }

    private void Awake() => Current = this;

    private void Start()
    {
        board = FindFirstObjectByType<GridBoard>();
        placer = FindFirstObjectByType<GridPlacer>();
        if (placer != null) placer.OnLinesCleared += HandleLinesCleared;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent += HandleRestart;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (placer != null) placer.OnLinesCleared -= HandleLinesCleared;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent -= HandleRestart;
    }

    // ---- the plaque: ORC and three A slots ----

    private void BuildPlaque()
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        var bg = plaque.GetComponent<Image>();
        if (bg != null) bg.type = Image.Type.Sliced;

        RectTransform orc = Child(plaque, "ORC", 0.04f, 0.1f, 0.46f, 0.9f);
        Text(orc, "ORC", Gold, TextAlignmentOptions.Center);
        for (int i = 0; i < slots.Length; i++)
        {
            float x0 = 0.47f + i * 0.165f;
            RectTransform slot = Child(plaque, "A" + (i + 1), x0, 0.12f, x0 + 0.15f, 0.88f);
            slots[i] = slot.gameObject.AddComponent<Image>();
            slots[i].raycastTarget = false;
            slotA[i] = Text(slot, "A", new Color(0.56f, 0.82f, 1f, 0.4f), TextAlignmentOptions.Center);
        }
    }

    private void BuildButton()
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        buttonImage = button.GetComponent<Image>();
        buttonImage.type = Image.Type.Sliced;
        buttonImage.raycastTarget = true;
        var b = button.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(Tap);

        if (decor != null && decor.orcaButtonIcon != null)
        {
            RectTransform icon = Child(button, "Icon", 0.01f, 0.05f, 0.36f, 1.25f);   // her head pokes out over the top
            var img = icon.gameObject.AddComponent<Image>();
            img.sprite = decor.orcaButtonIcon;
            img.preserveAspect = true;
            img.raycastTarget = false;
        }
        RectTransform label = Child(button, "Label", 0.36f, 0.15f, 0.96f, 0.85f);
        buttonLabel = Text(label, "ORCA!", Color.white, TextAlignmentOptions.Center);
    }

    private static RectTransform Child(RectTransform parent, string name, float x0, float y0, float x1, float y1)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    private TextMeshProUGUI Text(RectTransform parent, string s, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = s;
        t.color = color;
        t.alignment = align;
        t.enableAutoSizing = true;
        t.fontSizeMin = 4f;
        t.fontSizeMax = 200f;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.outlineWidth = 0.2f;
        t.outlineColor = new Color32(18, 6, 10, 255);
        return t;
    }

    // The 9-slice boxes keep their corners at game-pixel size whatever the canvas size.
    private void FitSlices()
    {
        if (root == null || Mathf.Approximately(root.rect.width, slicedFor)) return;
        slicedFor = root.rect.width;
        float k = root.rect.width / 195f;   // canvas units per game pixel
        var bg = plaque.GetComponent<Image>();
        if (bg != null) bg.pixelsPerUnitMultiplier = 1f / k;               // hud box: 2 png px a game px
        if (buttonImage != null) buttonImage.pixelsPerUnitMultiplier = 1.27f / k;   // button: 66 png px for 26
    }

    private void ShowState()
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        plaque.gameObject.SetActive(!Used && !Ready && Collected > 0);
        for (int i = 0; i < slots.Length; i++)
        {
            bool got = i < Collected;
            Sprite[] frames = decor != null ? decor.SpecialFrames(BlockArmadaOrcaRules.Letter(i)) : null;
            slots[i].sprite = got && frames != null && frames.Length > 0 ? frames[0] : null;
            slots[i].color = got ? Color.white : new Color(0.04f, 0.16f, 0.32f, 1f);
            slotA[i].enabled = !got;
        }
        button.gameObject.SetActive(Ready || aiming);
        if (decor != null) buttonImage.sprite = aiming ? decor.buttonSlate : decor.buttonRed;
        buttonLabel.text = aiming ? "CANCEL" : "ORCA!";
        hint.gameObject.SetActive(aiming);
    }

    // ---- the letters ----

    private void HandleLinesCleared(LineClearResult result)
    {
        if (result.LettersFired <= 0 || Used || Ready) return;
        Collected = Mathf.Min(BlockArmadaOrcaRules.Letters, Collected + result.LettersFired);
        BlockArmadaSound.Play("letter" + (Collected - 1));
        ShowState();
        RectTransform slot = (RectTransform)slots[Collected - 1].transform;
        slot.DOKill(true);
        slot.DOPunchScale(Vector3.one * 0.5f, 0.3f, 6, 0.5f);
        if (Collected >= BlockArmadaOrcaRules.Letters)
            DOVirtual.DelayedCall(0.3f, Arrive).SetLink(gameObject);
    }

    // She bursts out of the water: the plaque turns into a big red button.
    private void Arrive()
    {
        if (Used || Ready) return;
        Ready = true;
        ShowState();
        button.localScale = Vector3.zero;
        button.DOKill();
        button.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetLink(button.gameObject);
        if (!BlockArmadaAlerts.Raise(BlockArmadaAlertRules.Kind.Orca))
            BlockArmadaFx.Banner(root, font, "ORCA IS HERE!", new Color(1f, 0.42f, 0.42f));
        BlockArmadaTutorial.Teach(BlockArmadaTutorialRules.Orca);
        BlockArmadaSound.Play("orcaArrive");
    }

    private void Update()
    {
        FitSlices();
        if (Ready && !aiming && button.gameObject.activeSelf)
        {
            // The ready button bobs and pulses so it cannot be missed.
            float s = 1f + 0.05f * Mathf.Sin(Time.time * 6f);
            if (!DOTween.IsTweening(button)) button.localScale = Vector3.one * s;
        }
        if (aiming) UpdateAim();
    }

    // ---- aiming ----

    private void Tap()
    {
        if (striking) return;
        if (aiming) { StopAiming(); BlockArmadaSound.Play("orcaCancel"); return; }
        if (!Ready || BlockArmadaFx.PopupShowing()) return;
        aiming = true;
        pressing = false;
        BlockArmadaSound.Play("orcaAim");
        aimCell = null;
        ShapeDragHandler.InputBlocked = true;   // a press on the board now aims, not drags
        button.localScale = Vector3.one;
        ShowState();
    }

    private void StopAiming()
    {
        aiming = false;
        pressing = false;
        aimCell = null;
        ShowCross(null);
        ShapeDragHandler.InputBlocked = false;
        ShowState();
    }

    private Vector2Int? CellUnderPointer()
    {
        Camera cam = Camera.main;
        if (cam == null || board == null) return null;
        Vector3 w = cam.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, Mathf.Abs(cam.transform.position.z)));
        Vector2Int c = board.WorldToGrid((Vector2)w);
        return c.x >= 0 && c.y >= 0 && c.x < board.Columns && c.y < board.Rows ? c : (Vector2Int?)null;
    }

    private void UpdateAim()
    {
        if (BlockArmadaFx.PopupShowing()) { StopAiming(); return; }
        hintText.text = aimCell.HasValue && pressing ? "RELEASE TO PUNCH!" : "PICK A SPOT!";
        hintText.enabled = Mathf.FloorToInt(Time.unscaledTime * 3f) % 3 != 0;

        if (Input.GetMouseButtonDown(0))
            pressing = CellUnderPointer().HasValue;
        if (pressing && Input.GetMouseButton(0))
        {
            Vector2Int? c = CellUnderPointer();
            if (c != aimCell) { aimCell = c; ShowCross(c); }
        }
        if (pressing && Input.GetMouseButtonUp(0))
        {
            pressing = false;
            if (aimCell.HasValue) Launch(aimCell.Value);
        }
    }

    // The two rows and two columns she will smash light up; their crossing glows gold.
    private void ShowCross(Vector2Int? cell)
    {
        foreach (SpriteRenderer m in marks) m.enabled = false;
        if (!cell.HasValue || board == null) return;
        if (square == null)
            square = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        bool[,] cross = BlockArmadaOrcaRules.Cross(cell.Value.x, cell.Value.y, board.Columns, board.Rows);
        int x0 = Mathf.Min(cell.Value.x, board.Columns - 2), y0 = Mathf.Min(cell.Value.y, board.Rows - 2);
        int n = 0;
        for (int x = 0; x < board.Columns; x++)
            for (int y = 0; y < board.Rows; y++)
            {
                if (!cross[x, y]) continue;
                if (n >= marks.Count)
                {
                    var go = new GameObject("BA_OrcaAim");
                    go.transform.SetParent(transform, false);
                    var sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = square;
                    sr.sortingOrder = 16;
                    marks.Add(sr);
                }
                SpriteRenderer mark = marks[n++];
                bool core = (x == x0 || x == x0 + 1) && (y == y0 || y == y0 + 1);
                mark.transform.position = board.GridToWorld(new Vector2Int(x, y));
                mark.transform.localScale = Vector3.one * board.cellSize * 0.92f;
                mark.color = core ? new Color(1f, 0.85f, 0.29f, 0.6f) : new Color(0.88f, 0.21f, 0.29f, 0.45f);
                mark.enabled = true;
            }
        SoundManager.instance?.PlayButtonClick();
    }

    // ---- the strike ----

    private void Launch(Vector2Int cell)
    {
        aiming = false;
        striking = true;
        Ready = false;
        Used = true;
        ShowState();   // the button goes; input stays blocked until she has struck

        bool[,] cross = BlockArmadaOrcaRules.Cross(cell.x, cell.y, board.Columns, board.Rows);
        int x0 = Mathf.Min(cell.x, board.Columns - 2), y0 = Mathf.Min(cell.y, board.Rows - 2);
        Vector3 a = board.GridToWorld(new Vector2Int(x0, y0)), b = board.GridToWorld(new Vector2Int(x0 + 1, y0 + 1));
        Vector3 target = (a + b) * 0.5f;

        BlockArmadaFx.Banner(root, font, "ORCAAA!", Gold);

        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        SpriteRenderer orca = null;
        if (decor != null && decor.orcaBig != null)
        {
            var go = new GameObject("BA_OrcaStrike");
            orca = go.AddComponent<SpriteRenderer>();
            orca.sprite = decor.orcaBig;
            orca.sortingOrder = 30;
            float size = board.cellSize * 3.2f / Mathf.Max(0.0001f, orca.sprite.bounds.size.x);
            go.transform.localScale = Vector3.one * size;
            Camera cam = Camera.main;
            float top = cam != null ? cam.ViewportToWorldPoint(new Vector3(0.5f, 1.15f, Mathf.Abs(cam.transform.position.z))).y : target.y + 10f;
            go.transform.position = new Vector3(target.x, top, 0f);
        }

        var seq = DOTween.Sequence();
        seq.AppendInterval(0.7f);
        if (orca != null) seq.Append(orca.transform.DOMove(target, 0.3f).SetEase(Ease.InQuad));
        seq.AppendCallback(() => Impact(cross, target));
        if (orca != null)
        {
            seq.Append(orca.transform.DOPunchScale(orca.transform.localScale * 0.2f, 0.25f, 6, 0.5f));
            seq.Append(orca.DOFade(0f, 0.35f));
            seq.Join(orca.transform.DOMoveY(target.y + board.cellSize * 2f, 0.35f));
        }
        seq.OnComplete(() =>
        {
            if (orca != null) Destroy(orca.gameObject);
            striking = false;
            ShapeDragHandler.InputBlocked = false;
        });
        seq.SetLink(gameObject);
    }

    private void Impact(bool[,] cross, Vector3 at)
    {
        ShowCross(null);
        LineClearResult result = board.Strike(cross);
        BlockArmadaEndScreen.Strike(result);
        int points = BlockArmadaOrcaRules.StrikePoints(result.CellsCleared, result.StarsFired);
        ScoreManager.instance?.AddScore(points);
        BlockArmadaFx.Say(root, font, "+" + points, Gold, at);

        board.transform.DOKill(true);
        board.transform.DOShakePosition(0.45f, 0.3f, 28);
        SoundManager.instance?.PlayLineClear();
        BlockArmadaSound.Play("orcaStrike");

        // She fills the clock, sends the pirates away, and a chest she hits still opens the box.
        if (BlockArmadaTimer.Current != null) BlockArmadaTimer.Current.Refill();
        FindFirstObjectByType<BlockArmadaEnemies>()?.ScareAway();
        if (BlockArmadaHold.Current != null) BlockArmadaHold.Current.Cleared(result);
    }

    private void HandleRestart(LevelData _)
    {
        if (aiming || striking) ShapeDragHandler.InputBlocked = false;
        aiming = striking = pressing = false;
        aimCell = null;
        ShowCross(null);
        Collected = 0;
        Ready = Used = false;
        ShowState();
    }
}
