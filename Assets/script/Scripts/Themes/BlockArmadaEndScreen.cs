using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Block Armada's pause screen and end screen in Pirate mode. The gear opens the pause screen: RESUME, RESTART, home, and the music and
// vibration switches. In the plain Classic and in Adventure only the gear panel is used (settingsOnly):
// the same look, titled SETTINGS, with the music and vibration switches and RESUME; no end screen. When the run ends (after the revive offer, as before), the end screen
// counts up the run: why it ended (BOARD FULL or SHIP SUNK), lines, best combo, powers used,
// shots blocked, the score, the coins and the best. The pirates wait while either
// is up. Built by BlockArmadaHud. See BlockArmadaEndRules.
public class BlockArmadaEndScreen : MonoBehaviour
{
    public static BlockArmadaEndScreen Current { get; private set; }

    /// <summary>The pause screen or the end screen is up.</summary>
    public static bool Showing => Current != null && Current.screen != null;

    private const float VeilAlpha = .62f, SinksForMs = 1300f;
    // The end panel: its middle over the screen's, its rims, and its icons, in game px.
    private const float PanelY = -12f, Rim = 4f, IconSize = 9f;
    private const int TitleCell = 3;                 // half game px to a cell of PAUSED's letters

    private static readonly Color Gold = new Color(1f, 0.85f, 0.29f);
    private static readonly Color Ink = new Color32(6, 20, 42, 255);

    private RectTransform root;
    private TMP_FontAsset font;
    private GridPlacer placer;
    private readonly BlockArmadaEndRules.RunStats stats = new BlockArmadaEndRules.RunStats();
    private BlockArmadaEndRules.Reason reason;
    private int bestBefore, coinsBefore;

    private RectTransform screen;
    private bool settingsOnly;      // the plain Classic and Adventure: just the settings panel
    private bool blockedInput;
    private bool acting;            // a button was pressed and is about to act
    private float k;

    // The end screen as it counts up.
    private bool sinking, ending;                    // before the panel comes, and with it
    private float openedAt;
    private Action playAgain;
    private OnPanel numbers;
    private BlockArmadaPixelLayer party;
    private readonly List<BlockArmadaEndArt.Paper> confetti = new List<BlockArmadaEndArt.Paper>();
    private Image[] rowIcons;
    private Image reasonIcon;
    private RectTransform buttons;
    private int[] rowTargets;
    private int scoreTarget, coinsTarget, bestShown, rowsRung;
    private bool newBest, scoreRung, bestRung;
    private BlockArmadaStones stones;

    // What moves on the pause screen.
    private Image veil;
    private Image[] title;
    private Vector2[] titleAt;                       // game px from the panel's middle, y up
    private readonly List<Rising> rising = new List<Rising>();

    public void Init(RectTransform root, TMP_FontAsset font, bool settingsOnly = false)
    {
        this.root = root;
        this.font = font;
        this.settingsOnly = settingsOnly;
    }

    private void Awake() => Current = this;

    private void Start()
    {
        if (settingsOnly) return;
        placer = FindFirstObjectByType<GridPlacer>();
        if (placer != null)
        {
            placer.OnLinesCleared += HandleLinesCleared;
            placer.OnNoLinesCleared += HandleNoLines;
        }
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent += HandleRestart;
        BeginRun();
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (placer != null)
        {
            placer.OnLinesCleared -= HandleLinesCleared;
            placer.OnNoLinesCleared -= HandleNoLines;
        }
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent -= HandleRestart;
        if (blockedInput) ShapeDragHandler.InputBlocked = false;
    }

    private void BeginRun()
    {
        stats.Reset();
        reason = BlockArmadaEndRules.Reason.BoardFull;
        // The saved best (ScoreManager may not have read it yet when the scene has just loaded).
        bestBefore = ScoreManager.instance != null ? Mathf.Max(ScoreManager.instance.MaxScore, ScoreManager.instance.GetUserHighScore()) : 0;
        coinsBefore = PlayerManeger.instance != null ? PlayerManeger.instance.GetCoins() : 0;
    }

    // ---- a game left in the middle (SavedGameKeeper) ----

    public void Save(SavedGame game)
    {
        stats.Save(game.armada);
        game.coinsEarned = PlayerManeger.instance != null ? Mathf.Max(0, PlayerManeger.instance.GetCoins() - coinsBefore) : 0;
    }

    public void Restore(SavedGame game)
    {
        stats.Restore(game.armada);
        bestBefore = game.bestToBeat;
        coinsBefore -= game.coinsEarned;        // the end screen counts them too
    }

    private void HandleRestart(LevelData _)
    {
        Close();
        BeginRun();
    }

    private void HandleLinesCleared(LineClearResult result) => stats.Cleared(result.LinesCleared, result.PowersFired);
    private void HandleNoLines() => stats.Missed();

    // ---- called by the rest of the game ----

    /// <summary>Our ship sank, and the end screen will say so, or a revive raised it again.</summary>
    public static void MarkSunk(bool sunk)
    {
        if (Current != null) Current.reason = sunk ? BlockArmadaEndRules.Reason.ShipSunk : BlockArmadaEndRules.Reason.BoardFull;
    }

    /// <summary>The orca struck.</summary>
    public static void Strike(LineClearResult result)
    {
        if (Current != null) Current.stats.Strike(result.PowersFired);
    }

    /// <summary>A cannon shot landed on a covered cell.</summary>
    public static void ShotBlocked()
    {
        if (Current != null) Current.stats.ShotBlocked();
    }

    /// <summary>Shows the pause screen. False when Block Armada's screens are off (the old settings panel opens).</summary>
    public static bool OpenPause()
    {
        if (Current == null || Current.root == null) return false;
        if (Current.screen == null)
        {
            if (Current.settingsOnly) Current.BuildSettings();
            else Current.BuildPause();
        }
        return true;
    }

    /// <summary>Shows the end screen; <paramref name="playAgain"/> runs on PLAY AGAIN. False when it is off.</summary>
    public static bool ShowEnd(Action playAgain)
    {
        if (Current == null || Current.root == null || Current.settingsOnly) return false;
        Current.Close();
        Current.BuildEnd(playAgain);
        return true;
    }

    // ---- shared pieces ----

    private RectTransform Open(string name, bool veiled = true)
    {
        k = root.rect.width / 195f;
        screen = New(name, root);
        screen.anchorMin = Vector2.zero;
        screen.anchorMax = Vector2.one;
        screen.offsetMin = screen.offsetMax = Vector2.zero;
        screen.SetAsLastSibling();
        openedAt = Time.unscaledTime;
        // The veil is larger than the screen, which shakes with it.
        veil = Picture(screen, "Veil", null, 0f, 0f, 235f, root.rect.height / k + 40f);
        veil.enabled = true;
        veil.color = new Color32(2, 18, 38, 0);
        var catcher = screen.gameObject.AddComponent<Image>();
        catcher.color = Color.clear;
        if (veiled) veil.DOFade(VeilAlpha, 0.18f).SetUpdate(true).SetLink(veil.gameObject);
        if (!ShapeDragHandler.InputBlocked)
        {
            ShapeDragHandler.InputBlocked = true;
            blockedInput = true;
        }
        return screen;
    }

    private void Close()
    {
        CloseScreen();
        // The board and our ship are as they were.
        if (stones != null) stones.Clear();
        stones = null;
        if (BlockArmadaShips.Current != null) BlockArmadaShips.Current.Sink(false);
    }

    private void CloseScreen()
    {
        if (screen != null) Destroy(screen.gameObject);
        screen = null;
        ending = sinking = false;
        rowsRung = 0;
        title = null;
        rising.Clear();
        if (blockedInput)
        {
            ShapeDragHandler.InputBlocked = false;
            blockedInput = false;
        }
    }

    private static RectTransform New(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    // A child centred at (x, y) game px from its parent's centre (y up), w x h game px.
    private RectTransform Place(RectTransform parent, string name, float x, float y, float w, float h)
    {
        RectTransform rt = New(name, parent);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h) * k;
        rt.anchoredPosition = new Vector2(x, y) * k;
        return rt;
    }

    private Image Picture(RectTransform parent, string name, Sprite sprite, float x, float y, float w, float h)
    {
        var img = Place(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        img.enabled = sprite != null;
        return img;
    }

    // A 9-slice button art at its 2x scale: the border shows 5 game px wide.
    private void Slice(Image img)
    {
        if (img.sprite == null) return;
        img.type = Image.Type.Sliced;
        Canvas c = img.canvas;
        float refPpu = c != null ? c.referencePixelsPerUnit : 100f;
        img.pixelsPerUnitMultiplier = 2f * refPpu / (img.sprite.pixelsPerUnit * Mathf.Max(0.0001f, k));
    }

    private TextMeshProUGUI Text(RectTransform parent, string name, string s, float x, float y, float w, float h,
        Color color, TextAlignmentOptions align = TextAlignmentOptions.Center, float outline = 0.25f)
    {
        var t = Place(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = s;
        t.color = color;
        t.alignment = align;
        t.enableAutoSizing = true;
        t.fontSizeMin = 4f;
        t.fontSizeMax = 300f;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.outlineWidth = outline;
        t.outlineColor = Ink;
        return t;
    }

    private Button ButtonArt(RectTransform parent, string name, Sprite sprite, float x, float y, float w, float h, Action onTap, float risesAt = float.NegativeInfinity)
    {
        Image img = Picture(parent, name, sprite, x, y, w, h);
        img.raycastTarget = true;
        img.preserveAspect = true;
        var b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        rising.Add(new Rising { rt = img.rectTransform, home = new Vector2(x, y), at = risesAt, press = img.gameObject.AddComponent<BlockArmadaPress>() });
        b.onClick.AddListener(() =>
        {
            if (acting) return;
            acting = true;
            BlockArmadaSound.Play("press");
            DOVirtual.DelayedCall(BlockArmadaPress.ActsAfter, () =>
            {
                acting = false;
                onTap();
            }).SetUpdate(true).SetLink(img.gameObject).OnKill(() => acting = false);
        });
        return b;
    }

    private static void GoHome()
    {
        ShapeDragHandler.InputBlocked = false;
        SavedGameKeeper.Leave();
        BlockArmadaWipe.Load("menu", after: 0f);
    }

    // ---- the pause screen ----

    private void BuildPause()
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        refreshToggles = null;
        RectTransform s = Open("BA_Pause");
        BlockArmadaSound.Play("pause");
        RectTransform panel = Place(s, "Panel", 0f, 0f, 143f, 146f);
        var panelImg = panel.gameObject.AddComponent<Image>();
        panelImg.sprite = decor != null ? decor.panelPause : null;
        panelImg.raycastTarget = false;
        // It drops in from a little higher.
        panel.anchoredPosition = new Vector2(0f, 30f * k);
        panel.DOAnchorPos(Vector2.zero, 0.36f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(panel.gameObject);
        var group = panel.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.DOFade(1f, 0.12f).SetUpdate(true).SetLink(panel.gameObject);

        BuildTitle(panel, "PAUSED", 83f);

        // The score so far.
        Image card = Picture(panel, "ScoreCard", decor != null ? decor.cardScore : null, 0f, 42f, 111f, 22f);
        Picture((RectTransform)card.transform, "Star", decor != null ? decor.starIcon : null, -40f, 0f, 15f, 15f).preserveAspect = true;
        int score = ScoreManager.instance != null ? ScoreManager.instance.Score : 0;
        Text((RectTransform)card.transform, "Score", score.ToString("N0"), 8f, 0f, 80f, 15f, Color.white);

        ButtonArt(panel, "Resume", decor != null ? decor.buttonResume : null, 0f, 14f, 115f, 31f, Close, 80f);
        ButtonArt(panel, "Restart", decor != null ? decor.buttonRestart : null, -14f, -18f, 87f, 29f, () =>
        {
            Close();
            GameManager.instance?.InvokeOnLevelRestartedEvent();
        }, 150f);
        ButtonArt(panel, "Home", decor != null ? decor.homeButton : null, 44f, -18f, 26f, 29f, GoHome, 190f);

        // All sound, and under it music and vibration.
        SoundToggle(panel, decor, -42f, 116f, 15f);
        MusicToggle(panel, decor, -30f, -58.5f, 56f, 15f);
        Toggle(panel, decor, 30f, "VIBRATE", () => SettingsManager.instance != null && SettingsManager.instance.VibrationEnabled,
            on => SettingsManager.instance?.SetVibrationEnabled(on), -58.5f, 56f, 15f);
    }

    /// <summary>Silences the whole game, whatever the music button says.</summary>
    private void SoundToggle(RectTransform panel, BlockArmadaDecor decor, float y, float w, float h) =>
        Toggle(panel, decor, 0f, "SOUND", () => SettingsManager.instance != null && SettingsManager.instance.SoundEnabled,
            on => SettingsManager.instance?.SetSoundEnabled(on), y, w, h);

    // While all sound is off the music shows as off too; turning it on brings the sound back.
    private void MusicToggle(RectTransform panel, BlockArmadaDecor decor, float x, float y, float w, float h) =>
        Toggle(panel, decor, x, "MUSIC", () => SettingsManager.instance != null && SettingsManager.instance.SoundEnabled && SettingsManager.instance.MusicEnabled,
            on =>
            {
                if (on) SettingsManager.instance?.SetSoundEnabled(true);
                SettingsManager.instance?.SetMusicEnabled(on);
            }, y, w, h);

    // ---- the settings panel (plain Classic and Adventure) ----

    private void BuildSettings()
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        refreshToggles = null;
        RectTransform s = Open("BA_Settings");
        BlockArmadaSound.Play("pause");

        // A tap outside the panel closes it, like RESUME.
        var outside = s.gameObject.AddComponent<Button>();
        outside.transition = Selectable.Transition.None;
        outside.onClick.AddListener(Close);

        RectTransform panel = Place(s, "Panel", 0f, 0f, 143f, 146f);
        var panelImg = panel.gameObject.AddComponent<Image>();
        panelImg.sprite = decor != null ? decor.panelPause : null;
        panelImg.raycastTarget = true;          // taps on the panel itself must not reach the veil behind it
        panel.localScale = Vector3.one * 0.85f;
        panel.DOScale(1f, 0.36f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(panel.gameObject);

        Text(panel, "Title", "SETTINGS", 0f, 76f, 120f, 24f, Gold, TextAlignmentOptions.Center, 0.3f);

        SoundToggle(panel, decor, 47f, 115f, 23f);
        MusicToggle(panel, decor, 0f, 21.5f, 115f, 23f);
        Toggle(panel, decor, 0f, "VIBRATION", () => SettingsManager.instance != null && SettingsManager.instance.VibrationEnabled,
            on => SettingsManager.instance?.SetVibrationEnabled(on), -4f, 115f, 23f);
        ButtonArt(panel, "Resume", decor != null ? decor.buttonResume : null, 0f, -37f, 115f, 31f, Close);
    }

    private Action refreshToggles;                         // shows every toggle of the open panel as it is now

    private void Toggle(RectTransform panel, BlockArmadaDecor decor, float x, string label, Func<bool> get, Action<bool> set,
        float y, float w, float h)
    {
        Image img = Picture(panel, label, null, x, y, w, h);
        img.raycastTarget = true;
        img.enabled = true;
        TextMeshProUGUI t = Text((RectTransform)img.transform, "Label", "", 0f, 0.5f, w - 10f, h * 0.53f, Color.white, TextAlignmentOptions.Center, 0.2f);
        void Show()
        {
            bool on = get();
            img.sprite = decor == null ? null : on ? decor.buttonGreen : decor.buttonSlate;
            img.color = img.sprite != null ? Color.white : (on ? new Color(0.25f, 0.82f, 0.47f) : new Color(0.4f, 0.45f, 0.55f));
            Slice(img);
            t.text = label + (on ? " ON" : " OFF");
        }
        Show();
        refreshToggles += Show;
        var b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(() =>
        {
            set(!get());
            refreshToggles?.Invoke();                    // one can change what another shows
            BlockArmadaSound.Play("press");
        });
    }

    // ---- the end screen ----

    // First our ship goes down and the gems turn to stone; then the panel drops in.
    private void BuildEnd(Action onPlayAgain)
    {
        playAgain = onPlayAgain;
        Open("BA_End", veiled: false);
        openedAt = Time.unscaledTime;
        sinking = true;
        if (BlockArmadaShips.Current != null) BlockArmadaShips.Current.Sink(true);
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        stones = BlockArmadaStones.Turn(FindFirstObjectByType<GridBoard>(), decor != null ? decor.gemStone : null);
        if (BlockArmadaStage.Current != null) BlockArmadaStage.Current.Shake(3f);
    }

    private void BuildPanel()
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        sinking = false;
        ending = true;
        openedAt = Time.unscaledTime;
        veil.DOFade(VeilAlpha, .26f).SetUpdate(true).SetLink(veil.gameObject);

        scoreTarget = ScoreManager.instance != null ? ScoreManager.instance.Score : 0;
        coinsTarget = Mathf.Max(0, (PlayerManeger.instance != null ? PlayerManeger.instance.GetCoins() : 0) - coinsBefore);
        newBest = BlockArmadaEndRules.IsNewBest(scoreTarget, bestBefore);
        bestShown = ScoreManager.instance != null ? ScoreManager.instance.MaxScore : bestBefore;
        rowTargets = new[] { stats.Lines, stats.BestCombo, stats.Powers, stats.Blocked };
        scoreRung = bestRung = false;
        confetti.Clear();

        // A tap on the veil before the buttons come skips the counting.
        var skip = screen.gameObject.AddComponent<Button>();
        skip.transition = Selectable.Transition.None;
        skip.onClick.AddListener(() => { if (Age < BlockArmadaEndArt.ButtonsAt) openedAt = Time.unscaledTime - BlockArmadaEndArt.ButtonsAt / 1000f; });

        // The panel, 175 x 230 game px with its rims, dropping in from above.
        RectTransform panel = Place(screen, "Panel", 0f, PanelY, BlockArmadaEndArt.Width + 2f * Rim, BlockArmadaEndArt.Height + 2f * Rim);
        var panelImg = panel.gameObject.AddComponent<Image>();
        panelImg.sprite = decor != null ? decor.panelEnd : null;
        panelImg.raycastTarget = false;
        Vector2 home = panel.anchoredPosition;
        panel.anchoredPosition = home + new Vector2(0f, root.rect.height * 0.5f + 140f * k);
        panel.DOAnchorPos(home, 0.52f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(panel.gameObject);

        // SUNK! on the top edge.
        Image badge = Picture(panel, "Badge", decor != null ? decor.badgeSunk : null, 0f, 115f, 84f, 30f);
        badge.rectTransform.DOPunchScale(Vector3.one * 0.15f, 0.3f, 5, 0.5f).SetDelay(0.45f).SetUpdate(true).SetLink(badge.gameObject);

        // The card behind the four rows; what is on the panel is drawn on a layer over it, in px of the panel's body.
        Picture(panel, "Stats", decor != null ? decor.cardStats : null, 0f, 45f, 151f, 58f);
        numbers = new OnPanel(BlockArmadaPixelLayer.Create(panel, "Numbers", panel.sizeDelta / k).OnItsOwn());
        Sprite[] icons = decor == null ? new Sprite[4] : new[] { null, decor.iconCombo, decor.iconPower, decor.iconSkull };
        Color32[] tints = { Color.white, new Color32(255, 176, 90, 255), new Color32(255, 216, 74, 255), new Color32(226, 232, 244, 255) };
        rowIcons = new Image[4];
        for (int i = 1; i < rowIcons.Length; i++)
        {
            rowIcons[i] = Icon(panel, icons[i], tints[i]);
            rowIcons[i].enabled = false;
        }
        reasonIcon = reason == BlockArmadaEndRules.Reason.ShipSunk ? Icon(panel, decor != null ? decor.iconSkull : null, new Color32(255, 138, 138, 255)) : null;

        // PLAY AGAIN and home.
        buttons = Place(panel, "Buttons", 0f, -90f, 175f, 29f);
        ButtonArt(buttons, "PlayAgain", decor != null ? decor.buttonPlayAgain : null, -19f, 0f, 120f, 29f, () =>
        {
            Action a = playAgain;
            CloseScreen();                 // the wreck stays until the new run starts
            a?.Invoke();
        });
        ButtonArt(buttons, "Home", decor != null ? decor.buttonHomeEnd : null, 61f, 0f, 34f, 29f, GoHome);
        buttons.gameObject.SetActive(false);

        float high = BlockArmadaLayout.W * root.rect.height / Mathf.Max(1f, root.rect.width);
        party = BlockArmadaPixelLayer.Create(screen, "Confetti", new Vector2(BlockArmadaLayout.W, high)).OnItsOwn();
    }

    private Image Icon(RectTransform panel, Sprite sprite, Color32 tint)
    {
        Image icon = Picture(panel, "Icon", sprite, 0f, 0f, IconSize, IconSize);
        icon.preserveAspect = true;
        icon.color = tint;
        return icon;
    }

    // Puts a picture at a place on the panel's body, in game px from its top left.
    private void MoveOnPanel(Image image, Rect at) => image.rectTransform.anchoredPosition =
        new Vector2(at.center.x - BlockArmadaEndArt.Width * .5f, BlockArmadaEndArt.Height * .5f - at.center.y) * k;

    // The panel's layer, painted on from the top left of the panel's body, inside its rims.
    private class OnPanel : IBlockArmadaCanvas
    {
        public readonly BlockArmadaPixelLayer Layer;
        public OnPanel(BlockArmadaPixelLayer layer) => Layer = layer;
        public void Fill(float x, float y, float w, float h, Color32 color) => Layer.Fill(x + Rim, y + Rim, w, h, color);
    }

    // Since the panel came, in ms.
    private float Age => (Time.unscaledTime - openedAt) * 1000f;

    private void Update()
    {
        if (screen == null) return;
        MoveTitle();
        foreach (Rising r in rising) r.Move(k, Age);
        if (sinking && Age > SinksForMs) BuildPanel();
        if (!ending) return;
        float age = Age, now = Time.unscaledTime * 1000f;
        PlayStep(age);

        numbers.Layer.Begin();
        float iconX = BlockArmadaEndArt.Reason(numbers, BlockArmadaEndRules.ReasonText(reason), reasonIcon == null);
        if (reasonIcon != null) MoveOnPanel(reasonIcon, new Rect(iconX, 21f, 7f, 7f));
        for (int i = 0; i < rowTargets.Length; i++)
        {
            BlockArmadaEndArt.Row(numbers, i, rowTargets[i], age);
            if (rowIcons[i] == null) continue;
            rowIcons[i].enabled = age >= BlockArmadaEndArt.RowAt[i] && rowIcons[i].sprite != null;
            MoveOnPanel(rowIcons[i], BlockArmadaEndArt.RowIcon(i, age));
        }
        BlockArmadaEndArt.Score(numbers, scoreTarget, age, now);
        BlockArmadaEndArt.Coins(numbers, coinsTarget, age);
        BlockArmadaEndArt.Best(numbers, newBest, bestShown, age, now);
        numbers.Layer.End();

        party.Begin();
        float flash = age - BlockArmadaEndArt.BestAt;
        if (newBest && flash >= 0f && flash < 300f)
            party.Fill(0f, 0f, party.GameSize.x, party.GameSize.y, BlockArmadaPixelArt.Fade(BlockArmadaPixelArt.Hex(0xffe98f), .5f * (1f - flash / 300f)));
        BlockArmadaEndArt.Confetti(party, confetti, now, Mathf.Min(Time.unscaledDeltaTime, .05f) * 1000f);
        party.End();
    }

    // The sounds and what happens once at each step of the count.
    private void PlayStep(float age)
    {
        for (; rowsRung < BlockArmadaEndArt.RowAt.Length && age >= BlockArmadaEndArt.RowAt[rowsRung]; rowsRung++)
            BlockArmadaSound.Play("endRow" + rowsRung);
        float counting = age - BlockArmadaEndArt.ScoreAt;
        if (counting > 0f && counting < BlockArmadaEndArt.ScoreCounts && scoreTarget > 0) BlockArmadaSound.Play("countTick", 0.07f);
        if (!scoreRung && counting >= BlockArmadaEndArt.ScoreCounts)
        {
            scoreRung = true;
            BlockArmadaSound.Play("scoreDone");
            screen.DOShakeAnchorPos(.2f, 2f * k, 20).SetUpdate(true).SetLink(screen.gameObject);
        }
        if (age > BlockArmadaEndArt.CoinsAt && age < BlockArmadaEndArt.CoinsAt + BlockArmadaEndArt.CoinsCount && coinsTarget > 0) BlockArmadaSound.Play("coin", 0.09f);
        if (newBest && !bestRung && age >= BlockArmadaEndArt.BestAt)
        {
            bestRung = true;
            BlockArmadaSound.Play("newBest");
            // From just under the panel's top, as in the HTML game.
            BlockArmadaEndArt.Throw(confetti, new Vector2(BlockArmadaLayout.W * .5f, party.GameSize.y * .5f - PanelY - BlockArmadaEndArt.Height * .5f + 38f), 90);
        }
        if (age > BlockArmadaEndArt.ButtonsAt && !buttons.gameObject.activeSelf)
        {
            buttons.gameObject.SetActive(true);
            BlockArmadaSound.Play("buttons");
            Vector2 p = buttons.anchoredPosition;
            buttons.anchoredPosition = p - new Vector2(0f, 12f * k);
            buttons.DOAnchorPos(p, 0.32f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(buttons.gameObject);
        }
    }

    // ---- PAUSED in the title's letters ----

    // Each letter drops in on its own, and then the word rolls like a wave.
    private void BuildTitle(RectTransform panel, string word, float y)
    {
        title = new Image[word.Length];
        titleAt = new Vector2[word.Length];
        float x = -BlockArmadaLogo.Cells(word) * TitleCell * .25f;
        for (int i = 0; i < word.Length; i++)
        {
            Rect at = BlockArmadaLogo.Place(word[i], TitleCell, x, 0f);
            title[i] = Picture(panel, "Letter" + i, BlockArmadaLogo.Letter(word[i], BlockArmadaLogo.Paint.Gold, TitleCell), 0f, 0f, at.width, at.height);
            titleAt[i] = new Vector2(at.center.x, y - at.center.y);
            x += (BlockArmadaLogo.Cells(word[i]) + 1) * TitleCell * .5f;
        }
        MoveTitle();
    }

    private void MoveTitle()
    {
        if (title == null) return;
        for (int i = 0; i < title.Length; i++)
        {
            float age = Age - 60f - i * 45f;
            title[i].enabled = age > 0f;
            float wave = age > 420f ? Mathf.Round(Mathf.Sin(Time.unscaledTime * 1000f / 420f - i * .6f)) * .5f : 0f;
            float up = Mathf.Round(26f * (1f - BlockArmadaPixelArt.EaseBack(age / 300f)) * 2f) * .5f - wave;
            title[i].rectTransform.anchoredPosition = (titleAt[i] + new Vector2(0f, up)) * k;
        }
    }

    // A button that springs up into its place as its screen opens, and dips when it is pressed.
    private class Rising
    {
        public RectTransform rt;
        public Vector2 home;                  // game px
        public float at = float.NegativeInfinity;         // ms after the screen opened
        public BlockArmadaPress press;

        public void Move(float k, float age)
        {
            if (rt == null) return;
            float below = Mathf.Round((1f - BlockArmadaPixelArt.EaseBack((age - at) / 300f)) * 10f) + (press != null ? press.Dy : 0f);
            rt.anchoredPosition = (home - new Vector2(0f, below)) * k;
        }
    }
}
