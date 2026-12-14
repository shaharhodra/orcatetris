using UnityEditor;
using UnityEngine;

// Tools > Block Armada > Features: force a Block Armada feature on in the editor,
// for testing it without changing Remote Config. Builds never read these.
public static class BlockArmadaFeatureMenu
{
    private const string Root = "Tools/Block Armada/Features/";

    [MenuItem(Root + "Scoring")] private static void Scoring() => Toggle(RemoteConfigKeys.BaScoring);
    [MenuItem(Root + "Scoring", true)] private static bool ScoringCheck() => Check(Root + "Scoring", RemoteConfigKeys.BaScoring);

    [MenuItem(Root + "Special Tiles")] private static void Special() => Toggle(RemoteConfigKeys.BaSpecialTiles);
    [MenuItem(Root + "Special Tiles", true)] private static bool SpecialCheck() => Check(Root + "Special Tiles", RemoteConfigKeys.BaSpecialTiles);

    [MenuItem(Root + "Timer and Levels")] private static void Timer() => Toggle(RemoteConfigKeys.BaTimer);
    [MenuItem(Root + "Timer and Levels", true)] private static bool TimerCheck() => Check(Root + "Timer and Levels", RemoteConfigKeys.BaTimer);

    [MenuItem(Root + "Enemies")] private static void Enemies() => Toggle(RemoteConfigKeys.BaEnemies);
    [MenuItem(Root + "Enemies", true)] private static bool EnemiesCheck() => Check(Root + "Enemies", RemoteConfigKeys.BaEnemies);

    [MenuItem(Root + "Chest and Hold")] private static void Chest() => Toggle(RemoteConfigKeys.BaChestHold);
    [MenuItem(Root + "Chest and Hold", true)] private static bool ChestCheck() => Check(Root + "Chest and Hold", RemoteConfigKeys.BaChestHold);

    [MenuItem(Root + "Orca Strike")] private static void Orca() => Toggle(RemoteConfigKeys.BaOrca);
    [MenuItem(Root + "Orca Strike", true)] private static bool OrcaCheck() => Check(Root + "Orca Strike", RemoteConfigKeys.BaOrca);

    [MenuItem(Root + "Tutorial Cards")] private static void Tutorial() => Toggle(RemoteConfigKeys.BaTutorialCards);
    [MenuItem(Root + "Tutorial Cards", true)] private static bool TutorialCheck() => Check(Root + "Tutorial Cards", RemoteConfigKeys.BaTutorialCards);

    [MenuItem(Root + "Pause and End Screen")] private static void Pause() => Toggle(RemoteConfigKeys.BaPauseEndScreen);
    [MenuItem(Root + "Pause and End Screen", true)] private static bool PauseCheck() => Check(Root + "Pause and End Screen", RemoteConfigKeys.BaPauseEndScreen);

    [MenuItem(Root + "Alert Banners")] private static void Alerts() => Toggle(RemoteConfigKeys.BaAlerts);
    [MenuItem(Root + "Alert Banners", true)] private static bool AlertsCheck() => Check(Root + "Alert Banners", RemoteConfigKeys.BaAlerts);

    [MenuItem(Root + "All On", false, 100)]
    private static void AllOn() { foreach (var k in RemoteConfigKeys.BlockArmadaFeatureKeys) Set(k, true); }

    [MenuItem(Root + "All Off", false, 101)]
    private static void AllOff() { foreach (var k in RemoteConfigKeys.BlockArmadaFeatureKeys) Set(k, false); }

    [MenuItem(Root + "Test: Specials On Every Tray", false, 200)]
    private static void EveryTray()
    {
        bool on = PlayerPrefs.GetInt(BlockArmadaSpecialBlock.TestEveryTrayPref, 0) != 1;
        PlayerPrefs.SetInt(BlockArmadaSpecialBlock.TestEveryTrayPref, on ? 1 : 0);
        PlayerPrefs.Save();
        Debug.Log($"[BlockArmada] Specials on every tray (test): {(on ? "ON" : "off")}");
    }

    [MenuItem(Root + "Test: Specials On Every Tray", true)]
    private static bool EveryTrayCheck()
    {
        Menu.SetChecked(Root + "Test: Specials On Every Tray", PlayerPrefs.GetInt(BlockArmadaSpecialBlock.TestEveryTrayPref, 0) == 1);
        return true;
    }

    // Play mode only, in the Adventure lobby: shows or hides the daily gift popup with "+2", to see
    // its look. Display only: no levels are granted and the day's gift is not used.
    [MenuItem(Root + "Test: Preview Lobby Gift", false, 205)]
    private static void PreviewLobbyGift()
    {
        var gift = Application.isPlaying ? Object.FindFirstObjectByType<GiftPopupController>(FindObjectsInactive.Include) : null;
        if (gift == null)
        {
            Debug.Log("[BlockArmada] Enter Play mode in the Adventure lobby first.");
            return;
        }
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var root = typeof(GiftPopupController).GetField("popupRoot", flags)?.GetValue(gift) as GameObject;
        var reward = typeof(GiftPopupController).GetField("rewardText", flags)?.GetValue(gift) as TMPro.TextMeshProUGUI;
        if (root == null) return;
        bool show = !root.activeSelf || root.transform.localScale.x < 0.5f;
        if (reward != null) reward.text = "+2";
        root.SetActive(show);
        root.transform.localScale = show ? Vector3.one : Vector3.zero;
    }

    private static int fxPreview;

    // Play mode only: plays the next special tile's effect (keg, anchor, tide, hourglass, starfish,
    // treasure, A) on a board cell, to see it without lining the tile up. Effects only: nothing
    // is cleared or scored.
    [MenuItem(Root + "Test: Play Next Special Effect", false, 204)]
    private static void PlayNextSpecialEffect()
    {
        var board = Application.isPlaying ? Object.FindFirstObjectByType<GridBoard>() : null;
        if (board == null)
        {
            Debug.Log("[BlockArmada] Enter Play mode in Classic first.");
            return;
        }
        BlockArmadaSpecial[] all = { BlockArmadaSpecial.Bomb, BlockArmadaSpecial.Anchor, BlockArmadaSpecial.Tide,
            BlockArmadaSpecial.Hourglass, BlockArmadaSpecial.Star, BlockArmadaSpecial.Chest, BlockArmadaSpecial.OrcaA1 };
        BlockArmadaSpecial type = all[fxPreview++ % all.Length];
        var cell = new Vector2Int(3, 2);
        BlockArmadaSpecialBlock.RaiseFired(type, cell, board.GridToWorld(cell));
        Debug.Log("[BlockArmada] Effect: " + type);
    }

    private static int popupPreview;

    // Play mode only: shows the Adventure popups one after another (start, failed, complete, none)
    // so their look can be checked without playing a level to its end. Shows them only; it runs
    // none of their logic.
    [MenuItem(Root + "Test: Preview Adventure Popups", false, 203)]
    private static void PreviewAdventurePopups()
    {
        if (!Application.isPlaying)
        {
            Debug.Log("[BlockArmada] Enter Play mode in an Adventure level first.");
            return;
        }
        System.Type[] types = { typeof(AdventureLevelStartPopup), typeof(AdventureLevelFailPopup), typeof(AdventureLevelCompletePopup) };
        popupPreview = (popupPreview + 1) % (types.Length + 1);
        for (int i = 0; i < types.Length; i++)
        {
            Object p = Object.FindFirstObjectByType(types[i], FindObjectsInactive.Include);
            if (p == null) continue;
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var root = types[i].GetField("popupRoot", flags)?.GetValue(p) as GameObject;
            var overlay = types[i].GetField("overlay", flags)?.GetValue(p) as UnityEngine.UI.Image;
            var panel = types[i].GetField("popupPanel", flags)?.GetValue(p) as RectTransform;
            bool show = popupPreview == i + 1;
            if (root != null) root.SetActive(show);
            if (panel != null)
            {
                panel.localScale = Vector3.one;
                var cg = panel.GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = 1f;
            }
            if (show && overlay != null)
            {
                overlay.gameObject.SetActive(true);
                Color c = overlay.color;
                c.a = 0.75f;
                overlay.color = c;
            }
        }
        if (popupPreview == 0)
        {
            var anyOverlay = Object.FindFirstObjectByType<AdventureLevelFailPopup>(FindObjectsInactive.Include);
            var o = anyOverlay == null ? null : typeof(AdventureLevelFailPopup).GetField("overlay",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(anyOverlay) as UnityEngine.UI.Image;
            if (o != null) o.gameObject.SetActive(false);
        }
        Debug.Log("[BlockArmada] Popup preview: " + (popupPreview == 0 ? "none" : types[popupPreview - 1].Name));
    }

    [MenuItem(Root + "Test: Reset Tutorial Cards", false, 202)]
    private static void ResetTutorialCards()
    {
        PlayerPrefs.DeleteKey(BlockArmadaTutorial.SeenPref);
        PlayerPrefs.Save();
        Debug.Log("[BlockArmada] Tutorial cards reset: each shows again the next time it comes up.");
    }

    [MenuItem(Root + "Test: Enemies Early", false, 201)]
    private static void EnemiesEarly()
    {
        bool on = PlayerPrefs.GetInt(BlockArmadaEnemies.TestEarlyPref, 0) != 1;
        PlayerPrefs.SetInt(BlockArmadaEnemies.TestEarlyPref, on ? 1 : 0);
        PlayerPrefs.Save();
        Debug.Log($"[BlockArmada] Enemies early (test): {(on ? "ON" : "off")}");
    }

    [MenuItem(Root + "Test: Enemies Early", true)]
    private static bool EnemiesEarlyCheck()
    {
        Menu.SetChecked(Root + "Test: Enemies Early", PlayerPrefs.GetInt(BlockArmadaEnemies.TestEarlyPref, 0) == 1);
        return true;
    }

    private static bool IsSet(string key) => PlayerPrefs.GetInt(BlockArmadaFeatures.OverridePrefKey(key), 0) == 1;

    private static void Toggle(string key) => Set(key, !IsSet(key));

    private static void Set(string key, bool on)
    {
        PlayerPrefs.SetInt(BlockArmadaFeatures.OverridePrefKey(key), on ? 1 : 0);
        PlayerPrefs.Save();
        Debug.Log($"[BlockArmada] {key} forced {(on ? "ON" : "off")} in the editor.");
    }

    private static bool Check(string path, string key)
    {
        Menu.SetChecked(path, IsSet(key));
        return true;
    }
}
