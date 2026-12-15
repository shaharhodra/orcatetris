using UnityEngine;

// The one place gameplay code asks whether a Block Armada feature is on.
//
// Classic is Block Armada now: every feature is always on there. Adventure always gets false,
// so it keeps playing exactly as before (it only got the new look).
public static class BlockArmadaFeatures
{
    public static bool Scoring => InClassic;
    public static bool SpecialTiles => InClassic;
    public static bool Timer => InClassic;
    public static bool Enemies => InClassic;
    public static bool ChestHold => InClassic;
    public static bool Orca => InClassic;
    public static bool TutorialCards => InClassic;
    public static bool PauseEndScreen => InClassic;
    public static bool Alerts => InClassic;

    public static bool InClassic =>
        AppManager.instance != null && AppManager.instance.CurrentGameMode == AppManager.GameMode.Classic;
}
