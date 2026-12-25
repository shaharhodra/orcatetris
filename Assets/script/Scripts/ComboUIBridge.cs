using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

public class ComboUIBridge : MonoBehaviour
{
    [SerializeField] private ComboController comboController;

    [Header("Debug")]
    [SerializeField] private bool debugLogs;

    [Header("Popup")]
    [Tooltip("The old combo popup: kept hidden, every word is now shown in the praise picture below.")]
    [SerializeField] private RectTransform popupRoot;
    // The picture whose place the words take.
    [SerializeField] private Image amazingImage;
    [SerializeField] private float amazingTweenDuration = 0.15f;

    [Header("Screen Shake")]
    [SerializeField] private Transform shakeTarget;

    private Tween amazingTween;
    private Tween shakeTween;
    private bool subscribed;
    private BlockArmadaWordPicture praiseWord;      // the words, in the pixel font
    private bool bestBeaten, bestSaid;              // this game's NEW BEST!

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
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent += HandleRestart;
    }

    private void OnDestroy()
    {
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent -= HandleRestart;
    }

    private void HandleRestart(LevelData _)
    {
        bestBeaten = bestSaid = false;
        HideNow();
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
        subscribed = true;
    }

    private void TryUnsubscribe()
    {
        if (!subscribed)
            return;

        if (comboController != null && comboController.ComboManager != null)
        {
            comboController.ComboManager.OnComboStep -= HandleComboStep;
        }

        subscribed = false;
    }

    // A game left in the middle (SavedGameKeeper): NEW BEST! is said once a game.
    public void Save(SavedGame game) => game.newBestSaid = bestSaid;
    public void Restore(SavedGame game) => bestBeaten = bestSaid = game.newBestSaid;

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
    }

    /// <summary>
    /// A move in the plain Classic has been counted. At most one word is shown and said for it, so
    /// the board and the ear are left in peace; the combo's own sign on every step is a sound that grows.
    /// </summary>
    public void ClassicMove(int lines, bool boardCleared)
    {
        int inARow = comboController != null && comboController.ComboManager != null ? comboController.ComboManager.ClearsInARow : 0;

        ScoreManager score = ScoreManager.instance;
        if (score != null && score.BestToBeat > 0 && score.FinalScore > score.BestToBeat) bestBeaten = true;

        if (lines > 0)
        {
            BlockArmadaSound.Play(ComboLadder.StepSound(inARow));
            if (lines > 1 || inARow > 1) DoShake();
        }

        string word = ClassicMoveRules.WordFor(lines, inARow, boardCleared, bestBeaten && !bestSaid);
        if (word == null) return;
        if (word == ClassicMoveRules.NewBest) bestSaid = true;
        if (amazingImage != null) ShowWord(word);
        SoundManager.instance?.SayWord(word);

        // The board glows for as long as the word stays.
        if (lines > 1 || ComboLadder.NumberIn(word) > 0) ThemeManager.instance?.PlayGridGlowBurst(amazingTweenDuration * 2f + PraiseSeconds);
    }

    private const float PraiseSeconds = 0.9f;
    private static readonly Color32 GreenShadow = BlockArmadaPixelArt.Hex(0x062a18), ComboShadow = BlockArmadaPixelArt.Hex(0x4a1596);

    /// <summary>Adventure has no combo: a move that clears two lines or more gets GREAT! or AMAZING!, shown and said.
    /// Any clear trembles as in the other modes.</summary>
    public void PraiseMove(int lines)
    {
        DoShake();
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

        if (praiseWord == null)
            praiseWord = BlockArmadaWordPicture.Replace(amazingImage.rectTransform, BlockArmadaPixelArt.Green, GreenShadow, BlockArmadaWordPicture.Small);
        // The two longest would run over the ships: they stand in two lines. A combo has its rank under it.
        int combo = ComboLadder.NumberIn(word);
        string rank = ComboLadder.RankFor(combo);
        bool split = word == ClassicMoveRules.CleanSweep || word == ClassicMoveRules.NewBest, twoLines = split || rank != null;
        string text = split ? word.Replace(' ', '\n') : rank != null ? word + "\n" + rank : word;
        praiseWord.Say(text, combo > 0 ? BlockArmadaPixelArt.ComboLetters[ComboLadder.Tier(combo)] : BlockArmadaPixelArt.Green, combo > 0 ? ComboShadow : GreenShadow);
        BlockArmadaLayout.CentreAboveBoard(amazingImage.rectTransform, twoLines);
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
        if (bridge != null) bridge.HideNow();
    }

    private void HideNow()
    {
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

    // The gentle tremble Shahar liked in Pirate mode, now the same in every mode and for every combo: about 2 of
    // Block Armada's pixels (a board cell is 22 of them, half a unit wide). Players found anything larger too strong.
    private const float ShakeStrength = 0.05f, ShakeSeconds = 0.35f;

    private void DoShake()
    {
        if (shakeTarget == null)
            return;

        // Sideways and up only: shaking the camera in depth can push the background past its far
        // plane, and the sea blinks out. A shake cut short still ends where it began.
        shakeTween?.Kill(true);
        shakeTween = shakeTarget.DOShakePosition(ShakeSeconds, new Vector3(ShakeStrength, ShakeStrength, 0f), 20, 90f, false, true);
    }
}
