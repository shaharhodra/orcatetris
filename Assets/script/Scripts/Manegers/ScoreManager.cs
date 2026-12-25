using UnityEngine;
using System;

public class ScoreManager : Singleton<ScoreManager>
{
    public event Action<int> OnScoreUpdatedEvent;
    public event Action<int> OnMaxScoreUpdatedEvent;

    public LevelData CurentLevelData => AppManager.instance.CurrentLevelData;

    public int Score { get; private set; }
    /// <summary>What the score will be once it has finished counting up.</summary>
    public int FinalScore => Mathf.Max(targetScore, Score);
    public int MaxScore { get; private set; }

    public const string HIGH_SCORE = "high_score";
    public const string PLAYER_DATA = "player_data";
    // Block Armada scoring counts far fewer points, so it keeps its own best score and the
    // old one stays as it was.
    public const string HIGH_SCORE_BLOCK_ARMADA = "high_score_block_armada";

    /// <summary>The Block Armada scoring rule and its streak (Classic only).</summary>
    public BlockArmadaScoreRules BlockArmadaRules { get; } = new BlockArmadaScoreRules();

    /// <summary>What the last move in the plain Classic earned for its clear, for showing it over the board.</summary>
    public int ClassicClearPoints { get; set; }

    /// <summary>The best score when this game began; 0 when there was none.</summary>
    public int BestToBeat { get; private set; }

    /// <summary>The best score of Pirate mode, also on screens without a ScoreManager.</summary>
    public static int PirateBest => PlayerPrefs.GetInt(HIGH_SCORE_BLOCK_ARMADA, 0);

    private static string HighScoreKey => BlockArmadaFeatures.Scoring ? HIGH_SCORE_BLOCK_ARMADA : HIGH_SCORE;

    [Header("Animated Score")]
    [Tooltip("Duration (seconds) to animate each score change from the current displayed value to the new target.")]
    [SerializeField] private float scoreAnimationDuration = 1f; // seconds per animation

    [Header("Coins")]
    [Tooltip("Every this many points awards coinsPerThreshold coins.")]
    private int scorePerCoinThreshold;
    private int coinsPerThreshold;

    private int lastAwardedThreshold;

    private Coroutine scoreCoroutine;
    private int targetScore;
    private float animationStartTime;
    private int animationStartScore;

    void Start()
    {
        GameManager.instance.OnLevelRestartedEvent += HandleOnLevelRestartedEvent;

        // Re-read score/coins thresholds whenever level data is (re)loaded, because at
        // Start() the level JSON is often not loaded yet (loaded later via scene load).
        if (AppManager.instance != null)
            AppManager.instance.OnDataLoaded += HandleOnDataLoaded;

        HandleLevelDataLoaded();
		MaxScore = BestToBeat = GetUserHighScore();
        OnMaxScoreUpdatedEvent?.Invoke(MaxScore);
    }

    void OnDestroy()
    {

		GameManager.instance.OnLevelRestartedEvent -= HandleOnLevelRestartedEvent;

        if (AppManager.instance != null)
            AppManager.instance.OnDataLoaded -= HandleOnDataLoaded;
    }

    private void HandleOnDataLoaded(LevelData levelData)
    {
        HandleLevelDataLoaded();
    }

    public void InvokeOnScoreUpdatedEvent(int score)
    {
        // In Adventure mode we do not track score or coins at all.
        if (AppManager.instance != null &&
            AppManager.instance.CurrentGameMode == AppManager.GameMode.Adventure)
            return;

        // Immediate set and cancel any running animation
        if (scoreCoroutine != null)
        {
            StopCoroutine(scoreCoroutine);
            scoreCoroutine = null;
        }

        Score = score;
        targetScore = Score;
        OnScoreUpdatedEvent?.Invoke(score);
        CheckAndAwardCoins(Score);

        if (Score > MaxScore)
        {
            MaxScore = Score;
            OnMaxScoreUpdatedEvent?.Invoke(MaxScore);
            SaveUserScore(MaxScore);
        }
    }

    public void InvokeOnMaxScoreUpdatedEvent(int maxScore)
    {
        MaxScore = maxScore;
        OnMaxScoreUpdatedEvent?.Invoke(maxScore);
    }

    // Public API: will animate the displayed score from current value to the new target over scoreAnimationDuration seconds.
    public void UpdateScore(int addedScore)
    {
        // In Adventure mode we do not update score.
        if (AppManager.instance != null &&
            AppManager.instance.CurrentGameMode == AppManager.GameMode.Adventure)
            return;

        if (addedScore <= 0)
            return;

        // accumulate target
        targetScore = Mathf.Max(targetScore, Score) + addedScore;

        // restart animation from current displayed Score toward updated target
        if (scoreCoroutine != null)
        {
            StopCoroutine(scoreCoroutine);
            scoreCoroutine = null;
        }

        animationStartScore = Score;
        animationStartTime = Time.time;
        scoreCoroutine = StartCoroutine(AnimateScoreToTarget());
        // Debug.Log($"[ScoreManager] Animating score from {animationStartScore} to {targetScore} over {scoreAnimationDuration}s");
    }

    public void AddScore(int amount)
    {
        UpdateScore(amount);
    }

    public void ResetScore()
    {
        if (scoreCoroutine != null)
        {
            StopCoroutine(scoreCoroutine);
            scoreCoroutine = null;
        }

        Score = 0;
        targetScore = 0;
        lastAwardedThreshold = 0;
        BlockArmadaRules.Reset();
        BlockArmadaSpecialBlock.ResetRun();   // a new run: special tiles start again from the third tray
        OnScoreUpdatedEvent?.Invoke(Score);
    }

    // ---- a game left in the middle (SavedGameKeeper) ----

    public void Save(SavedGame game)
    {
        game.score = FinalScore;
        game.coinSteps = lastAwardedThreshold;
        game.bestToBeat = BestToBeat;
        game.armada.streak = BlockArmadaRules.Streak;
    }

    public void Restore(SavedGame game)
    {
        lastAwardedThreshold = game.coinSteps;      // those coins were given already
        BestToBeat = game.bestToBeat;
        BlockArmadaRules.Resume(game.armada.streak);
        InvokeOnScoreUpdatedEvent(game.score);
    }

    private void CheckAndAwardCoins(int currentScore)
    {
        // In Adventure mode there are no coins rewards.
        if (AppManager.instance != null &&
            AppManager.instance.CurrentGameMode == AppManager.GameMode.Adventure)
            return;

        if (scorePerCoinThreshold <= 0)
            return;

        int currentThreshold = currentScore / scorePerCoinThreshold;
        int previousThreshold = lastAwardedThreshold;

        if (currentThreshold > previousThreshold)
        {
            int newThresholds = currentThreshold - previousThreshold;
            int coinsToAward = newThresholds * coinsPerThreshold;
            lastAwardedThreshold = currentThreshold;

            if (PlayerManeger.instance != null)
                PlayerManeger.instance.AddCoins(coinsToAward);
        }
    }

    public void UpdateMaxScore(int addedScore)
    {
        MaxScore += addedScore;
        OnMaxScoreUpdatedEvent?.Invoke(MaxScore);
    }

    // Needs to be in dedicated manager - not in score manager
    public void SavePlayerData(PlayerData playerData)
    {
        var json = JsonUtility.ToJson(playerData);
        PlayerPrefs.SetString(PLAYER_DATA, json);
    }

    // Needs to be in dedicated manager - not in score manager
    public PlayerData GetPlayerData()
    {
        if (PlayerPrefs.HasKey(PLAYER_DATA))
        {
            var json = PlayerPrefs.GetString(PLAYER_DATA);
            return JsonUtility.FromJson<PlayerData>(json);
        }
        else
            return null;
    }

    public void SaveUserScore(int score)
    {
        PlayerPrefs.SetInt(HighScoreKey, score);
        PlayerPrefs.Save();
    }

    public int GetUserHighScore()
    {
        if (PlayerPrefs.HasKey(HighScoreKey))
            return PlayerPrefs.GetInt(HighScoreKey);
        else
            return 0;
    }

    private System.Collections.IEnumerator AnimateScoreToTarget()
    {
        if (scoreAnimationDuration <= 0f)
        {
            Score = targetScore;
            OnScoreUpdatedEvent?.Invoke(Score);
            scoreCoroutine = null;
            if (Score > MaxScore)
            {
                MaxScore = Score;
                OnMaxScoreUpdatedEvent?.Invoke(MaxScore);
                SaveUserScore(MaxScore);
            }
            yield break;
        }

        while (Score != targetScore)
        {
            float t = (Time.time - animationStartTime) / scoreAnimationDuration;
            t = Mathf.Clamp01(t);

            // Interpolate and round to int for smooth counting
            float interpolated = Mathf.Lerp(animationStartScore, targetScore, t);
            int newScore = Mathf.Clamp(Mathf.RoundToInt(interpolated), animationStartScore, targetScore);

            if (newScore != Score)
            {
                Score = newScore;
                OnScoreUpdatedEvent?.Invoke(Score);

                if (Score > MaxScore)
                {
                    MaxScore = Score;
                    OnMaxScoreUpdatedEvent?.Invoke(MaxScore);
                    SaveUserScore(MaxScore);
                }
            }

            if (t >= 1f)
                break;

            yield return null;
        }

        // ensure final exact value
        Score = targetScore;
        OnScoreUpdatedEvent?.Invoke(Score);
        CheckAndAwardCoins(Score);
        if (Score > MaxScore)
        {
            MaxScore = Score;
            OnMaxScoreUpdatedEvent?.Invoke(MaxScore);
            SaveUserScore(MaxScore);
        }

        scoreCoroutine = null;
    }
	public void HandleLevelDataLoaded()
	{
	    var app = AppManager.instance;
	    if (app == null || CurentLevelData == null)
	        return;

	    // In Adventure mode we do not use score/coins thresholds at all.
	    if (app.CurrentGameMode == AppManager.GameMode.Adventure)
	        return;

	    scorePerCoinThreshold = CurentLevelData.ScorePerCoinThreshold; 
	    coinsPerThreshold = CurentLevelData.CoinsPerThreshold;
	}

	public void HandleOnLevelRestartedEvent (LevelData levelData)
    {
        Restart();
    }

    public void Restart ()
    {
        ResetScore();
        MaxScore = BestToBeat = GetUserHighScore();
        OnMaxScoreUpdatedEvent?.Invoke(MaxScore);
        targetScore = Score;
    }

}
