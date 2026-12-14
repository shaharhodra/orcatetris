using UnityEngine;

// The one place gameplay code asks whether a Block Armada feature is on.
//
// A feature is on only in Classic, and only when its Remote Config switch is on
// (RemoteConfigKeys.Ba*, all off by default). Adventure always gets false, so it
// keeps playing exactly as before. In the editor, Tools > Block Armada > Features
// can force a switch on for testing without touching the console.
public static class BlockArmadaFeatures
{
    public static bool Scoring => IsOn(RemoteConfigKeys.BaScoring);
    public static bool SpecialTiles => IsOn(RemoteConfigKeys.BaSpecialTiles);
    public static bool Timer => IsOn(RemoteConfigKeys.BaTimer);
    public static bool Enemies => IsOn(RemoteConfigKeys.BaEnemies);
    public static bool ChestHold => IsOn(RemoteConfigKeys.BaChestHold);
    public static bool Orca => IsOn(RemoteConfigKeys.BaOrca);
    public static bool TutorialCards => IsOn(RemoteConfigKeys.BaTutorialCards);
    public static bool PauseEndScreen => IsOn(RemoteConfigKeys.BaPauseEndScreen);
    public static bool Alerts => IsOn(RemoteConfigKeys.BaAlerts);

    public static bool InClassic =>
        AppManager.instance != null && AppManager.instance.CurrentGameMode == AppManager.GameMode.Classic;

    public static bool IsOn(string key)
    {
        if (!InClassic) return false;
        return GameSettings.GetBool(key) || EditorOverride(key);
    }

    // PlayerPrefs key the editor menu writes; only read in the editor.
    public static string OverridePrefKey(string key) => "ba_override_" + key;

    private static bool EditorOverride(string key)
    {
#if UNITY_EDITOR
        return PlayerPrefs.GetInt(OverridePrefKey(key), 0) == 1;
#else
        return false;
#endif
    }
}
