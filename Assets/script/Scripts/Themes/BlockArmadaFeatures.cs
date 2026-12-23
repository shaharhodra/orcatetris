using UnityEngine;

// The one place gameplay code asks whether a Block Armada feature is on.
//
// Every feature is on in Pirate mode (Classic chosen with the PIRATE MODE button), and off in the
// plain Classic and in Adventure, which play as they always did; they only have the new look.
public static class BlockArmadaFeatures
{
    public static bool Scoring => InPirate;
    public static bool SpecialTiles => InPirate;
    public static bool Timer => InPirate;
    public static bool Enemies => InPirate;
    public static bool ChestHold => InPirate;
    public static bool Orca => InPirate;
    public static bool TutorialCards => InPirate;
    public static bool PauseEndScreen => InPirate;
    public static bool Alerts => InPirate;

    public static bool InClassic =>
        AppManager.instance != null && AppManager.instance.CurrentGameMode == AppManager.GameMode.Classic;

    /// <summary>Every block on the board uses one colour (plain Classic, Remote Config ba_mono_board). In Pirate mode pieces keep their own.</summary>
    public static bool MonoBoard => InClassic && !InPirate && GameSettings.GetBool(RemoteConfigKeys.BaMonoBoard);

    /// <summary>Classic, in Pirate mode.</summary>
    public static bool InPirate => InClassic && AppManager.instance.PirateMode;
}
