using System.Collections;
using UnityEngine;

// SoundManager – Singleton for global SFX control
// Uses the generic Singleton<T> base class already in the project.
public class SoundManager : MonoBehaviour
{
    public static SoundManager instance;

    [Header("Audio Sources")]
    [SerializeField] private AudioSource audioSource;

    [Header("Background Music")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioClip backgroundMusicClip;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;

    [Header("UI / Shapes")]
    [SerializeField] private AudioClip clickShapeClip;      // לחיצה על צורה
    [SerializeField] private AudioClip placeShapeClip;      // הנחה של צורה על הלוח
    [SerializeField] private AudioClip impressivePlacementClip; // הצבה מרשימה של צורה גדולה/מתנה שבקושי נכנסה

    [Header("Combos")]
    [SerializeField] private AudioClip combo1Clip;          // מחיקה של שורה/עמודה אחת
    [SerializeField] private AudioClip combo2Clip;          // מחיקה של 2
    [SerializeField] private AudioClip combo3Clip;          // מחיקה של 3
    [SerializeField] private AudioClip combo4Clip;          // מחיקה של 4
    [SerializeField] private AudioClip combo5PlusClip;      // מחיקה של 5+

    [Header("Line Clear")]
    [SerializeField] private AudioClip lineClearClip;       // פירוק שורה
    [SerializeField] private AudioClip lineClearPossibleClip; // יש אפשרות להוריד שורה (לפני שהיא נמחקת בפועל)
    [SerializeField] private AudioClip boardClearedClip;    // סיום/ניקוי מלא של הגריד

    [Header("Game Flow")]
    [SerializeField] private AudioClip gameStartClip;       // תחילת משחק
    [SerializeField] private AudioClip levelCompleteClip;   // סיום שלב בהצלחה
    [SerializeField] private AudioClip gameOverClip;        // הפסד
    [SerializeField] private AudioClip nextLevelClip;       // מעבר לשלב הבא

    [Header("Target Symbols")]
    [SerializeField] private AudioClip symbolGrowClip;          // סמל גדל (scale up)
    [SerializeField] private AudioClip symbolReachedTargetClip; // סמל מגיע למטרה

    [Header("Coins")]
    [SerializeField] private AudioClip coinsClip;           // מטבעות עולות

    [Header("Popups")]
    [SerializeField] private AudioClip amazingPopupClip;    // פופאפ מדהים

    [Header("Buttons")]
    [SerializeField] private AudioClip buttonClickClip;     // לחיצה על כפתור (הגדרות, ניווט וכו')

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        if (SettingsManager.instance != null)
            SettingsManager.instance.OnMusicEnabledChanged += HandleMusicEnabledChanged;

        StartCoroutine(MusicUnlessThePlayerHasOther(askAgain: false));
    }

    // Back from another app, where the player may have started or stopped music of their own.
    private void OnApplicationPause(bool paused)
    {
        if (!paused && musicStarted) StartCoroutine(MusicUnlessThePlayerHasOther(askAgain: true));
    }

    private bool musicStarted, checkingOtherMusic;

    // The player's own music app goes before the game's music; the other sounds stay. Turning MUSIC on
    // in the settings plays the game's music all the same.
    private IEnumerator MusicUnlessThePlayerHasOther(bool askAgain)
    {
        if (checkingOtherMusic) yield break;
        checkingOtherMusic = true;
        bool wanted = SettingsManager.instance == null || SettingsManager.instance.MusicEnabled && SettingsManager.instance.SoundEnabled;
        if (wanted && (askAgain || !OtherMusic.Asked)) yield return OtherMusic.Check();
        checkingOtherMusic = false;
        musicStarted = true;
        if (wanted && OtherMusic.Playing) StopBackgroundMusic();
        else PlayBackgroundMusic();
    }

    private void OnDestroy()
    {
        if (checkingOtherMusic) OtherMusic.EndCheck();     // the scene closed in the middle of it
        if (SettingsManager.instance != null)
            SettingsManager.instance.OnMusicEnabledChanged -= HandleMusicEnabledChanged;
    }

    private void HandleMusicEnabledChanged(bool isEnabled)
    {
        if (isEnabled)
            PlayBackgroundMusic();
        else
            StopBackgroundMusic();
    }

    // ===== Background Music =====

    public void PlayBackgroundMusic()
    {
        AudioClip music = PirateAudio.Clip("music");
        if (music == null) music = backgroundMusicClip;
        if (musicSource == null || music == null)
            return;

        if (SettingsManager.instance != null && !SettingsManager.instance.MusicEnabled)
            return;

        if (musicSource.isPlaying && musicSource.clip == music)
            return;

        musicSource.clip = music;
        musicSource.loop = true;
        musicSource.volume = musicVolume;

        if (!musicSource.isPlaying)
            musicSource.Play();
    }

    public void StopBackgroundMusic()
    {
        if (musicSource != null && musicSource.isPlaying)
            musicSource.Stop();
    }

    private void PlayClip(AudioClip clip, float volume = 1f)
    {
        if (clip == null || audioSource == null)
            return;

        audioSource.PlayOneShot(clip, volume);
    }

    // The pirate sound of this name, or the clip set in the scene when there is none.
    private void PlayPirate(string pirateName, AudioClip sceneClip, float volume = 1f)
    {
        AudioClip pirate = PirateAudio.Clip(pirateName);
        PlayClip(pirate != null ? pirate : sceneClip, volume);
    }

    // ===== Public API =====

    /// <summary>The pirate says a big word (COMBO 2, GREAT!, AMAZING!...). Words without a line stay silent.</summary>
    public void SayWord(string word)
    {
        string voice = PirateAudio.VoiceFor(word);
        if (voice != null) PlayClip(PirateAudio.Clip(voice));
    }

    public void PlayClickShape()
    {
        PlayPirate("pick", clickShapeClip);
    }

    public void PlayPlaceShape()
    {
        PlayPirate("place", placeShapeClip);
    }

    public void PlayImpressivePlacement()
    {
        VibrationManager.instance?.VibrateSoftly();
        // The old cheer is a voice too, and would talk over the pirate.
        if (PirateAudio.Clip("voice_combo") == null) PlayClip(impressivePlacementClip);
    }

    public void PlayCombo(int clearedLines)
    {
        // The guns and the pirate's voice say it (PlayLineClear, SayWord).
        if (clearedLines <= 0 || PirateAudio.Clip("voice_combo") != null)
            return;

        if (clearedLines == 1)
        {
            PlayClip(combo1Clip);
        }
        else if (clearedLines == 2)
        {
            PlayClip(combo2Clip);
        }
        else if (clearedLines == 3)
        {
            PlayClip(combo3Clip);
        }
        else if (clearedLines == 4)
        {
            PlayClip(combo4Clip);
        }
        else
        {
            PlayClip(combo5PlusClip);
        }

       // Debug.Log($"Playing combo sound for {clearedLines} lines cleared.");
    }

    public void PlayLineClear(int lines = 1)
    {
        VibrationManager.instance?.VibrateSoftly();
        PlayPirate(PirateAudio.GunsFor(lines), lineClearClip);
    }

    public void PlayLineClearPossible()
    {
        PlayPirate("hint", lineClearPossibleClip);
    }

    public void PlayBoardCleared()
    {
        VibrationManager.instance?.VibrateSoftly();
        PlayPirate("broadside", boardClearedClip);
    }

    public void PlayGameStart()
    {
        PlayPirate("bell", gameStartClip);
    }

    public void PlayLevelComplete()
    {
        PlayPirate("level_complete", levelCompleteClip);
    }

    public void PlayGameOver()
    {
        PlayPirate("game_over", gameOverClip);
    }

    public void PlayNextLevel()
    {
        PlayPirate("next_level", nextLevelClip);
    }

    // 0 for a pirate clip: it plays at its own pitch, not stretched to the animation.
    public float SymbolGrowClipLength => PirateAudio.Clip("symbol_grow") != null ? 0f : symbolGrowClip != null ? symbolGrowClip.length : 0f;
    public float SymbolReachedTargetClipLength => PirateAudio.Clip("symbol_reached") != null ? 0f : symbolReachedTargetClip != null ? symbolReachedTargetClip.length : 0f;

    public void PlaySymbolGrow(float pitch = 1f)
    {
        VibrationManager.instance?.VibrateSoftly();

        AudioClip clip = PirateAudio.Clip("symbol_grow");
        if (clip == null) clip = symbolGrowClip;
        if (clip == null || audioSource == null)
            return;

        float prevPitch = audioSource.pitch;
        audioSource.pitch = pitch;
        audioSource.PlayOneShot(clip);
        audioSource.pitch = prevPitch;
    }

    public void PlaySymbolReachedTarget(float pitch = 1f)
    {
        VibrationManager.instance?.VibrateSoftly();

        AudioClip clip = PirateAudio.Clip("symbol_reached");
        if (clip == null) clip = symbolReachedTargetClip;
        if (clip == null || audioSource == null)
            return;

        float prevPitch = audioSource.pitch;
        audioSource.pitch = pitch;
        audioSource.PlayOneShot(clip);
        audioSource.pitch = prevPitch;
    }

    public void PlayCoins()
    {
        PlayPirate("coins", coinsClip);
    }

    public void PlayAmazingPopup()
    {
        PlayPirate("good_news", amazingPopupClip);
    }

    public void PlayButtonClick()
    {
        VibrationManager.instance?.Vibrate();
        PlayPirate("button", buttonClickClip);
    }

    // גנרי – אם תרצה להשמיע קליפ ספציפי מבחוץ
    public void PlaySfx(AudioClip clip, float volume = 1f)
    {
        PlayClip(clip, volume);
    }
}
