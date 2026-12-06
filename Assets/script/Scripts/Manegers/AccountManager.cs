using System;
using System.Threading.Tasks;
using UnityEngine;
using GameCloud;

/// <summary>
/// Cross-game account: Firebase Auth (anonymous by default, upgradeable to email/password) plus
/// this game's own cloud save slot and the small cross-game SharedProfile (points that carry over
/// to other games on the same Firebase project - Surf Rush's AppRoot follows the same pattern).
/// Self-contained like every other manager here - put it on the same GameObject as PlayerManeger
/// and the rest in the menu scene; nothing else needs to change to wire it up.
/// </summary>
public class AccountManager : Singleton<AccountManager>
{
    [SerializeField] float cloudSyncInterval = 20f;
    [Tooltip("How many coins convert into 1 shared point (the cross-game currency in SharedProfile).")]
    [SerializeField] int coinsPerSharedPoint = 10;
    [Tooltip("Nudge a still-anonymous player to save their progress, once per app session.")]
    [SerializeField] bool promptLoginIfGuest = true;
    [SerializeField] float promptLoginDelay = 2f;

    static bool promptedThisSession;

    const string GameId = "orcatetris";

    FirebaseService firebase;
    CloudSaveService<PlayerManeger.PlayerProgressData> cloud;
    SharedProfileService sharedProfileService;
    SharedProfile sharedProfile = new SharedProfile();

    bool pushing;
    bool pushingShared;
    float nextSync;
    long lastPushedTicks;

    public static bool IsReady { get; private set; }
    public static bool IsAnonymousAccount => instance == null || instance.firebase == null || instance.firebase.IsAnonymous;
    public static SharedProfile SharedProfile => instance != null ? instance.sharedProfile : null;
    public static FirebaseService Firebase => instance != null ? instance.firebase : null;

    /// <summary>Upgrades the current guest to a real account, keeping local progress (same uid).</summary>
    public static Task<AuthResult> SignUpWithEmailAsync(string email, string password)
    {
        return instance != null ? instance.firebase.SignUpWithEmailAsync(email, password) : Task.FromResult(AuthResult.Fail("not_ready"));
    }

    /// <summary>Signs into an existing account (e.g. on a new device) and pulls its cloud progress in, merging by most-recent.</summary>
    public static async Task<AuthResult> SignInWithEmailAsync(string email, string password)
    {
        if (instance == null) return AuthResult.Fail("not_ready");
        var result = await instance.firebase.SignInWithEmailAsync(email, password);
        if (result.Success)
        {
            var cloudData = await instance.cloud.LoadAsync();
            instance.Merge(cloudData);

            var shared = await instance.sharedProfileService.LoadAsync();
            if (shared != null) { shared.Sanitize(); instance.sharedProfile = shared; }
        }
        return result;
    }

    /// <summary>Converts this game's coins into the cross-game shared points, at coinsPerSharedPoint per point.</summary>
    public static async Task<bool> ConvertCoinsToSharedPoints(int coins)
    {
        if (instance == null || coins <= 0) return false;
        var self = instance;
        int rate = Mathf.Max(1, self.coinsPerSharedPoint);
        int points = coins / rate;
        if (points <= 0) return false;

        var data = PlayerManeger.instance.PlayerProgress;
        int spend = points * rate;
        if (data.Coins < spend) return false;

        data.Coins -= spend;
        PlayerManeger.instance.SavePlayerProgress();

        self.sharedProfile.sharedPoints += points;
        self.sharedProfile.updatedAtUtcTicks = DateTime.UtcNow.Ticks;
        await self.PushSharedProfileAsync();
        return true;
    }

    async void Start()
    {
        firebase = new FirebaseService();
        cloud = new CloudSaveService<PlayerManeger.PlayerProgressData>(firebase, GameId);
        sharedProfileService = new SharedProfileService(firebase);

        bool ok = await firebase.InitAsync();
        if (!ok)
        {
            IsReady = true;
            return;
        }

        var cloudData = await cloud.LoadAsync();
        Merge(cloudData);

        var shared = await sharedProfileService.LoadAsync();
        if (shared != null)
        {
            shared.Sanitize();
            sharedProfile = shared;
        }
        else
        {
            // First time this account is seen anywhere - seed the shared profile.
            sharedProfile.updatedAtUtcTicks = DateTime.UtcNow.Ticks;
            await PushSharedProfileAsync();
        }

        lastPushedTicks = PlayerManeger.instance.PlayerProgress.UpdatedAtUtcTicks;
        IsReady = true;

        if (promptLoginIfGuest && !promptedThisSession && IsAnonymousAccount)
        {
            promptedThisSession = true;
            await Task.Delay((int)(promptLoginDelay * 1000));
            if (this != null && IsAnonymousAccount) LoginPopupController.Show();
        }
    }

    void Merge(PlayerManeger.PlayerProgressData cloudData)
    {
        if (cloudData == null) return;
        var local = PlayerManeger.instance.PlayerProgress;
        if (cloudData.UpdatedAtUtcTicks <= local.UpdatedAtUtcTicks) return;

        local.HighestUnlockedLevel = Mathf.Max(cloudData.HighestUnlockedLevel, local.HighestUnlockedLevel);
        local.Coins = Mathf.Max(cloudData.Coins, local.Coins);
        local.DisplayLevel = Mathf.Max(cloudData.DisplayLevel, local.DisplayLevel);
        local.LastBonusDate = cloudData.LastBonusDate;
        local.LastLoginStreakDate = cloudData.LastLoginStreakDate;
        local.LoginStreak = Math.Max(cloudData.LoginStreak, local.LoginStreak);
        PlayerManeger.instance.SavePlayerProgress();
    }

    void Update()
    {
        if (!IsReady || firebase == null || !firebase.IsReady) return;
        if (Time.unscaledTime < nextSync) return;
        nextSync = Time.unscaledTime + cloudSyncInterval;
        _ = PushIfDirtyAsync();
    }

    async Task PushIfDirtyAsync()
    {
        if (pushing) return;
        var data = PlayerManeger.instance.PlayerProgress;
        if (data.UpdatedAtUtcTicks == lastPushedTicks) return;

        pushing = true;
        long ticks = data.UpdatedAtUtcTicks;
        try { if (await cloud.SaveAsync(data)) lastPushedTicks = ticks; }
        finally { pushing = false; }
    }

    async Task PushSharedProfileAsync()
    {
        if (pushingShared) return;
        pushingShared = true;
        try { await sharedProfileService.SaveAsync(sharedProfile); }
        finally { pushingShared = false; }
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) _ = PushIfDirtyAsync();
    }

    void OnApplicationQuit()
    {
        _ = PushIfDirtyAsync();
    }
}
