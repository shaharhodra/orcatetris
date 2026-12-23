using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Block Armada's pause screen and end screen in Pirate mode. The gear opens the pause screen: RESUME, RESTART, home, and the music and
// vibration switches. In the plain Classic and in Adventure only the gear panel is used (settingsOnly):
// the same look, titled SETTINGS, with the music and vibration switches and RESUME; no end screen. When the run ends (after the revive offer, as before), the end screen
// counts up the run: why it ended (BOARD FULL or OUT OF TIME), lines, best combo, powers used,
// shots blocked, the score, the coins and the best. The clock and the pirates wait while either
// is up. Built by BlockArmadaHud. See BlockArmadaEndRules.
public class BlockArmadaEndScreen : MonoBehaviour
{
    public static BlockArmadaEndScreen Current { get; private set; }

    /// <summary>The pause screen or the end screen is up.</summary>
    public static bool Showing => Current != null && Current.screen != null;

    // When each part of the end screen comes, in seconds after it opens (as in Block Armada).
    private static readonly float[] RowAt = { 0.55f, 0.8f, 1.05f, 1.3f };
    private const float ScoreAt = 1.65f, ScoreFor = 0.9f, CoinsAt = 2.65f, CoinsFor = 0.5f, BestAt = 3.15f, ButtonsAt = 3.5f;

    private static readonly Color Gold = new Color(1f, 0.85f, 0.29f);
    private static readonly Color Ink = new Color32(6, 20, 42, 255);
    private static readonly Color Sky = new Color32(191, 233, 255, 255);

    private RectTransform root;
    private TMP_FontAsset font;
    private GridPlacer placer;
    private readonly BlockArmadaEndRules.RunStats stats = new BlockArmadaEndRules.RunStats();
    private BlockArmadaEndRules.Reason reason;
    private int bestBefore, coinsBefore;

    private RectTransform screen;
    private bool settingsOnly;      // the plain Classic and Adventure: just the settings panel
    private bool blockedInput;
    private float k;

    // The end screen as it counts up.
    private bool ending;
    private float openedAt;
    private Action playAgain;
    private TextMeshProUGUI[] rowValues;
    private RectTransform[] rows;
    private int[] rowTargets;
    private TextMeshProUGUI scoreValue, coinsValue;
    private RectTransform scoreCard, coinsTag, bestTag, buttons;
    private int scoreTarget, coinsTarget;
    private bool newBest;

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

    private void HandleRestart(LevelData _)
    {
        Close();
        BeginRun();
    }

    private void HandleLinesCleared(LineClearResult result) => stats.Cleared(result.LinesCleared, result.PowersFired);
    private void HandleNoLines() => stats.Missed();

    // ---- called by the rest of the game ----

    /// <summary>The clock ran out: the end screen says OUT OF TIME.</summary>
    public static void MarkOutOfTime()
    {
        if (Current != null) Current.reason = BlockArmadaEndRules.Reason.OutOfTime;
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

    private RectTransform Open(string name)
    {
        k = root.rect.width / 195f;
        screen = New(name, root);
        screen.anchorMin = Vector2.zero;
        screen.anchorMax = Vector2.one;
        screen.offsetMin = screen.offsetMax = Vector2.zero;
        screen.SetAsLastSibling();
        var veil = screen.gameObject.AddComponent<Image>();
        veil.color = new Color(0.01f, 0.07f, 0.15f, 0f);
        veil.raycastTarget = true;
        veil.DOFade(0.65f, 0.25f).SetUpdate(true).SetLink(screen.gameObject);
        if (!ShapeDragHandler.InputBlocked)
        {
            ShapeDragHandler.InputBlocked = true;
            blockedInput = true;
        }
        return screen;
    }

    private void Close()
    {
        if (screen != null) Destroy(screen.gameObject);
        screen = null;
        ending = false;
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

    private Button ButtonArt(RectTransform parent, string name, Sprite sprite, float x, float y, float w, float h, Action onTap)
    {
        Image img = Picture(parent, name, sprite, x, y, w, h);
        img.raycastTarget = true;
        img.preserveAspect = true;
        var b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(() =>
        {
            BlockArmadaSound.Play("press");
            img.rectTransform.DOKill(true);
            img.rectTransform.DOPunchScale(Vector3.one * -0.08f, 0.15f, 4, 0.5f).SetUpdate(true)
                .OnComplete(() => onTap());
        });
        return b;
    }

    private static void GoHome()
    {
        ShapeDragHandler.InputBlocked = false;
        SceneManager.LoadScene("menu");
    }

    // ---- the pause screen ----

    private void BuildPause()
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        RectTransform s = Open("BA_Pause");
        BlockArmadaSound.Play("pause");
        RectTransform panel = Place(s, "Panel", 0f, 0f, 143f, 146f);
        var panelImg = panel.gameObject.AddComponent<Image>();
        panelImg.sprite = decor != null ? decor.panelPause : null;
        panelImg.raycastTarget = false;
        panel.localScale = Vector3.one * 0.85f;
        panel.DOScale(1f, 0.36f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(panel.gameObject);

        Text(panel, "Title", "PAUSED", 0f, 76f, 120f, 24f, Gold, TextAlignmentOptions.Center, 0.3f);

        // The score so far.
        Image card = Picture(panel, "ScoreCard", decor != null ? decor.cardScore : null, 0f, 50f, 111f, 22f);
        Picture((RectTransform)card.transform, "Star", decor != null ? decor.starIcon : null, -40f, 0f, 15f, 15f).preserveAspect = true;
        int score = ScoreManager.instance != null ? ScoreManager.instance.Score : 0;
        Text((RectTransform)card.transform, "Score", score.ToString("N0"), 8f, 0f, 80f, 15f, Color.white);

        ButtonArt(panel, "Resume", decor != null ? decor.buttonResume : null, 0f, 17f, 115f, 31f, Close);
        ButtonArt(panel, "Restart", decor != null ? decor.buttonRestart : null, -14f, -17f, 87f, 29f, () =>
        {
            Close();
            GameManager.instance?.InvokeOnLevelRestartedEvent();
        });
        ButtonArt(panel, "Home", decor != null ? decor.homeButton : null, 44f, -17f, 26f, 29f, GoHome);

        // Music and vibration, which the old settings panel had.
        Toggle(panel, decor, -30f, "MUSIC", () => SettingsManager.instance != null && SettingsManager.instance.MusicEnabled,
            on => SettingsManager.instance?.SetMusicEnabled(on));
        Toggle(panel, decor, 30f, "VIBRATE", () => SettingsManager.instance != null && SettingsManager.instance.VibrationEnabled,
            on => SettingsManager.instance?.SetVibrationEnabled(on));
    }

    // ---- the settings panel (plain Classic and Adventure) ----

    private void BuildSettings()
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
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

        Toggle(panel, decor, 0f, "MUSIC", () => SettingsManager.instance != null && SettingsManager.instance.MusicEnabled,
            on => SettingsManager.instance?.SetMusicEnabled(on), 40f, 115f, 27f);
        Toggle(panel, decor, 0f, "VIBRATION", () => SettingsManager.instance != null && SettingsManager.instance.VibrationEnabled,
            on => SettingsManager.instance?.SetVibrationEnabled(on), 6f, 115f, 27f);
        ButtonArt(panel, "Resume", decor != null ? decor.buttonResume : null, 0f, -34f, 115f, 31f, Close);
    }

    private void Toggle(RectTransform panel, BlockArmadaDecor decor, float x, string label, Func<bool> get, Action<bool> set,
        float y = -50f, float w = 56f, float h = 17f)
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
        var b = img.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        b.onClick.AddListener(() =>
        {
            set(!get());
            Show();
            BlockArmadaSound.Play("press");
        });
    }

    // ---- the end screen ----

    private void BuildEnd(Action onPlayAgain)
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        playAgain = onPlayAgain;
        RectTransform s = Open("BA_End");
        ending = true;
        openedAt = Time.unscaledTime;

        int score = ScoreManager.instance != null ? ScoreManager.instance.Score : 0;
        scoreTarget = score;
        coinsTarget = Mathf.Max(0, (PlayerManeger.instance != null ? PlayerManeger.instance.GetCoins() : 0) - coinsBefore);
        newBest = BlockArmadaEndRules.IsNewBest(score, bestBefore);

        // A tap on the veil before the buttons come skips the counting.
        var skip = s.gameObject.AddComponent<Button>();
        skip.transition = Selectable.Transition.None;
        skip.onClick.AddListener(() => { if (Time.unscaledTime - openedAt < ButtonsAt) openedAt = Time.unscaledTime - ButtonsAt; });

        // The panel, 175 x 230 game px, dropping in from above.
        RectTransform panel = Place(s, "Panel", 0f, 8f, 175f, 230f);
        var panelImg = panel.gameObject.AddComponent<Image>();
        panelImg.sprite = decor != null ? decor.panelEnd : null;
        panelImg.raycastTarget = false;
        Vector2 home = panel.anchoredPosition;
        panel.anchoredPosition = home + new Vector2(0f, root.rect.height * 0.5f + 140f * k);
        panel.DOAnchorPos(home, 0.52f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(panel.gameObject);

        // SUNK! on the top edge.
        Image badge = Picture(panel, "Badge", decor != null ? decor.badgeSunk : null, 0f, 115f, 84f, 30f);
        badge.rectTransform.DOPunchScale(Vector3.one * 0.15f, 0.3f, 5, 0.5f).SetDelay(0.45f).SetUpdate(true).SetLink(badge.gameObject);

        // Why it ended.
        Image pill = Picture(panel, "Reason", decor != null ? decor.buttonSlate : null, 0f, 89f, 92f, 15f);
        Slice(pill);
        bool outOfTime = reason == BlockArmadaEndRules.Reason.OutOfTime;
        if (outOfTime) Picture((RectTransform)pill.transform, "Clock", decor != null ? decor.iconClock : null, -36f, 0.5f, 8f, 8f);
        Text((RectTransform)pill.transform, "Text", BlockArmadaEndRules.ReasonText(reason), outOfTime ? 5f : 0f, 0.5f, 66f, 8f,
            new Color32(255, 208, 203, 255), TextAlignmentOptions.Center, 0.2f);

        // The stats card: four rows that slide in and count up.
        Image card = Picture(panel, "Stats", decor != null ? decor.cardStats : null, 0f, 50f, 151f, 58f);
        var cardRt = (RectTransform)card.transform;
        string[] labels = { "LINES", "BEST COMBO", "POWERS USED", "SHOTS BLOCKED" };
        Sprite[] icons = decor == null ? new Sprite[4] : new[] { null, decor.iconCombo, decor.iconPower, decor.iconSkull };
        Color[] tints = { new Color32(143, 208, 255, 255), new Color32(255, 176, 90, 255), new Color32(255, 216, 74, 255), new Color32(226, 232, 244, 255) };
        rowTargets = new[] { stats.Lines, stats.BestCombo, stats.Powers, stats.Blocked };
        rows = new RectTransform[4];
        rowValues = new TextMeshProUGUI[4];
        for (int i = 0; i < 4; i++)
        {
            RectTransform row = Place(cardRt, "Row" + i, 0f, 20f - i * 13f, 141f, 11f);
            if (icons[i] != null)
            {
                Image ic = Picture(row, "Icon", icons[i], -63f, 0f, 9f, 9f);
                ic.preserveAspect = true;
                ic.color = tints[i];
            }
            else
            {
                Text(row, "Icon", "=", -63f, 0f, 9f, 9f, tints[i], TextAlignmentOptions.Center, 0.2f);
            }
            Text(row, "Label", labels[i], -9f, 0f, 92f, 7.5f, Sky, TextAlignmentOptions.Left, 0.15f);
            rowValues[i] = Text(row, "Value", "0", 52f, 0f, 34f, 8f, Color.white, TextAlignmentOptions.Right, 0.25f);
            rows[i] = row;
            row.gameObject.SetActive(false);
        }

        // The score.
        Image sc = Picture(panel, "ScoreCard", decor != null ? decor.cardScore : null, 0f, 2f, 124f, 36f);
        scoreCard = (RectTransform)sc.transform;
        Text(scoreCard, "Label", "SCORE", 0f, 10f, 40f, 6.5f, new Color32(94, 143, 196, 255), TextAlignmentOptions.Center, 0f);
        scoreValue = Text(scoreCard, "Value", "0", 0f, -3f, 110f, 18f, Gold, TextAlignmentOptions.Center, 0.25f);
        scoreCard.gameObject.SetActive(false);

        // The coins.
        coinsTag = Place(panel, "Coins", 0f, -27f, 70f, 13f);
        Picture(coinsTag, "Coin", decor != null ? decor.coinIcon : null, -22f, 0f, 9f, 9f).preserveAspect = true;
        coinsValue = Text(coinsTag, "Value", "+0", 6f, 0f, 44f, 10f, Gold, TextAlignmentOptions.Left, 0.25f);
        coinsTag.gameObject.SetActive(false);

        // NEW BEST! or the best so far.
        if (newBest)
        {
            Image b = Picture(panel, "Best", decor != null ? decor.buttonGreen : null, 0f, -46f, 96f, 17f);
            Slice(b);
            bestTag = (RectTransform)b.transform;
            Text(bestTag, "Text", "NEW BEST!", 0f, 0.5f, 80f, 9f, Color.white, TextAlignmentOptions.Center, 0.25f);
        }
        else
        {
            int best = ScoreManager.instance != null ? ScoreManager.instance.MaxScore : bestBefore;
            bestTag = Text(panel, "Best", "BEST " + best.ToString("N0"), 0f, -46f, 120f, 8f, new Color32(143, 208, 255, 255),
                TextAlignmentOptions.Center, 0.2f).rectTransform;
        }
        bestTag.gameObject.SetActive(false);

        // PLAY AGAIN and home.
        buttons = Place(panel, "Buttons", 0f, -90f, 175f, 29f);
        ButtonArt(buttons, "PlayAgain", decor != null ? decor.buttonPlayAgain : null, -19f, 0f, 120f, 29f, () =>
        {
            Action a = playAgain;
            Close();
            a?.Invoke();
        });
        ButtonArt(buttons, "Home", decor != null ? decor.buttonHomeEnd : null, 61f, 0f, 34f, 29f, GoHome);
        buttons.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!ending || screen == null) return;
        float age = Time.unscaledTime - openedAt;

        for (int i = 0; i < rows.Length; i++)
        {
            if (age < RowAt[i]) continue;
            if (!rows[i].gameObject.activeSelf)
            {
                rows[i].gameObject.SetActive(true);
                BlockArmadaSound.Play("endRow" + i);
                Vector2 p = rows[i].anchoredPosition;
                rows[i].anchoredPosition = p - new Vector2(8f * k, 0f);
                rows[i].DOAnchorPos(p, 0.2f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(rows[i].gameObject);
            }
            rowValues[i].text = CountTo(rowTargets[i], age, RowAt[i], 0.25f).ToString();
        }

        if (age > ScoreAt - 0.15f)
        {
            if (!scoreCard.gameObject.activeSelf)
            {
                scoreCard.gameObject.SetActive(true);
                scoreCard.localScale = Vector3.one * 0.6f;
                scoreCard.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(scoreCard.gameObject);
            }
            bool done = age > ScoreAt + ScoreFor;
            if (!done && age > ScoreAt && scoreTarget > 0) BlockArmadaSound.Play("countTick", 0.07f);
            scoreValue.text = CountTo(scoreTarget, age, ScoreAt, ScoreFor).ToString("N0");
            if (done && scoreValue.color != Color.white && age < ScoreAt + ScoreFor + 0.1f)
            {
                scoreValue.color = Color.white;
                scoreCard.DOPunchScale(Vector3.one * 0.1f, 0.2f, 4, 0.5f).SetUpdate(true).SetLink(scoreCard.gameObject);
                BlockArmadaSound.Play("scoreDone");
            }
            else if (age > ScoreAt + ScoreFor + 0.1f) scoreValue.color = Gold;
        }

        if (age > CoinsAt)
        {
            coinsTag.gameObject.SetActive(true);
            if (age < CoinsAt + CoinsFor && coinsTarget > 0) BlockArmadaSound.Play("coin", 0.09f);
            coinsValue.text = "+" + CountTo(coinsTarget, age, CoinsAt, CoinsFor);
        }

        if (age > BestAt && !bestTag.gameObject.activeSelf)
        {
            bestTag.gameObject.SetActive(true);
            if (newBest)
            {
                bestTag.localScale = Vector3.one * 1.4f;
                BlockArmadaSound.Play("newBest");
                bestTag.DOScale(1f, 0.25f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(bestTag.gameObject);
                bestTag.DOPunchRotation(new Vector3(0f, 0f, 6f), 0.5f, 6, 0.5f).SetDelay(0.25f).SetUpdate(true).SetLink(bestTag.gameObject);
            }
        }

        if (age > ButtonsAt && !buttons.gameObject.activeSelf)
        {
            buttons.gameObject.SetActive(true);
            BlockArmadaSound.Play("buttons");
            Vector2 p = buttons.anchoredPosition;
            buttons.anchoredPosition = p - new Vector2(0f, 12f * k);
            buttons.DOAnchorPos(p, 0.32f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(buttons.gameObject);
        }
    }

    private static int CountTo(int value, float age, float from, float duration)
    {
        float t = Mathf.Clamp01((age - from) / duration);
        t = 1f - (1f - t) * (1f - t) * (1f - t);   // ease out
        return Mathf.RoundToInt(value * t);
    }
}
