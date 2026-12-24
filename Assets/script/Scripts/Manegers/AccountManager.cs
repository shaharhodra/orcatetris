using System;
using System.Threading.Tasks;
using UnityEngine;
using GameCloud;

/// <summary>
/// Cross-game account: Firebase Auth (anonymous by default, upgradeable to email/password), this
/// game's own cloud save slot, and the series-wide coin wallet (GameCloud.SharedWallet) - the same
/// coin balance in every game signed into the same account (Surf Rush's AppRoot does the same).
/// Self-contained like every other manager here - put it on the same GameObject as PlayerManeger
/// and the rest in the menu scene; nothing else needs to change to wire it up.
/// </summary>
public class AccountManager : Singleton<AccountManager>
{
    [SerializeField] float cloudSyncInterval = 20f;
    [Tooltip("Nudge a still-anonymous player to save their progress, once per app session.")]
    [SerializeField] bool promptLoginIfGuest = true;
    [SerializeField] float promptLoginDelay = 2f;
    [Header("Lobby account badge (name when signed in, LOGIN for a guest)")]
    [SerializeField] bool showAccountBadge = true;
    [SerializeField] Vector2 badgeAnchor = new Vector2(0f, 1f);
    [SerializeField] Vector2 badgeOffset = new Vector2(30f, -30f);
    [SerializeField] Vector2 badgeSize = new Vector2(420f, 90f);

    static bool promptedThisSession;

    const string GameId = "orcatetris";

    FirebaseService firebase;
    CloudSaveService<PlayerManeger.PlayerProgressData> cloud;
    SharedWallet wallet;

    bool pushing;
    float nextSync;
    float nextWalletSync;
    const float WalletSyncInterval = 3f; // earned coins reach the other games within seconds
    long lastPushedTicks;

    public static bool IsReady { get; private set; }
    public static bool IsAnonymousAccount => instance == null || instance.firebase == null || instance.firebase.IsAnonymous;
    public static FirebaseService Firebase => instance != null ? instance.firebase : null;

    /// <summary>Pushes coin changes to the series-wide wallet and pulls coins earned in the other games.</summary>
    public static Task<bool> SyncWalletAsync() => instance != null && instance.wallet != null ? instance.wallet.SyncAsync() : Task.FromResult(false);

    /// <summary>Upgrades the current guest to a real account, keeping local progress (same uid).</summary>
    public static async Task<AuthResult> SignUpWithEmailAsync(string email, string password)
    {
        if (instance == null) return AuthResult.Fail("not_ready");
        var result = await instance.firebase.SignUpWithEmailAsync(email, password);
        if (result.Success)
        {
            await instance.wallet.SyncAsync();
            AccountBadge.Refresh();
        }
        return result;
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
            await instance.wallet.SyncAsync(); // the guest's coins move into the account's wallet
            AccountBadge.Refresh();
        }
        return result;
    }

    /// <summary>
    /// Logs out and continues as a new guest. Coins are flushed to the account's wallet first (fails with
    /// "coins_unsynced" when offline so nothing is lost); the guest starts at 0 coins. Level progress stays.
    /// </summary>
    public static async Task<AuthResult> SignOutAsync()
    {
        if (instance == null || instance.firebase == null || !instance.firebase.IsReady) return AuthResult.Fail("not_ready");
        if (instance.firebase.IsAnonymous) return AuthResult.Ok();

        if (!await instance.wallet.FlushAsync()) return AuthResult.Fail("coins_unsynced");
        await instance.PushIfDirtyAsync();

        var result = await instance.firebase.SignOutAsync();
        if (result.Success)
        {
            instance.wallet.ResetAfterSignOut();
            _ = instance.wallet.SyncAsync(); // listen to the guest's (empty) wallet
            AccountBadge.Refresh();
        }
        return result;
    }

    /// <summary>Renames the player in every game (profiles/{uid}). Returns null on success, else a user-facing error.</summary>
    public static async Task<string> RenameAsync(string name)
    {
        if (instance == null || IsAnonymousAccount) return "Log in first.";
        string error = await AccountNames.SaveProfileNameAsync(instance.firebase, name);
        if (error == null && AccountNames.IsValidName(name, out var cleaned, out _)) AccountBadge.SetName(cleaned);
        return error;
    }

    async void Start()
    {
        firebase = new FirebaseService();
        cloud = new CloudSaveService<PlayerManeger.PlayerProgressData>(firebase, GameId);
        wallet = new SharedWallet(firebase, PlayerManeger.instance.Wallet);
        wallet.Synced += _ => PlayerManeger.instance.OnWalletSynced();
        if (showAccountBadge) AccountBadge.Ensure(badgeAnchor, badgeOffset, badgeSize);

#if UNITY_EDITOR
        // Played as a new player (NewPlayerTrial): the account on this computer stays out of it.
        if (NewPlayerTrial.Active)
        {
            IsReady = true;
            await PromptGuestAsync();
            return;
        }
#endif
        bool ok = await firebase.InitAsync();
        if (!ok)
        {
            IsReady = true;
            return;
        }

        var cloudData = await cloud.LoadAsync();
        Merge(cloudData);
        await wallet.SyncAsync();

        lastPushedTicks = PlayerManeger.instance.PlayerProgress.UpdatedAtUtcTicks;
        IsReady = true;

        await PromptGuestAsync();
    }

    async Task PromptGuestAsync()
    {
        if (!promptLoginIfGuest || promptedThisSession || !IsAnonymousAccount) return;
        promptedThisSession = true;
        await Task.Delay((int)(promptLoginDelay * 1000));
        if (this != null && IsAnonymousAccount) LoginPopupController.Show();
    }

    void Merge(PlayerManeger.PlayerProgressData cloudData)
    {
        if (cloudData == null) return;
        var local = PlayerManeger.instance.PlayerProgress;
        if (cloudData.UpdatedAtUtcTicks <= local.UpdatedAtUtcTicks) return;

        // Coins are NOT merged here: they come from the shared wallet (SharedWallet.SyncAsync).
        local.HighestUnlockedLevel = Mathf.Max(cloudData.HighestUnlockedLevel, local.HighestUnlockedLevel);
        local.DisplayLevel = Mathf.Max(cloudData.DisplayLevel, local.DisplayLevel);
        local.LastBonusDate = cloudData.LastBonusDate;
        local.LastLoginStreakDate = cloudData.LastLoginStreakDate;
        local.LoginStreak = Math.Max(cloudData.LoginStreak, local.LoginStreak);
        PlayerManeger.instance.SavePlayerProgress();
    }

    void Update()
    {
        if (!IsReady || firebase == null || !firebase.IsReady) return;
        if (PlayerManeger.instance.PlayerProgress.WalletPending != 0 && Time.unscaledTime >= nextWalletSync)
        {
            nextWalletSync = Time.unscaledTime + WalletSyncInterval;
            _ = wallet.SyncAsync();
        }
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

    void OnApplicationPause(bool paused)
    {
        if (!IsReady || wallet == null) return;
        _ = wallet.SyncAsync(); // pausing: push coins; resuming: pick up coins earned in the other games
        if (paused) _ = PushIfDirtyAsync();
    }

    void OnApplicationQuit()
    {
        wallet?.StopListening();
        _ = PushIfDirtyAsync();
    }
}
