using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;
using Cysharp.Threading.Tasks;
using System.Threading.Tasks;
using System;
using DG.Tweening;

public class ReviveManager : MonoBehaviour
{
    public event Action OnGameOver;

    [SerializeField] private GridBoard board;
    [SerializeField] private int maxRevives = 3;
    [SerializeField] private GameObject revivePopup;

    [SerializeField] private ShapeTrayManager shapeTrayManager;
    [SerializeField] private PlaceManager placeManager;
    [SerializeField] private PopUpService popUpService;

    /// <summary>
    /// Overwrites the revive allowance and decision timer from Remote Config. Both are Classic-only
    /// in effect — revive is gated to Classic — but they are the strongest levers on how punishing
    /// a Classic run feels, so they are worth being able to move without a build.
    /// </summary>
    public void ApplyRemoteSettings()
    {
        maxRevives = GameSettings.GetInt(RemoteConfigKeys.ReviveMaxPerRun);
        reviveCountdownDuration = GameSettings.GetFloat(RemoteConfigKeys.ReviveCountdownSeconds);
    }

    [Header("Revive countdown")]
    [SerializeField] private float reviveCountdownDuration = 5f;
    [SerializeField] private Text reviveCountdownText;
    [Tooltip("Circular Image (Type=Filled, Radial360) that surrounds the countdown number.")]
    [SerializeField] private Image countdownCircle;

    [Header("Countdown Shake")]
    [Tooltip("Transform to shake each second (e.g. the countdown text or circle).")]
    [SerializeField] private RectTransform countdownShakeTarget;
    [SerializeField] private float shakeStrength = 5f;
    [SerializeField] private float shakeDuration = 0.3f;

    [Header("Game over")]

    private int usedRevives;
    private bool popupOpen;
    private bool adShowing;
    private bool outOfTime;         // the offer is for Pirate mode's clock, not for a stuck board
    private Coroutine reviveCountdownCoroutine;
    private Tween countdownShakeTween;
    private int lastDisplayedSecond = -1;

    /// <summary>The offer's popup, for the Block Armada skin.</summary>
    public GameObject RevivePopup => revivePopup;
    public Image CountdownCircle => countdownCircle;
    public Text CountdownText => reviveCountdownText;

    public int RemainingRevives => Mathf.Max(0, maxRevives - usedRevives);

    // Revive is only allowed in Classic mode.
    public bool CanRevive
    {
        get
        {
            var app = AppManager.instance;
            if (app == null || app.CurrentGameMode != AppManager.GameMode.Classic)
                return false;

            return RemainingRevives > 0;
        }
    }

    /// <summary>The offer, or the ad it led to, is up: the game stands still.</summary>
    public bool IsPopupOpen => popupOpen || adShowing;

    /// <summary>The offer came because Pirate mode's clock ran out.</summary>
    public bool OfferIsOutOfTime => outOfTime;

    private void Start()
    {
        GameManager.instance.OnLevelRestartedEvent += HandleOnLevelRestartedEvent;

        // Ensure references are wired when entering the gameplay scene even if this
        // Singleton instance was created earlier (e.g. in the menu scene).
        AutoWireReferencesIfNeeded();
    }

    /// <summary>
    /// Try to automatically locate core references (board, tray, place manager)
    /// in the currently loaded gameplay scene. This is important because the
    /// ReviveManager Singleton can be created in the menu scene and survive
    /// into the game scene, where all these objects are different instances.
    /// </summary>
    private void AutoWireReferencesIfNeeded()
    {
        // Only try to auto-wire once we are in a gameplay scene where a board exists.

        if (board == null)
        {
            board = FindObjectOfType<GridBoard>();
        }

        if (shapeTrayManager == null)
        {
            shapeTrayManager = FindObjectOfType<ShapeTrayManager>();
        }

        if (placeManager == null)
        {
            placeManager = FindObjectOfType<PlaceManager>();
        }

        // UI references (revivePopup, reviveCountdownText, countdownCircle,
        // countdownShakeTarget) אתה יכול לחבר ידנית באינספקטור על האינסטנס
        // של הסצנת המשחק. אין כאן Auto-Wire כי השמות/היררכיה יכולים להשתנות.
    }

    private void OnDestroy()
    {
        GameManager.instance.OnLevelRestartedEvent -= HandleOnLevelRestartedEvent;
    }

    public void RequestRevive()
    {
        Debug.Log("[ReviveManager] RequestRevive called");
		// Disable revive in Adventure mode
		if (GameManager.instance != null && GameManager.instance.CurrentGameMode != GameManager.GameMode.Classic)
        {
            Debug.Log("[ReviveManager] Adventure mode detected, calling TriggerGameOver directly");
            TriggerGameOver();
            return;
        }

        if (IsPopupOpen)
        {
            return;
        }

        // Pirate mode's clock ran out: EndGameOutOfTime makes the one offer.
        if (BlockArmadaTimer.Current != null && BlockArmadaTimer.Current.Over)
        {
            return;
        }

        // Safety check: if there is at least one valid move available now, do not request revive.
        if (shapeTrayManager != null && shapeTrayManager.HasAnyMoveAvailable())
        {
            return;
        }

        // אם הגענו למספר המקסימלי של ריבייבים שהוגדר באינספקטור, סיים את המשחק.
        if (usedRevives >= maxRevives)
        {
            Debug.Log($"[ReviveManager] Reached max revives ({maxRevives}), going straight to OnLose");
            LogReviveEvent(AnalyticsManager.AnalyticsEvent.ReviveUnavailable);
            TriggerGameOver();
            return;
        }

        if (!CanRevive)
        {
            LogReviveEvent(AnalyticsManager.AnalyticsEvent.ReviveUnavailable);
            TriggerGameOver();
            return;
        }

        outOfTime = false;
        OfferRevive();
    }

    private void OfferRevive()
    {
        LogReviveEvent(AnalyticsManager.AnalyticsEvent.ReviveOffered);

        // Show revive popup with countdown
        popupOpen = true;
        lastDisplayedSecond = -1;

        if (revivePopup != null)
            revivePopup.SetActive(true);

        if (reviveCountdownCoroutine != null)
            StopCoroutine(reviveCountdownCoroutine);

        reviveCountdownCoroutine = StartCoroutine(ReviveCountdownRoutine());
    }

    /// <summary>
    /// Pirate mode's clock ran out: the same offer as for a stuck board, from the same allowance.
    /// Accepting it fills the clock. With none left the game ends.
    /// </summary>
    public void EndGameOutOfTime()
    {
        if (IsPopupOpen)
            return;

        if (!CanRevive)
        {
            LogReviveEvent(AnalyticsManager.AnalyticsEvent.ReviveUnavailable);
            TriggerGameOver();
            return;
        }

        outOfTime = true;
        OfferRevive();
    }

    public void ConfirmRevive()
    {
        if (!popupOpen)
        {
            return;
        }

        if (reviveCountdownCoroutine != null)
        {
            StopCoroutine(reviveCountdownCoroutine);
            reviveCountdownCoroutine = null;
        }

        LogReviveEvent(AnalyticsManager.AnalyticsEvent.ReviveAccepted);

        ClosePopup();

        if (!AdsManager.HasAds)
        {
            // The Web build has no ads to watch: the revive is free there.
            _ = WatchAdAndReviveAsync();
        }
        else if (AdsManager.instance != null)
        {
            adShowing = true;
            AdsManager.instance.ShowRewardedAd(
                onRewardEarned: () =>
                {
                    adShowing = false;
                    _ = WatchAdAndReviveAsync();
                },
                onNotCompleted: () =>
                {
                    adShowing = false;
                    LogReviveEvent(AnalyticsManager.AnalyticsEvent.ReviveAdNotCompleted);
                    TriggerGameOver();
                });
        }
        else
        {
            LogReviveEvent(AnalyticsManager.AnalyticsEvent.ReviveAdNotCompleted);
            TriggerGameOver();
        }
    }

    public void DeclineRevive()
    {
        if (!popupOpen)
        {
            return;
        }

        if (reviveCountdownCoroutine != null)
        {
            StopCoroutine(reviveCountdownCoroutine);
            reviveCountdownCoroutine = null;
        }

        LogReviveEvent(AnalyticsManager.AnalyticsEvent.ReviveDeclined);

        ClosePopup();
        TriggerGameOver();
    }

    public void ClosePopup()
    {
        popupOpen = false;

        countdownShakeTween?.Kill();
        countdownShakeTween = null;

        if (revivePopup != null)
            revivePopup.SetActive(false);

        if (reviveCountdownText != null)
            reviveCountdownText.text = string.Empty;

        if (countdownCircle != null)
            countdownCircle.fillAmount = 1f;

        lastDisplayedSecond = -1;
    }

    private IEnumerator ReviveCountdownRoutine()
    {
        float remaining = reviveCountdownDuration;
        UpdateCountdownUI(remaining);

        while (remaining > 0f)
        {
            yield return null;
            remaining -= Time.deltaTime;
            UpdateCountdownUI(remaining);

            if (!popupOpen)
                yield break;
        }

        // Countdown expired -> auto game over
        reviveCountdownCoroutine = null;
        LogReviveEvent(AnalyticsManager.AnalyticsEvent.ReviveTimedOut);
        ClosePopup();
        TriggerGameOver();
    }

    private void UpdateCountdownUI(float remaining)
    {
        float clamped = Mathf.Max(0f, remaining);
        int seconds = Mathf.CeilToInt(clamped);

        if (reviveCountdownText != null)
        {
            reviveCountdownText.text = seconds.ToString();
        }

        if (countdownCircle != null)
        {
            countdownCircle.fillAmount = clamped / reviveCountdownDuration;
        }

        // Shake each time the displayed second changes
        if (seconds != lastDisplayedSecond)
        {
            lastDisplayedSecond = seconds;
            DoCountdownShake();
        }
    }

    private void DoCountdownShake()
    {
        if (countdownShakeTarget == null)
            return;

        countdownShakeTween?.Kill();
        countdownShakeTarget.localScale = Vector3.one;

        countdownShakeTween = countdownShakeTarget
            .DOShakeScale(shakeDuration, shakeStrength * 0.05f, 10, 90f)
            .SetUpdate(true)
            .OnComplete(() => countdownShakeTarget.localScale = Vector3.one);
    }

    public async Task WatchAdAndReviveAsync()
    {
        // Extra safety: do not perform revive logic outside Classic mode.
        var app = AppManager.instance;
        if (app == null || app.CurrentGameMode != AppManager.GameMode.Classic)
        {
            TriggerGameOver();
            return;
        }

        if (!CanRevive)
        {
            TriggerGameOver();
            return;
        }

        if (board == null)
        {
            TriggerGameOver();
            return;
        }

        // Out of time: a full clock is the revive. The board is cleared below only if it is stuck too.
        if (outOfTime)
        {
            outOfTime = false;
            if (BlockArmadaTimer.Current != null)
                BlockArmadaTimer.Current.Revive();
            if (shapeTrayManager == null || shapeTrayManager.HasAnyMoveAvailable())
            {
                usedRevives++;
                return;
            }
        }

        // Perform revive: increment counter and actually clear space on the board
        // using SmartRevive (clears the most-occupied row/column) so the player can
        // continue. Game over only happens if revives run out and there is still no move.
        do
        {
            usedRevives++;
            Debug.Log($"[WatchAdAndRevive] Used revives: {usedRevives}/{maxRevives}");

            if (placeManager != null)
            {
                // PerformSmartRevive uses ShapeTrayManager.GetAvailableShapes + SmartReviveWithValidation
                var result = placeManager.PerformSmartRevive();
                Debug.Log($"[WatchAdAndRevive] SmartRevive: rowsCleared={result.rowsCleared}, colsCleared={result.colsCleared}, cellsCleared={result.cellsCleared}");
            }
            else if (board != null)
            {
                // Fallback if placeManager is missing.
                EnsureSpaceForOneShape();
            }

            if (shapeTrayManager == null)
            {
                Debug.LogWarning("[WatchAdAndRevive] shapeTrayManager == null, breaking");
                break;
            }

        } while (!shapeTrayManager.HasAnyMoveAvailable() && CanRevive);

        // After revives, check if still no moves
        if (shapeTrayManager != null && !shapeTrayManager.HasAnyMoveAvailable())
        {
            Debug.Log("[WatchAdAndRevive] Still no moves after revive, triggering game over");
            TriggerGameOver();
        }
    }

    private bool EnsureSpaceForOneShape()
    {
        if (shapeTrayManager == null || board == null)
        {
            Debug.LogError("[EnsureSpaceForOneShape] shapeTrayManager or board is null!");
            return false;
        }

        foreach (var shape in shapeTrayManager.GetAvailableShapes())
        {
            if (shape == null)
            {
                Debug.LogWarning("[EnsureSpaceForOneShape] Found a null shape in available shapes.");
                continue;
            }

            for (int row = 0; row < board.Rows; row++)
            {
                for (int col = 0; col < board.Columns; col++)
                {
                    Vector2Int targetCell = new Vector2Int(col, row);
                    if (board.CanPlaceShape(shape, targetCell))
                    {
                        Debug.Log($"[EnsureSpaceForOneShape] Found space for shape '{shape.name}' at {targetCell}. Clearing cells...");
                        board.ClearCellsForShape(shape, targetCell);
                        return true;
                    }
                }
            }
        }

        Debug.LogWarning("[EnsureSpaceForOneShape] No space could be cleared for any shape.");
        return false;
    }

    /// <summary>
    /// Gets called when game over happens.
    /// </summary>
    private void TriggerGameOver()
    {
        Debug.Log("[ReviveManager] TriggerGameOver called");

        if (SoundManager.instance != null)
            SoundManager.instance.PlayGameOver();

        // In Adventure mode, fire event for AdventureLevelFailPopup
        bool isAdventure = GameManager.instance != null
            && GameManager.instance.CurrentGameMode != GameManager.GameMode.Classic;

        if (isAdventure)
        {
            Debug.Log("[ReviveManager] Adventure mode — firing OnGameOver event");
            OnGameOver?.Invoke();
            return;
        }

        // Classic: its own end screen instead.
        if (BlockArmadaEndScreen.ShowEnd(OnGameOverPopupDismissed))
            return;

        // Classic mode — use existing PopUpService
        if (popUpService != null)
        {
            popUpService.OnPopupDismissed += OnGameOverPopupDismissed;
            PopUpCondition popupCondition = PopUpCondition.OnLose;
            Debug.Log($"[ReviveManager] Using popup condition: {popupCondition}");
            popUpService.RunIfConditionMetAndStay(popupCondition);
        }
        else
        {
            Debug.LogWarning("[ReviveManager] No popUpService found, invoking level restart");
            GameManager.instance.InvokeOnLevelRestartedEvent();
        }
    }

    private void OnGameOverPopupDismissed()
    {
        if (popUpService != null)
            popUpService.OnPopupDismissed -= OnGameOverPopupDismissed;

        // Show the interstitial on the player's own action (dismissing the loss
        // popup), and only restart the level once it's closed.
        System.Action restart = () => GameManager.instance.InvokeOnLevelRestartedEvent();

        if (AdsManager.instance != null)
        {
            AdsManager.instance.NoteLevelEnded();
            AdsManager.instance.ShowInterstitialAd(restart);
        }
        else
            restart();
    }

    public void HandleOnLevelRestartedEvent (LevelData levelData)
    {
        RestartLevel();
    }

    public void RestartLevel()
    {
       // Debug.Log("[RestartLevel] Restarting current scene");
        ResetRevives();
    }

    public void ResetRevives()
    {
        usedRevives = 0;
        // Debug.Log("[ResetRevives] Revives reset to 0");
    }

    private void LogReviveEvent(AnalyticsManager.AnalyticsEvent evt)
    {
        if (AnalyticsManager.instance == null)
            return;

        AnalyticsManager.instance.SendEvent(evt.ToString(), new System.Collections.Generic.List<AnalyticsManager.AnalyticsParam>
        {
            AnalyticsManager.AnalyticsParam.Of("RevivesUsed", usedRevives)
        });
    }
}
