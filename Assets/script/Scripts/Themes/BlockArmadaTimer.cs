using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Block Armada's clock in Classic: it runs down from 60 s,
// faster every 30 s wave, clears give time back, and at 0 the game ends. Built by
// BlockArmadaHud, which places the clock box and the time bar.
public class BlockArmadaTimer : MonoBehaviour
{
    private readonly BlockArmadaClock clock = new BlockArmadaClock();

    private TextMeshProUGUI clockText;
    private Image barFill;
    private RectTransform canvasRoot;
    private TMP_FontAsset font;

    private GridPlacer placer;
    private GridBoard board;
    private ReviveManager revive;
    private PopUpService[] popups;
    private SettingsMenuController[] settings;
    private bool over;
    private int shownSeconds = -1;

    // The bar's fill image is the full green bar; this is the part that is the track.
    private const float BarImageWidth = 373f, TrackLeft = 6f, TrackRight = 320f;
    private static readonly Color Green = Color.white;
    private static readonly Color Warning = new Color(1f, 0.85f, 0.35f, 1f);
    private static readonly Color Danger = new Color(1f, 0.4f, 0.4f, 1f);

    /// <summary>The clock of the game being played, if the timer is on.</summary>
    public static BlockArmadaTimer Current { get; private set; }
    public BlockArmadaClock Clock => clock;
    /// <summary>The clock is running: not out of time and no popup up.</summary>
    public bool Running => !over && !Paused();

    /// <summary>Takes time off (a shark bite), shaking the bar red.</summary>
    public void TakeTime(float seconds)
    {
        if (over) return;
        clock.Take(seconds);
        ShowClock();
        if (barFill != null)
        {
            barFill.transform.DOKill(true);
            barFill.transform.DOShakePosition(0.35f, 8f, 20);
        }
        Banner("-" + (int)seconds + "s", new Color(1f, 0.42f, 0.42f));
    }

    /// <summary>The orca fills the clock.</summary>
    public void Refill()
    {
        if (over) return;
        clock.Add(BlockArmadaClock.Total);
        ShowClock();
        Banner("FULL TIME!", new Color(0.55f, 1f, 0.69f));
        BlockArmadaSound.Play("fullTime");
    }

    /// <summary>Where the clock is on screen (the hourglass flies there).</summary>
    public RectTransform ClockTarget => clockText != null ? clockText.rectTransform : null;

    private void Awake() => Current = this;

    public void Init(TextMeshProUGUI clockText, Image barFill, RectTransform canvasRoot, TMP_FontAsset font)
    {
        this.clockText = clockText;
        this.barFill = barFill;
        this.canvasRoot = canvasRoot;
        this.font = font;
        ShowClock();
    }

    private void Start()
    {
        placer = FindFirstObjectByType<GridPlacer>();
        board = FindFirstObjectByType<GridBoard>();
        revive = FindFirstObjectByType<ReviveManager>();
        popups = FindObjectsByType<PopUpService>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        settings = FindObjectsByType<SettingsMenuController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (placer != null) placer.OnLinesCleared += HandleLinesCleared;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent += HandleRestart;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (placer != null) placer.OnLinesCleared -= HandleLinesCleared;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent -= HandleRestart;
    }

    private void HandleLinesCleared(LineClearResult result)
    {
        bool boardCleared = board != null && board.IsBoardEmpty();
        float bonus = BlockArmadaClock.BonusFor(result.LinesCleared, boardCleared, result.HourglassesFired);
        if (bonus <= 0f || over) return;
        clock.Add(bonus);
        ShowClock();
        if (barFill != null)
        {
            barFill.transform.DOKill(true);
            barFill.transform.DOPunchScale(new Vector3(0.04f, 0.2f, 0f), 0.25f, 6, 0.5f);
        }
        if (result.HourglassesFired > 0) Banner("+" + (int)bonus + "s", new Color(1f, 0.91f, 0.56f));
    }

    private void HandleRestart(LevelData _)
    {
        clock.Reset();
        over = false;
        if (ThemeManager.instance != null) ThemeManager.instance.ResetToDefault();   // a new game starts at wave 1's sea
        ShapeDragHandler.InputBlocked = false;
        ShowClock();
    }

    // The clock stands still while a popup is up (revive, game over, settings).
    private bool Paused()
    {
        if (BlockArmadaOrca.Busy) return true;   // aiming the orca
        if (BlockArmadaTutorial.Showing) return true;   // a tutorial card is up
        if (BlockArmadaEndScreen.Showing) return true;   // paused, or the run is over
        if (revive != null && revive.IsPopupOpen) return true;
        return PopupShowing();
    }

    private bool PopupShowing()
    {
        if (popups != null)
            foreach (PopUpService p in popups)
                if (p != null && p.gameObject.activeInHierarchy) return true;
        if (settings != null)
            foreach (SettingsMenuController s in settings)
                if (s != null && s.IsOpen) return true;
        return false;
    }

    private void Update()
    {
        // The bar sits in the HUD row the popups use for their own numbers, so it steps aside for them.
        if (barFill != null)
        {
            bool show = !PopupShowing();
            GameObject bar = barFill.transform.parent.gameObject;
            if (bar.activeSelf != show) bar.SetActive(show);
        }

        if (over || Paused()) return;

        if (clock.Tick(Time.deltaTime))
        {
            if (ThemeManager.instance != null)
                ThemeManager.instance.AdvanceTheme();   // a new wave, a new sea
            ThemeData sea = ThemeManager.instance != null ? ThemeManager.instance.CurrentTheme : null;
            if (BlockArmadaBigWords.Current != null)
                BlockArmadaBigWords.Current.Wave(clock.Wave + 1, sea != null ? sea.themeName : null);
            else
                Banner("WAVE " + (clock.Wave + 1), new Color(0.75f, 0.93f, 1f));
            BlockArmadaSound.Play("wave");
        }

        ShowClock();

        if (clock.IsOut)
        {
            over = true;
            ShapeDragHandler.InputBlocked = true;
            Banner("OUT OF TIME", new Color(1f, 0.55f, 0.5f));
            BlockArmadaSound.Play("over");
            BlockArmadaEndScreen.MarkOutOfTime();
            DOVirtual.DelayedCall(1.2f, () => { if (revive != null) revive.EndGameOutOfTime(); });
        }
    }

    private void ShowClock()
    {
        int s = Mathf.CeilToInt(clock.Left);
        bool danger = clock.Fraction <= 0.25f;
        if (clockText != null && s != shownSeconds)
        {
            shownSeconds = s;
            clockText.text = BlockArmadaClock.Format(clock.Left);
            if (s <= 10 && s > 0 && !over) BlockArmadaSound.Play(s <= 5 ? "tickLast" : "tick");
            if (danger && s <= 10 && s > 0)
            {
                clockText.transform.DOKill(true);
                clockText.transform.DOPunchScale(Vector3.one * 0.25f, 0.2f, 4, 0.5f);
            }
        }
        if (clockText != null)
            clockText.color = danger && Mathf.FloorToInt(Time.time * 4f) % 2 == 0 ? Danger : Color.white;

        if (barFill != null)
        {
            float left = TrackRight - (TrackRight - TrackLeft) * Mathf.Clamp01(clock.Fraction);
            barFill.fillAmount = 1f - left / BarImageWidth;
            barFill.color = danger ? Danger : clock.Fraction <= 0.5f ? Warning : Green;
        }
    }

    // ---- the pirate hat in the porthole ----
    // When a quarter of the time is left, the porthole's glass turns red and the hat's eyes light
    // up, blinking, while the hat shakes, as in Block Armada. Placed over the bar art: the porthole
    // sits at (348, 23) of the 373 x 46 bar image, the hat (37 x 23) just above its centre.
    private Image hatGlass, hatPlain, hatLit;

    private void BuildHat()
    {
        if (barFill == null || hatGlass != null) return;
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        if (decor == null || decor.pirateHatDanger == null) return;
        hatGlass = BarChild("BA_PortholeGlass", BlockArmadaSpecialFx.DiscSprite, 348f, 23f, 30f, 30f);
        hatGlass.color = new Color(0.88f, 0.21f, 0.29f, 0.8f);
        hatPlain = BarChild("BA_Hat", decor.pirateHat, 347.5f, 21.5f, 37f, 23f);
        hatLit = BarChild("BA_HatDanger", decor.pirateHatDanger, 347.5f, 21.5f, 37f, 23f);
    }

    private Image BarChild(string name, Sprite sprite, float cx, float cy, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(barFill.transform, false);
        rt.anchorMin = new Vector2((cx - w * 0.5f) / BarImageWidth, 1f - (cy + h * 0.5f) / 46f);
        rt.anchorMax = new Vector2((cx + w * 0.5f) / BarImageWidth, 1f - (cy - h * 0.5f) / 46f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        img.enabled = false;
        return img;
    }

    private void LateUpdate()
    {
        if (clock == null) return;
        BuildHat();
        if (hatLit == null) return;
        bool danger = clock.Fraction <= 0.25f && !over;
        bool blink = Mathf.FloorToInt(Time.unscaledTime * 4f) % 2 == 0;
        hatGlass.enabled = danger;
        hatLit.enabled = danger && blink;
        if (hatPlain != null) hatPlain.enabled = danger && !blink;
        // It shakes a pixel side to side (one bar-image pixel is half a game pixel).
        float px = ((RectTransform)barFill.transform).rect.width / BarImageWidth;
        Vector2 jiggle = new Vector2(danger && Mathf.FloorToInt(Time.unscaledTime * 12f) % 2 == 0 ? px : 0f, 0f);
        hatLit.rectTransform.anchoredPosition = jiggle;
        if (hatPlain != null) hatPlain.rectTransform.anchoredPosition = jiggle;
    }

    // A big word over the board that pops in and fades away.
    private void Banner(string text, Color color)
    {
        if (canvasRoot == null) return;
        var go = new GameObject("BA_Banner", typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(canvasRoot, false);
        rt.anchorMin = new Vector2(0.05f, 0.55f);
        rt.anchorMax = new Vector2(0.95f, 0.65f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.enableAutoSizing = true;
        t.fontSizeMin = 10f;
        t.fontSizeMax = 300f;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.outlineWidth = 0.25f;
        t.outlineColor = new Color32(6, 20, 42, 255);

        rt.localScale = Vector3.one * 0.3f;
        var seq = DOTween.Sequence();
        seq.Append(rt.DOScale(1f, 0.3f).SetEase(Ease.OutBack));
        seq.AppendInterval(0.9f);
        seq.Append(t.DOFade(0f, 0.4f));
        seq.Join(rt.DOAnchorPosY(rt.anchoredPosition.y + 30f, 0.4f));
        seq.OnComplete(() => Destroy(go));
        seq.SetLink(go);
    }
}
