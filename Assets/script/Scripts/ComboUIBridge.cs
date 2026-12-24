using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class ComboUIBridge : MonoBehaviour
{
    [SerializeField] private ComboController comboController;

    [Header("Debug")]
    [SerializeField] private bool debugLogs;

    [Header("Popup")]
    [SerializeField] private RectTransform popupRoot;
    [Tooltip("Renders the combo count as composed digit sprites, so it isn't capped at a fixed set of whole-number images.")]
    [SerializeField] private ComboDigitDisplay comboNumberDisplay;
    [SerializeField] private float popupDuration = 0.6f;
    [SerializeField] private float popupTweenDuration = 0.15f;

    // תמונה נוספת שמופיעה כאשר מנקים יותר משורה אחת בצעד אחד ("מדהים")
    [SerializeField] private Image amazingImage;
    [SerializeField] private float amazingTweenDuration = 0.15f;

    [Header("Screen Shake")]
    [SerializeField] private Transform shakeTarget;
    [SerializeField] private float baseShakeDuration = 0.15f;
    [SerializeField] private float baseShakeStrength = 0.15f;

    private Tween popupTween;
    private Tween amazingTween;
    private Tween shakeTween;
    private bool subscribed;
    private BlockArmadaWordPicture comboWord, amazingWord;      // the popups' words, in the pixel font

    private void Awake()
    {
        if (comboController == null)
            comboController = FindFirstObjectByType<ComboController>();

        if (shakeTarget == null && Camera.main != null)
            shakeTarget = Camera.main.transform;

        if (popupRoot != null)
            popupRoot.gameObject.SetActive(false);

        if (amazingImage != null)
        {
            amazingImage.gameObject.SetActive(false);
            amazingImage.rectTransform.localScale = Vector3.zero;
        }
    }

    private void Start()
    {
        TrySubscribe();
    }

    private void OnEnable()
    {
        TrySubscribe();
    }

    private void OnDisable()
    {
        TryUnsubscribe();
    }

    private void TrySubscribe()
    {
        if (subscribed)
            return;

        if (comboController == null)
            comboController = FindFirstObjectByType<ComboController>();

        if (comboController == null || comboController.ComboManager == null)
            return;

        comboController.ComboManager.OnComboStep += HandleComboStep;
        comboController.ComboManager.OnComboEnded += HandleComboEnded;
        subscribed = true;
    }

    private void TryUnsubscribe()
    {
        if (!subscribed)
            return;

        if (comboController != null && comboController.ComboManager != null)
        {
            comboController.ComboManager.OnComboStep -= HandleComboStep;
            comboController.ComboManager.OnComboEnded -= HandleComboEnded;
        }

        subscribed = false;
    }

    private void HandleComboStep(ComboEventArgs args)
    {
        if (debugLogs) { }

        // Classic only — AdventureGameMode disables the combo controller outright.
        AnalyticsManager.instance?.SendEvent(
            AnalyticsManager.AnalyticsEvent.ComboStep.ToString(),
            new System.Collections.Generic.List<AnalyticsManager.AnalyticsParam>
            {
                AnalyticsManager.AnalyticsParam.Of("ComboCount", args.ComboCount),
                AnalyticsManager.AnalyticsParam.Of("TotalLinesCleared", args.TotalLinesClearedInCombo),
                AnalyticsManager.AnalyticsParam.Of("Tier", args.Tier.ToString()),
            });

        ShowPopup(args);
        PlayComboSound(args.Tier);
        SayWord(args);
        DoShake(args.Tier);
    }

    private void HandleComboEnded()
    {
        if (debugLogs) { }
        HidePopupImmediate();
    }

    private void ShowPopup(ComboEventArgs args)
    {
        // Pirate mode says it with Block Armada's own big words.
        if (popupRoot == null || BlockArmadaBigWords.Current != null)
            return;

        if (comboWord == null)
        {
            if (comboNumberDisplay != null) comboNumberDisplay.gameObject.SetActive(false);
            comboWord = BlockArmadaWordPicture.Replace(popupRoot, BlockArmadaPixelArt.Gold, BlockArmadaPixelArt.Hex(0x4a1596), BlockArmadaWordPicture.Small);
        }
        comboWord.Say("COMBO " + args.ComboCount);
        // Off the board, in the same place as AMAZING!: when a move earns both, COMBO waits for it to leave.
        BlockArmadaLayout.CentreAboveBoard(popupRoot);
        HidePraise();
        bool praised = args.LinesClearedThisStep > 1 && amazingImage != null;

        popupTween?.Kill();
        popupRoot.gameObject.SetActive(true);
        popupRoot.localScale = Vector3.zero;

        popupTween = popupRoot
            .DOScale(1f, popupTweenDuration)
            .SetDelay(praised ? amazingTweenDuration * 2f + PraiseSeconds : 0f)
            .SetEase(Ease.OutBack)
            .OnComplete(() =>
            {
                popupTween = popupRoot
                    .DOScale(0f, popupTweenDuration)
                    .SetDelay(popupDuration)
                    .SetEase(Ease.InBack)
                    .OnComplete(() => popupRoot.gameObject.SetActive(false));
            });

        // אם נמחקו יותר משורה אחת בצעד הזה, נציג אנימציה נפרדת של תמונת "מדהים"
        if (praised)
        {
            ShowWord("AMAZING!");

            // Grid glow particle runs for exactly as long as this popup stays on screen
            // (scale-in + hold + scale-out), so it's tied to the "Amazing" moment only.
            ThemeManager.instance?.PlayGridGlowBurst(amazingTweenDuration * 2f + PraiseSeconds);
        }
    }

    private const float PraiseSeconds = 0.9f;

    /// <summary>Adventure has no combo: a move that clears two lines or more gets GREAT! or AMAZING!, shown and said.</summary>
    public void PraiseMove(int lines)
    {
        BlockArmadaWordRules.ForMove(lines, 1, out string word, out _);
        if (word == null) return;
        if (amazingImage != null) ShowWord(word);
        SoundManager.instance?.SayWord(word);
    }

    // The praise word, in the sky between the ships so that the board stays clear for the next move:
    // it pops in, stays a moment and shrinks away.
    private void ShowWord(string word)
    {
        amazingTween?.Kill();

        if (amazingWord == null)
            amazingWord = BlockArmadaWordPicture.Replace(amazingImage.rectTransform, BlockArmadaPixelArt.Green, BlockArmadaPixelArt.Hex(0x062a18), BlockArmadaWordPicture.Small);
        amazingWord.Say(word);
        BlockArmadaLayout.CentreAboveBoard(amazingImage.rectTransform);
        amazingImage.gameObject.SetActive(true);
        amazingImage.rectTransform.localScale = Vector3.zero;

        amazingTween = amazingImage.rectTransform
            .DOScale(1f, amazingTweenDuration)
            .SetEase(Ease.OutBack)
            .OnComplete(() =>
            {
                amazingTween = amazingImage.rectTransform
                    .DOScale(0f, amazingTweenDuration)
                    .SetDelay(PraiseSeconds)
                    .SetEase(Ease.InBack)
                    .OnComplete(() => amazingImage.gameObject.SetActive(false));
            });
    }

    /// <summary>Takes the words off the screen at once, for a popup that opens over the board.</summary>
    public static void HideWords()
    {
        var bridge = FindFirstObjectByType<ComboUIBridge>();
        if (bridge != null) bridge.HidePopupImmediate();
    }

    private void HidePopupImmediate()
    {
        popupTween?.Kill();
        if (popupRoot != null)
            popupRoot.gameObject.SetActive(false);

        HidePraise();
        ThemeManager.instance?.StopGridGlowBurst();
    }

    private void HidePraise()
    {
        amazingTween?.Kill();
        if (amazingImage != null)
        {
            amazingImage.gameObject.SetActive(false);
            amazingImage.rectTransform.localScale = Vector3.zero;
        }
    }

    private const float PirateShake = 0.05f;

    private void DoShake(ComboTier tier)
    {
        if (shakeTarget == null)
            return;

        float strength = baseShakeStrength * GetShakeMultiplier(tier);
        float duration = baseShakeDuration * GetShakeDurationMultiplier(tier);
        // Block Armada only trembles, about 2 of its pixels (a board cell is 22 of them, half a unit wide).
        if (BlockArmadaFeatures.InPirate)
            strength = Mathf.Min(strength, PirateShake);

        // Sideways and up only: shaking the camera in depth can push the background past its far
        // plane, and the sea blinks out. A shake cut short still ends where it began.
        shakeTween?.Kill(true);
        shakeTween = shakeTarget.DOShakePosition(duration, new Vector3(strength, strength, 0f), 20, 90f, false, true);
    }

    // In Pirate mode BlockArmadaBigWords says each word as it appears.
    private static void SayWord(ComboEventArgs args)
    {
        if (BlockArmadaBigWords.Current != null || SoundManager.instance == null)
            return;

        // The same words as on the screen: the AMAZING picture for two lines or more, else COMBO n.
        SoundManager.instance.SayWord(args.LinesClearedThisStep > 1 ? "AMAZING!" : "COMBO " + args.ComboCount);
    }

    private void PlayComboSound(ComboTier tier)
    {
        if (SoundManager.instance != null)
        {
            int clearedLines = tier switch
            {
                ComboTier.Combo1 => 1,
                ComboTier.Combo2 => 2,
                ComboTier.Combo3 => 3,
                ComboTier.Combo4 => 4,
                ComboTier.Combo5Plus => 5,
                _ => 0
            };

            SoundManager.instance.PlayCombo(clearedLines);
        }
    }

    // Of the scene's strength (0.55, just over a board cell). A combo lasts until ten pieces in a row clear
    // nothing, so most clears are Combo5Plus: it must stay under one cell too.
    private static float GetShakeMultiplier(ComboTier tier)
    {
        switch (tier)
        {
            case ComboTier.Combo1: return 0.45f;
            case ComboTier.Combo2: return 0.55f;
            case ComboTier.Combo3: return 0.65f;
            case ComboTier.Combo4: return 0.7f;
            case ComboTier.Combo5Plus: return 0.8f;
            default: return 0f;
        }
    }

    private static float GetShakeDurationMultiplier(ComboTier tier)
    {
        switch (tier)
        {
            case ComboTier.Combo1: return 1f;
            case ComboTier.Combo2: return 1.05f;
            case ComboTier.Combo3: return 1.1f;
            case ComboTier.Combo4: return 1.15f;
            case ComboTier.Combo5Plus: return 1.2f;
            default: return 0f;
        }
    }
}
