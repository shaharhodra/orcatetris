using System.Collections.Generic;

/// <summary>
/// Every Remote Config key the game reads, with the default it falls back to.
///
/// This is the single source of truth, and the defaults here are load-bearing in two ways. They
/// are what <c>SetDefaultsAsync</c> registers, so a failed or throttled fetch — or a completely
/// empty console, which is the current state — resolves to them instead of to zero. And because
/// every default is set to the value the game already ships with, adding Remote Config changes no
/// behaviour by itself: the console starts out saying exactly what the build already does, and
/// only diverges when somebody deliberately changes a value.
///
/// Note that "the value the game ships with" is often NOT the C# field initializer — Unity
/// serializes overrides into the scene. The numbers below were read out of
/// <c>Assets/Scenes/gameScene.unity</c> where the field is a <c>[SerializeField]</c>, not out of
/// the class. <c>RemoteConfigDefaultsMatchShippedBehaviour</c> in the test suite pins that down so
/// the two can't drift apart silently.
///
/// Keys are flat rather than bundled into one JSON blob (which is what the old <c>GameConfig</c>
/// key did). Firebase Conditions and A/B Testing target individual parameters, so a blob makes it
/// impossible to run an experiment on a single value or to roll one back on its own.
/// </summary>
public static class RemoteConfigKeys
{
    // ---- Ads ------------------------------------------------------------------------------
    // The unit IDs default to Google's test units, which is what the build currently loads. That
    // means no revenue until they are switched in the console — deliberate, so internal testing
    // can't rack up invalid traffic on the real units and get the AdMob account flagged. Flipping
    // to production is a console change, not a build.
    public const string AdsEnabled = "ads_enabled";
    public const string AdsInterstitialUnitIdAndroid = "ads_interstitial_unit_id_android";
    public const string AdsRewardedUnitIdAndroid = "ads_rewarded_unit_id_android";
    public const string AdsInterstitialUnitIdIos = "ads_interstitial_unit_id_ios";
    public const string AdsRewardedUnitIdIos = "ads_rewarded_unit_id_ios";
    public const string AdsInterstitialCooldownSeconds = "ads_interstitial_cooldown_seconds";
    public const string AdsInterstitialMinLevelEnds = "ads_interstitial_min_level_ends";

    // Google's public test unit IDs. Safe to hammer, never pay out.
    public const string TestInterstitialUnitId = "ca-app-pub-3940256099942544/1033173712";
    public const string TestRewardedUnitId = "ca-app-pub-3940256099942544/5224354917";

    // ---- Adventure difficulty curves -------------------------------------------------------
    public const string AdvDifficultyCeiling = "adv_difficulty_ceiling";
    public const string AdvDifficultySaturationLevel = "adv_difficulty_saturation_level";
    public const string AdvInLevelDifficultyPeak = "adv_in_level_difficulty_peak";
    public const string AdvSizeSaturationLevel = "adv_size_saturation_level";
    public const string AdvTargetFloor = "adv_target_floor";
    public const string AdvTargetCeiling = "adv_target_ceiling";
    public const string AdvFillFloor = "adv_fill_floor";
    public const string AdvFillCeiling = "adv_fill_ceiling";
    public const string AdvMinPerType = "adv_min_per_type";
    public const string AdvFirstGeneratedLevel = "adv_first_generated_level";

    // Deliberately absent: a key for how many hand-authored levels precede generated ones.
    // AppManager holds it as a private const and GameManager holds a second copy of the same
    // value, so exposing it would mean either wiring one and silently leaving the other stale, or
    // untangling those two near-duplicate managers first. A console key that moves one of two
    // copies is worse than no key at all — the setting would appear to work and then not.

    // ---- Tray selection --------------------------------------------------------------------
    public const string TrayJackpotReliefFill = "tray_jackpot_relief_fill";
    public const string TrayMinSafeAnchors = "tray_min_safe_anchors";
    public const string TrayRobustAnchorCap = "tray_robust_anchor_cap";

    // ---- Gifts ------------------------------------------------------------------------------
    public const string GiftEnabled = "gift_enabled";
    public const string GiftCooldownRefillsClassic = "gift_cooldown_refills_classic";
    public const string GiftAdventureScale = "gift_adventure_scale";
    public const string GiftAdventureCooldownRefills = "gift_adventure_cooldown_refills";

    // ---- Classic difficulty and scoring ----------------------------------------------------
    public const string ClassicScoreForMaxDifficulty = "classic_score_for_max_difficulty";
    public const string ClassicRandomInitialShapes = "classic_random_initial_shapes";
    // The plain Classic's scoring (Pirate mode scores with the ba_* rules instead).
    public const string ScorePerPlacedCell = "score_per_placed_cell";
    public const string ScorePerClearedCell = "score_per_cleared_cell";
    public const string ClassicComboStep = "classic_combo_step"; // added to a clear's multiplier for each clearing move in a row (0.1 = 10%)
    public const string ClassicComboMaxSteps = "classic_combo_max_steps"; // most combo steps that count
    public const string ClassicBoardClearBonus = "classic_board_clear_bonus"; // points for emptying the whole board

    // ---- Revive and economy ------------------------------------------------------------------
    public const string ReviveMaxPerRun = "revive_max_per_run";
    public const string ReviveCountdownSeconds = "revive_countdown_seconds";
    public const string NoMovesReviveDelay = "no_moves_revive_delay";
    public const string DailyBonusEnabled = "daily_bonus_enabled";
    public const string DailyBonusMinLevels = "daily_bonus_min_levels";
    public const string DailyBonusMaxLevels = "daily_bonus_max_levels";

    // ---- Operations --------------------------------------------------------------------------
    // Both of these currently ship ENABLED (the scene overrides the false in code), so the
    // defaults here deliberately turn them off — the one place this schema intentionally changes
    // shipped behaviour, because per-refill Debug.Log on a release build is a real frame cost.
    public const string DebugLogShapeSelection = "debug_log_shape_selection";
    // Named for GridPlacer, which is what it actually silences. There is a separate PlaceManager
    // class with its own debugLogs flag; conflating the two in the key name would have sent
    // whoever flipped it looking at the wrong logs.
    public const string DebugLogGridPlacer = "debug_log_grid_placer";

    // ---- Board and drag ----------------------------------------------------------------------
    // Board size applies to Classic only (Adventure levels are built for 8x8). It is read when the
    // board is built, so a change shows from the next game. Drag values apply to every mode.
    public const string ClassicBoardWidth = "classic_board_width"; // columns on the Classic board
    public const string ClassicBoardHeight = "classic_board_height"; // rows on the Classic board
    public const string LayoutBoardWidth = "layout_board_width";        // share of the screen width the board fills (0 = old fit)
    public const string LayoutBoardTop = "layout_board_top";            // board top, in game px from the top of a 195x422 screen
    public const string DragLiftMin = "drag_lift_min";                   // world units the piece sits above the finger at first
    public const string DragLiftMax = "drag_lift_max";                   // ...and at most, after dragging up
    public const string DragLiftRangePixels = "drag_lift_range_pixels";  // screen px of upward drag to reach the max lift
    public const string DragSideMax = "drag_side_max";                   // extra sideways lead, in world units
    public const string DragSideRangePixels = "drag_side_range_pixels";  // screen px of sideways drag to reach it
    public const string DragTrayScale = "drag_tray_scale";               // piece size in the tray (1 = board size)
    public const string DragHeldScale = "drag_held_scale";               // piece size while held
    public const string DragPickUpSeconds = "drag_pick_up_seconds";      // grow / shrink time when picked up or let go
    public const string DragReturnSeconds = "drag_return_seconds";       // time to slide back to the tray after a bad drop (0 = jump back)
    public const string DragSettleSeconds = "drag_settle_seconds";       // time for a dropped piece to slide the last bit into its cells (0 = jump there)
    public const string MobileFrameRate = "mobile_frame_rate";           // frames per second on phones (Unity's own default there is 30)
    public const string DragFollowGain = "drag_follow_gain";             // piece travel per px of finger travel (1 = glued to the finger, 1.3 = a little ahead of it)
    public const string DragStartPixels = "drag_start_pixels";           // finger travel before a drag starts (lower = the piece reacts sooner)

    // ---- Block Armada rules (Classic) ----------------------------------------------------------
    public const string BaClockSeconds = "ba_clock_seconds"; // the clock's full time, in seconds
    public const string BaWaveSeconds = "ba_wave_seconds"; // seconds of play per wave
    public const string BaMaxWave = "ba_max_wave";                       // 0-based: 5 means waves 1 to 6
    public const string BaDrainPerWave = "ba_drain_per_wave"; // each wave the clock runs this much faster (0.15 = 15%)
    public const string BaSecondsPerLine = "ba_seconds_per_line"; // seconds added for each cleared line
    public const string BaBoardClearSeconds = "ba_board_clear_seconds"; // seconds added for clearing the whole board
    public const string BaHourglassSeconds = "ba_hourglass_seconds"; // seconds the hourglass adds

    public const string BaPointsPerPlacedCell = "ba_points_per_placed_cell"; // points per block placed
    public const string BaLineBase = "ba_line_base"; // points for a line (times lines squared: 2 lines at once = 4x)
    public const string BaStreakStep = "ba_streak_step"; // streak multiplier gained per streak step
    public const string BaMaxStreakSteps = "ba_max_streak_steps"; // most streak steps that count
    public const string BaPointsPerExtraCell = "ba_points_per_extra_cell"; // points per block a special clears beyond the lines
    public const string BaBoardClearBonus = "ba_board_clear_bonus"; // bonus for clearing the whole board

    public const string BaFirstPirateAt = "ba_first_pirate_at"; // seconds of play before the first pirate shot
    public const string BaPirateGapMin = "ba_pirate_gap_min"; // seconds between pirate shots: at least this...
    public const string BaPirateGapRandom = "ba_pirate_gap_random"; // ...plus up to this much at random
    public const string BaFirstSharkAt = "ba_first_shark_at"; // seconds of play before the first shark
    public const string BaSharkGapMin = "ba_shark_gap_min"; // seconds between sharks: at least this...
    public const string BaSharkGapRandom = "ba_shark_gap_random"; // ...plus up to this much at random
    public const string BaSharkRetry = "ba_shark_retry"; // no room for a shark: seconds before it tries again
    public const string BaWaveSpeedUp = "ba_wave_speed_up";              // each wave shortens enemy gaps by this fraction
    public const string BaShotFiresAfter = "ba_shot_fires_after"; // seconds from the warning to the shot
    public const string BaShotLandsAfter = "ba_shot_lands_after"; // seconds from the warning to the hit (more than fires-after)
    public const string BaChainMinGems = "ba_chain_min_gems"; // blocks on the board needed for a chain shot
    public const string BaChainChance = "ba_chain_chance"; // chance a shot is chains rather than a cannonball (0-1)
    public const string BaSharkMinGems = "ba_shark_min_gems"; // blocks on the board needed for a shark
    public const string BaBlockedPoints = "ba_blocked_points"; // points for each shot the player blocks
    public const string BaBiteSeconds = "ba_bite_seconds"; // seconds a shark bite takes off the clock

    public const string BaForceChestTray = "ba_force_chest_tray"; // trays without a chest before one is forced
    public const string BaFirstSpecialTray = "ba_first_special_tray"; // first tray that can hold special tiles
    public const string BaSpecialChance = "ba_special_chance"; // chance a tray gets a special tile (0-1)
    public const string BaOrcaFirstLetterTray = "ba_orca_first_letter_tray"; // first tray that can hold an A letter
    public const string BaOrcaForceLetterTray = "ba_orca_force_letter_tray"; // trays without a letter before one is forced
    public const string BaOrcaLetterChance = "ba_orca_letter_chance"; // chance a tray gets an A letter (0-1)
    public const string BaOrcaPointsPerBlock = "ba_orca_points_per_block"; // points per block the orca eats
    public const string BaOrcaStrikeBonus = "ba_orca_strike_bonus"; // bonus for an orca strike
    public const string BaAlertSeconds = "ba_alert_seconds"; // how long an alert banner stays
    public const string BaCloseCallSeconds = "ba_close_call_seconds"; // clock seconds left that count as a close call
    public const string BaTutorialMinShow = "ba_tutorial_min_show"; // seconds after a tutorial card appears before a tap can close it
    public const string BaNewPerGame = "ba_new_per_game"; // most tiles and enemies a player meets for the first time in one game
    public const string BaNewGapSeconds = "ba_new_gap_seconds"; // seconds of play between one new thing and the next
    public const string BaKindsPerGame = "ba_kinds_per_game"; // most kinds of power-ups in one game (there are 7)
    public const string BaDemoMinShow = "ba_demo_min_show"; // seconds a finger demonstration stays before a tap can close it

    /// <summary>
    /// The values a key may take. A fetched value outside its range is ignored (the default is
    /// kept and a warning logged), so one typo in the console can't break the game for everyone.
    /// </summary>
    public static readonly Dictionary<string, (double min, double max)> Ranges = new Dictionary<string, (double min, double max)>
    {
        { AdsInterstitialCooldownSeconds, (0, 3600) },
        { AdsInterstitialMinLevelEnds, (0, 100) },
        { AdvDifficultyCeiling, (0, 100) },
        { AdvDifficultySaturationLevel, (1, 1000) },
        { AdvInLevelDifficultyPeak, (0, 100) },
        { AdvSizeSaturationLevel, (1, 1000) },
        { AdvTargetFloor, (1, 500) },
        { AdvTargetCeiling, (1, 500) },
        { AdvFillFloor, (0, 64) },
        { AdvFillCeiling, (0, 64) },
        { AdvMinPerType, (0, 50) },
        { AdvFirstGeneratedLevel, (1, 1000) },
        { TrayJackpotReliefFill, (0, 1) },
        { TrayMinSafeAnchors, (0, 64) },
        { TrayRobustAnchorCap, (0, 64) },
        { GiftCooldownRefillsClassic, (0, 100) },
        { GiftAdventureScale, (0, 1) },
        { GiftAdventureCooldownRefills, (0, 100) },
        { ClassicScoreForMaxDifficulty, (1, 100000000) },
        { ClassicRandomInitialShapes, (0, 10) },
        { ScorePerPlacedCell, (0, 10000) },
        { ScorePerClearedCell, (0, 10000) },
        { ClassicComboStep, (0, 5) },
        { ClassicComboMaxSteps, (0, 100) },
        { ClassicBoardClearBonus, (0, 1000000) },
        { ReviveMaxPerRun, (0, 20) },
        { ReviveCountdownSeconds, (1, 60) },
        { NoMovesReviveDelay, (0, 60) },
        { DailyBonusMinLevels, (0, 50) },
        { DailyBonusMaxLevels, (0, 50) },

        { ClassicBoardWidth, (5, 12) },
        { ClassicBoardHeight, (5, 12) },
        { LayoutBoardWidth, (0, 1) },
        { LayoutBoardTop, (20, 300) },
        { DragLiftMin, (0, 5) },
        { DragLiftMax, (0, 8) },
        { DragLiftRangePixels, (1, 5000) },
        { DragSideMax, (0, 5) },
        { DragSideRangePixels, (1, 5000) },
        { DragTrayScale, (0.1, 2) },
        { DragHeldScale, (0.1, 2) },
        { DragPickUpSeconds, (0, 2) },
        { DragReturnSeconds, (0, 2) },
        { DragSettleSeconds, (0, 1) },
        { MobileFrameRate, (30, 120) },
        { DragFollowGain, (0.5, 3) },
        { DragStartPixels, (0, 50) },

        { BaClockSeconds, (5, 600) },
        { BaWaveSeconds, (5, 600) },
        { BaMaxWave, (0, 20) },
        { BaDrainPerWave, (0, 2) },
        { BaSecondsPerLine, (0, 60) },
        { BaBoardClearSeconds, (0, 120) },
        { BaHourglassSeconds, (0, 120) },
        { BaPointsPerPlacedCell, (0, 1000) },
        { BaLineBase, (0, 10000) },
        { BaStreakStep, (0, 10) },
        { BaMaxStreakSteps, (0, 50) },
        { BaPointsPerExtraCell, (0, 1000) },
        { BaBoardClearBonus, (0, 100000) },
        { BaFirstPirateAt, (0, 3600) },
        { BaPirateGapMin, (1, 600) },
        { BaPirateGapRandom, (0, 600) },
        { BaFirstSharkAt, (0, 3600) },
        { BaSharkGapMin, (1, 600) },
        { BaSharkGapRandom, (0, 600) },
        { BaSharkRetry, (0.5, 120) },
        { BaWaveSpeedUp, (0, 0.12) },
        { BaShotFiresAfter, (0.1, 10) },
        { BaShotLandsAfter, (0.1, 10) },
        { BaChainMinGems, (0, 64) },
        { BaChainChance, (0, 1) },
        { BaSharkMinGems, (0, 64) },
        { BaBlockedPoints, (0, 10000) },
        { BaBiteSeconds, (0, 120) },
        { BaForceChestTray, (1, 100) },
        { BaFirstSpecialTray, (0, 100) },
        { BaSpecialChance, (0, 1) },
        { BaOrcaFirstLetterTray, (0, 100) },
        { BaOrcaForceLetterTray, (1, 100) },
        { BaOrcaLetterChance, (0, 1) },
        { BaOrcaPointsPerBlock, (0, 10000) },
        { BaOrcaStrikeBonus, (0, 100000) },
        { BaAlertSeconds, (0.3, 10) },
        { BaCloseCallSeconds, (0, 60) },
        { BaTutorialMinShow, (0, 5) },
        { BaNewPerGame, (1, 20) },
        { BaNewGapSeconds, (0, 600) },
        { BaKindsPerGame, (1, 7) },
        { BaDemoMinShow, (0, 6) },
    };

    /// <summary>
    /// Registered with Firebase via <c>SetDefaultsAsync</c>. Also what every getter falls back to,
    /// so the game behaves identically whether the fetch succeeded, failed, or was throttled.
    /// </summary>
    public static Dictionary<string, object> BuildDefaults()
    {
        return new Dictionary<string, object>
        {
            // Ads
            { AdsEnabled, true },
            { AdsInterstitialUnitIdAndroid, TestInterstitialUnitId },
            { AdsRewardedUnitIdAndroid, TestRewardedUnitId },
            { AdsInterstitialUnitIdIos, TestInterstitialUnitId },
            { AdsRewardedUnitIdIos, TestRewardedUnitId },
            // 0 = no gating, matching today's behaviour where an interstitial fires on every
            // level end, every fail, and every Classic loss with nothing in between.
            { AdsInterstitialCooldownSeconds, 0L },
            { AdsInterstitialMinLevelEnds, 0L },

            // Adventure curves — mirror AdventureLevelCurves
            { AdvDifficultyCeiling, 75L },
            { AdvDifficultySaturationLevel, 65L },
            { AdvInLevelDifficultyPeak, 90L },
            { AdvSizeSaturationLevel, 150L },
            { AdvTargetFloor, 12L },
            { AdvTargetCeiling, 45L },
            { AdvFillFloor, 8L },
            { AdvFillCeiling, 18L },
            { AdvMinPerType, 3L },
            { AdvFirstGeneratedLevel, 4L },

            // Tray selection — mirror TraySelectionCore
            { TrayJackpotReliefFill, 0.45d },
            { TrayMinSafeAnchors, 3L },
            { TrayRobustAnchorCap, 12L },

            // Gifts — ShapeTrayManager
            { GiftEnabled, true },
            { GiftCooldownRefillsClassic, 3L },
            { GiftAdventureScale, 0.35d },
            { GiftAdventureCooldownRefills, 6L },

            // Classic difficulty.
            { ClassicScoreForMaxDifficulty, 500000d },
            { ClassicRandomInitialShapes, 2L },
            { ScorePerPlacedCell, 10L },     // 1 and 2 in code, 10 and 100 in the scene: the scene wins
            { ScorePerClearedCell, 100L },
            { ClassicComboStep, 0.1d },
            { ClassicComboMaxSteps, 10L },   // so at most double
            { ClassicBoardClearBonus, 4000L },   // five lines' worth, as in Pirate mode

            // Revive and economy. noMovesReviveDelay is 0.7 in code, 5 in the scene.
            { ReviveMaxPerRun, 3L },
            { ReviveCountdownSeconds, 5d },
            { NoMovesReviveDelay, 5d },
            { DailyBonusEnabled, true },
            { DailyBonusMinLevels, 1L },
            { DailyBonusMaxLevels, 3L },

            // Operations
            { DebugLogShapeSelection, false },
            { DebugLogGridPlacer, false },

            // Board and drag. Drag moves the piece 1:1 with the finger, a steady lift above it
            // (it used to add up to 1.5 sideways and 2 more up as the finger moved: too jumpy).
            { ClassicBoardWidth, 8L },
            { ClassicBoardHeight, 8L },
            { LayoutBoardWidth, 0.94d },
            { LayoutBoardTop, 92d },
            { DragLiftMin, 1d },
            { DragLiftMax, 1d },
            { DragLiftRangePixels, 600d },
            { DragSideMax, 0d },
            { DragSideRangePixels, 600d },
            { DragTrayScale, 0.65d },
            { DragHeldScale, 1d },
            { DragPickUpSeconds, 0.15d },
            { DragReturnSeconds, 0.18d },
            { DragSettleSeconds, 0.09d },
            { MobileFrameRate, 60L },
            { DragFollowGain, 1.3d },
            { DragStartPixels, 3d },

            // Block Armada rules: as in the HTML game.
            { BaClockSeconds, 60d },
            { BaWaveSeconds, 30d },
            { BaMaxWave, 5L },
            { BaDrainPerWave, 0.15d },
            { BaSecondsPerLine, 3d },
            { BaBoardClearSeconds, 5d },
            { BaHourglassSeconds, 10d },
            { BaPointsPerPlacedCell, 1L },
            { BaLineBase, 10L },
            { BaStreakStep, 0.5d },
            { BaMaxStreakSteps, 5L },
            { BaPointsPerExtraCell, 3L },
            { BaBoardClearBonus, 50L },
            { BaFirstPirateAt, 45d },
            { BaPirateGapMin, 24d },
            { BaPirateGapRandom, 10d },
            { BaFirstSharkAt, 80d },
            { BaSharkGapMin, 45d },
            { BaSharkGapRandom, 15d },
            { BaSharkRetry, 5d },
            { BaWaveSpeedUp, 0.08d },
            { BaShotFiresAfter, 1.5d },
            { BaShotLandsAfter, 2.15d },
            { BaChainMinGems, 8L },
            { BaChainChance, 0.4d },
            { BaSharkMinGems, 4L },
            { BaBlockedPoints, 20L },
            { BaBiteSeconds, 10d },
            { BaForceChestTray, 7L },
            { BaFirstSpecialTray, 3L },
            { BaSpecialChance, 0.25d },
            { BaOrcaFirstLetterTray, 6L },
            { BaOrcaForceLetterTray, 10L },
            { BaOrcaLetterChance, 0.15d },
            { BaOrcaPointsPerBlock, 20L },
            { BaOrcaStrikeBonus, 100L },
            { BaAlertSeconds, 2.1d },
            { BaCloseCallSeconds, 6d },
            { BaTutorialMinShow, 1.2d },
            { BaNewPerGame, 2L },
            { BaNewGapSeconds, 40d },
            { BaKindsPerGame, 4L },
            { BaDemoMinShow, 2d },
        };
    }
}
