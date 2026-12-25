using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Block Armada's orca in Classic: clear the three A tiles to
// spell ORCAAA and call her, once per game. Tap the ORCA! button, then pick a spot on the
// board: she smashes two rows and two columns there. The clock stands still while you aim.
// BlockArmadaHud places the plaque and the button; this fills them in.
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

    private RectTransform root, plaque, button;
    private TMP_FontAsset font;
    private Image buttonImage;
    private TextMeshProUGUI buttonLabel;
    private readonly Image[] slots = new Image[BlockArmadaOrcaRules.Letters];
    private readonly TextMeshProUGUI[] slotA = new TextMeshProUGUI[BlockArmadaOrcaRules.Letters];
    private float slicedFor = -1f;

    private GridBoard board;
    private GridPlacer placer;
    private bool aiming, striking, pressing;
    private bool struck;                     // this strike's blow has landed
    private Vector2Int? aimCell;
    private int landed;                      // letters that have flown to their place
    private int flying;
    private bool buttonUp;                   // she has leapt: her button is there
    private float aimedAt;                   // when the aim came to its cell, on the stage's clock
    private BlockArmadaStage.Act aim;
    private BlockArmadaPixelLayer glow;      // behind the button
    private GameObject scene;

    private static BlockArmadaStage Stage => BlockArmadaStage.Current;

    private const float DiveMs = 200f, HoldMs = 200f, BackMs = 560f, ButtonAfterMs = 700f;
    private static readonly Color Gold = new Color(1f, 0.85f, 0.29f);

    public void Init(RectTransform root, RectTransform plaque, RectTransform button, TMP_FontAsset font)
    {
        this.root = root;
        this.plaque = plaque;
        this.button = button;
        this.font = font;
        BuildPlaque();
        BuildButton();
        glow = BlockArmadaPixelLayer.Create(root, "BA_OrcaGlow", new Vector2(195f, 422f)).OnItsOwn();
        glow.transform.SetSiblingIndex(button.GetSiblingIndex());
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
        plaque.gameObject.SetActive(!Used && !buttonUp && Collected > 0);
        for (int i = 0; i < slots.Length; i++)
        {
            bool got = i < landed;
            Sprite[] frames = decor != null ? decor.SpecialFrames(BlockArmadaOrcaRules.Letter(i)) : null;
            slots[i].sprite = got && frames != null && frames.Length > 0 ? frames[0] : null;
            slots[i].color = got ? Color.white : new Color(0.04f, 0.16f, 0.32f, 1f);
            slotA[i].enabled = !got;
        }
        button.gameObject.SetActive((Ready && buttonUp) || aiming);
        if (decor != null) buttonImage.sprite = aiming ? decor.buttonSlate : decor.buttonRed;
        buttonLabel.text = aiming ? "CANCEL" : "ORCA!";
    }

    // ---- the letters ----

    private void HandleLinesCleared(LineClearResult result)
    {
        if (result.LettersFired <= 0 || Used || Ready) return;
        Collected = Mathf.Min(BlockArmadaOrcaRules.Letters, Collected + result.LettersFired);
        ShowState();
        if (Stage != null) return;                          // the letters fly there first
        while (landed < Collected) LetterLanded();
    }

    /// <summary>The slot the next letter flies to; null when she has been called already.</summary>
    public RectTransform NextSlot()
    {
        if (Used || Ready || landed + flying >= Collected) return null;
        return (RectTransform)slots[landed + flying++].transform;
    }

    /// <summary>A letter has flown to its slot. The third one calls her.</summary>
    public void LetterLanded()
    {
        if (Used || Ready || landed >= slots.Length) return;
        flying = Mathf.Max(0, flying - 1);
        landed++;
        BlockArmadaSound.Play("letter" + (landed - 1));
        ShowState();
        RectTransform slot = (RectTransform)slots[landed - 1].transform;
        slot.DOKill(true);
        slot.DOPunchScale(Vector3.one * 0.4f, 0.22f, 1, 0f);
        if (landed < slots.Length) return;
        if (Stage != null) Stage.After(260f, Arrive);
        else Arrive();
    }

    // She bursts out of the water, and then the plaque turns into a big red button.
    private void Arrive()
    {
        if (Used || Ready) return;
        Ready = true;
        BlockArmadaOrcaScene.Prepare();
        if (Stage != null)
        {
            BlockArmadaShips ships = BlockArmadaShips.Current;
            if (ships != null)
            {
                ships.OrcaComes();
                Vector2 at = Stage.FromScreen(ships.OrcaPlace);
                Stage.Burst(at, 30, new[] { 0xffffff, 0xbfeeff, 0x3fe0f5, 0x9fe0ff }, .05f, .17f, 1, 3, 800f, .16f);
                Stage.Ring(at, 40f, 0xffffff, 360f);
            }
            Flash(0xffffff, .5f, 240f);
            Stage.Shake(4f);
            Stage.After(ButtonAfterMs, ShowButton);
        }
        else ShowButton();
        if (!BlockArmadaAlerts.Raise(BlockArmadaAlertRules.Kind.Orca))
            BlockArmadaFx.Banner(root, font, "ORCA IS HERE!", new Color(1f, 0.42f, 0.42f));
        BlockArmadaTutorial.Demonstrate(BlockArmadaTutorialRules.OrcaDemo);      // comes once her button is up
        BlockArmadaSound.Play("orcaArrive");
    }

    private void ShowButton()
    {
        if (Used || !Ready) return;
        buttonUp = true;
        ShowState();
        button.localScale = Vector3.zero;
        button.DOKill();
        button.DOScale(1f, 0.32f).SetEase(Ease.OutBack).SetLink(button.gameObject);
    }

    // ---- a game left in the middle (SavedGameKeeper) ----

    // Left while she is on her way to strike: her call is not spent yet.
    public void Save(SavedPirateGame game)
    {
        game.orcaLetters = Collected;
        game.orcaUsed = Used && !(striking && !struck);
    }

    public void Restore(SavedPirateGame game)
    {
        Collected = landed = Mathf.Clamp(game.orcaLetters, 0, slots.Length);
        flying = 0;
        Used = game.orcaUsed;
        Ready = buttonUp = !Used && Collected >= slots.Length;
        ShowState();
        if (!Ready) return;
        BlockArmadaOrcaScene.Prepare();
        if (BlockArmadaShips.Current != null) BlockArmadaShips.Current.OrcaComes();
        BlockArmadaTutorial.Demonstrate(BlockArmadaTutorialRules.OrcaDemo);
    }

    // The gold light round the button while she waits to be called.
    private void DrawGlow()
    {
        if (glow == null) return;
        if (!Ready || !buttonUp || aiming || BlockArmadaFx.PopupShowing() || DOTween.IsTweening(button))
        {
            glow.Wipe();
            return;
        }
        glow.GameSize = new Vector2(195f, 195f * root.rect.height / Mathf.Max(1f, root.rect.width));
        Rect r = button.rect;
        Vector2 a = glow.ToGame(button.TransformPoint(new Vector3(r.xMin, r.yMax))), b = glow.ToGame(button.TransformPoint(new Vector3(r.xMax, r.yMin)));
        glow.Begin();
        BlockArmadaFxArt.ButtonGlow(glow, new Rect(a, b - a), Time.unscaledTime * 1000f);
        glow.End();
    }

    private static void Flash(int color, float alpha, float life)
    {
        if (BlockArmadaScreenShow.Current != null) BlockArmadaScreenShow.Current.Flash(BlockArmadaPixelArt.Hex(color), alpha, life);
    }

    private void Update()
    {
        FitSlices();
        DrawGlow();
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
        if (!Ready || !buttonUp || BlockArmadaFx.PopupShowing()) return;
        BlockArmadaTutorial.OrcaTapped();       // before the input is blocked: the demonstration gives it back
        aiming = true;
        pressing = false;
        BlockArmadaSound.Play("orcaAim");
        aimCell = null;
        ShapeDragHandler.InputBlocked = true;   // a press on the board now aims, not drags
        button.localScale = Vector3.one;
        ShowState();
        if (Stage != null) aim = Stage.Play(float.PositiveInfinity, (g, _) => DrawAim(g));
        BlockArmadaTutorial.AimStarted(board);
    }

    /// <summary>The player is picking a spot and has not pressed the board yet.</summary>
    public bool WaitsForSpot => aiming && !pressing;

    /// <summary>Her button is up and at rest, waiting to be tapped.</summary>
    public bool WaitsForTap => Ready && buttonUp && !aiming && !DOTween.IsTweening(button);

    public RectTransform ButtonRect => button;

    private void DropAim()
    {
        aim?.Stop();
        aim = null;
    }

    private void StopAiming()
    {
        aiming = false;
        pressing = false;
        aimCell = null;
        DropAim();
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
        if (Input.GetMouseButtonDown(0))
            pressing = CellUnderPointer().HasValue;
        if (pressing && Input.GetMouseButton(0))
        {
            Vector2Int? c = CellUnderPointer();
            if (c != aimCell) AimAt(c);
        }
        if (pressing && Input.GetMouseButtonUp(0))
        {
            pressing = false;
            if (aimCell.HasValue) Launch(aimCell.Value);
        }
    }

    private void AimAt(Vector2Int? cell)
    {
        aimCell = cell;
        if (Stage != null) aimedAt = Stage.Now;
        if (cell.HasValue) SoundManager.instance?.PlayButtonClick();
    }

    // The first column of the two she will smash, and the first row from the top.
    private Vector2Int CrossAt(Vector2Int cell) =>
        new Vector2Int(Mathf.Min(cell.x, board.Columns - 2), board.Rows - 2 - Mathf.Min(cell.y, board.Rows - 2));

    // The rest of the screen steps back, and what she will smash lights up.
    private void DrawAim(IBlockArmadaCanvas g)
    {
        Rect all = Stage.ScreenArea;
        float bottom = board.Rows * BlockArmadaPixelLayer.Cell + 6f;
        Color32 dim = BlockArmadaPixelArt.Fade(BlockArmadaPixelArt.Hex(0x021226), .4f);
        g.Fill(all.x, all.y, all.width, -6f - all.y, dim);
        g.Fill(all.x, bottom, all.width, all.yMax - bottom, dim);
        if (aimCell.HasValue)
        {
            Vector2Int at = CrossAt(aimCell.Value);
            BlockArmadaFxArt.Cross(g, at.x, at.y, board.Columns, board.Rows,
                (c, r) => board.IsOccupied(new Vector2Int(c, board.Rows - 1 - r)), Stage.Now - aimedAt, Stage.Now);
        }
        BlockArmadaPixelArt.Text(g, aimCell.HasValue ? "RELEASE TO PUNCH!" : "PICK A SPOT!", 88f, -14f + Mathf.FloorToInt(Stage.Now / 300f) % 2,
            1, BlockArmadaPixelArt.Hex(0xffe98f), BlockArmadaPixelArt.Hex(0x12060a));
    }

    // ---- the strike ----

    private void Launch(Vector2Int cell)
    {
        aiming = false;
        striking = true;
        struck = false;
        Ready = false;
        buttonUp = false;
        Used = true;
        DropAim();
        ShowState();   // the button goes; input stays blocked until she has struck
        if (BlockArmadaShips.Current != null) BlockArmadaShips.Current.OrcaGoes();

        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        scene = BlockArmadaOrcaScene.Play(root, decor != null ? decor.orcaFront : null, () => Dive(cell, decor));
    }

    // Out of the sky onto the crossing, a blow, and in a proud arc back to the sea.
    private void Dive(Vector2Int cell, BlockArmadaDecor decor)
    {
        scene = null;
        bool[,] cross = BlockArmadaOrcaRules.Cross(cell.x, cell.y, board.Columns, board.Rows);
        Vector2Int first = CrossAt(cell);
        if (Stage == null)
        {
            Impact(cross, first, Vector2.zero);
            Done();
            return;
        }
        var target = new Vector2(first.x + 1f, first.y + 1f) * BlockArmadaPixelLayer.Cell - new Vector2(.5f, .5f);
        float above = Mathf.Min(Stage.ScreenArea.y, target.y - 150f) - 60f;
        BlockArmadaShips ships = BlockArmadaShips.Current;
        Vector2 sea = ships != null ? Stage.FromScreen(ships.OrcaPlace) : new Vector2(13f, -66f), size = new Vector2(76f, 82f);
        BlockArmadaSound.Play("orcaDive");

        BlockArmadaStage.Picture far = null, near = null, big = null;
        BlockArmadaStage.Act act = Stage.Play(DiveMs, (g, age) =>
        {
            float e = age / DiveMs;
            e *= e;
            var at = new Vector2(Mathf.Round(target.x - 70f * (1f - e)), Mathf.Round(above + (target.y - 10f - above) * e));
            far.Place(at - new Vector2(22f, 44f), size.x, size.y, .25f);
            near.Place(at - new Vector2(11f, 22f), size.x, size.y, .5f);
            big.Place(at, size.x, size.y);
        }, () =>
        {
            Impact(cross, first, target);
            Land(decor, target, sea, size);
        });
        Sprite picture = decor != null ? decor.orcaBig : null;
        far = act.Show(picture, silhouette: true);
        near = act.Show(picture, silhouette: true);
        big = act.Show(picture);
    }

    private void Land(BlockArmadaDecor decor, Vector2 target, Vector2 sea, Vector2 size)
    {
        Stage.Play(320f, (g, age) => BlockArmadaFxArt.Blow(g, target, age));
        BlockArmadaStage.Picture big = null, white = null, swimming = null;
        BlockArmadaStage.Act hold = Stage.Play(HoldMs, (g, age) =>
        {
            float shiver = age < 80f ? Mathf.Round(Mathf.Sin(age / 10f) * 2f) : 0f;
            big.Place(target + new Vector2(shiver, -10f), size.x, size.y);
            if (age < 50f) white.Place(target - new Vector2(0f, 10f), size.x, size.y);
        }, () =>
        {
            Done();
            BlockArmadaStage.Act back = Stage.Play(BackMs, (g, age) =>
            {
                float t = age / BackMs;
                Vector2 at = Vector2.Lerp(target - new Vector2(0f, 10f), sea, t) - new Vector2(0f, Mathf.Sin(t * Mathf.PI) * 90f);
                swimming.Place(new Vector2(Mathf.Round(at.x), Mathf.Round(at.y)), -38f, 41f);
            }, () =>
            {
                Stage.Burst(sea, 14, new[] { 0xffffff, 0xbfeeff, 0x3fe0f5 }, .04f, .12f, 1, 2, 600f, .1f);
                if (BlockArmadaShips.Current != null) BlockArmadaShips.Current.OrcaWinks();
            });
            swimming = back.Show(decor != null ? decor.orcaSwim : null);
        });
        big = hold.Show(decor != null ? decor.orcaBig : null);
        white = hold.Show(decor != null ? decor.orcaBig : null, silhouette: true);
    }

    private void Done()
    {
        striking = false;
        ShapeDragHandler.InputBlocked = false;
    }

    private void Impact(bool[,] cross, Vector2Int first, Vector2 at)
    {
        struck = true;
        if (BlockArmadaClearFx.Current != null) BlockArmadaClearFx.Current.StrikeNext(first.x, first.y);
        LineClearResult result = board.Strike(cross);
        BlockArmadaEndScreen.Strike(result);
        int points = BlockArmadaOrcaRules.StrikePoints(result.CellsCleared, result.StarsFired);
        ScoreManager.instance?.AddScore(points);
        if (BlockArmadaScoreStars.Current != null) BlockArmadaScoreStars.Current.Strike(points, result.CellsCleared);

        SoundManager.instance?.PlayLineClear();
        BlockArmadaSound.Play("orcaStrike");
        if (Stage != null)
        {
            Flash(0xc41c34, .55f, 620f);
            Flash(0xffffff, .85f, 280f);
            Stage.Shake(7f);
            Stage.Ring(at, 80f, 0xffffff, 460f);
            Stage.Ring(at, 52f, 0xffd84a, 330f);
            Stage.Burst(at, 30, new[] { 0xffffff, 0xffd84a, 0xff7a28, 0xbfeeff }, .06f, .22f, 1, 3, 750f, .08f);
            Stage.Text("+" + points, at - new Vector2(0f, 7f), 16f, 0xffe98f, 0x4a2a08, 2, 1000f, HoldMs + 100f);
            Stage.After(250f, () =>
            {
                Vector2 hat = BlockArmadaTimeBar.PortholeOnBoard;
                Stage.Ring(hat, 40f, 0x8dffb0, 420f);
                Stage.Burst(hat, 16, new[] { 0xffffff, 0x8dffb0, 0xbfeeff }, .04f, .11f, 1, 2, 600f, .06f);
            });
        }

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
        DropAim();
        if (scene != null) Destroy(scene);
        scene = null;
        if (BlockArmadaShips.Current != null) BlockArmadaShips.Current.OrcaReset();
        Collected = landed = flying = 0;
        Ready = Used = buttonUp = false;
        ShowState();
    }
}
