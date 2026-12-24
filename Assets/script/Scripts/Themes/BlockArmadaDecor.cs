using UnityEngine;

// The Block Armada scenery that sits on top of the background: the two ships.
// The asset lives in a Resources folder so it can be found at runtime without
// a scene reference; the editor fills its frames automatically
// (BlockArmadaDecorBuilder).
[CreateAssetMenu(fileName = "BA_Decor", menuName = "Themes/Block Armada Decor")]
public class BlockArmadaDecor : ScriptableObject
{
    public const string ResourcePath = "BA_Decor";

    [Tooltip("Our ship, top left of the game screen: 8 frames of 78x87 game pixels.")]
    public Sprite[] heroShip;

    [Tooltip("The pirate ship, top right of the game screen: 8 frames of 76x77 game pixels.")]
    public Sprite[] pirateShip;

    [Tooltip("Seconds per frame of the ship animation.")]
    public float frameTime = 0.11f;

    [Header("HUD")]
    public Sprite homeButton;      // ui/buttons/button_home_square
    public Sprite settingsButton;  // ui/buttons/button_settings_wheel (a ship's wheel)
    public Sprite hudBox;          // ui/hud/hud_box_blank
    public Sprite starIcon;        // ui/hud/star_score
    public Sprite coinIcon;        // ui/icons/icon_coin
    public Sprite clockIcon;       // ui/icons/icon_clock_hud
    public Sprite timeBarEmpty;    // ui/time_bar/time_bar_empty
    public Sprite timeBarFull;     // ui/time_bar/time_bar_green_full

    [Header("Home screen")]
    public Sprite homeBackground;  // backgrounds/home_background
    public Sprite[] homeSea;       // backgrounds/home_sea, 32 frames of 120 ms
    public Sprite[] heroShipHome;  // ships/hero_ship_home, 8 frames of 110 ms
    public Sprite[] pirateShipHome;// ships/pirate_ship_home, 8 frames of 130 ms
    public Sprite titleBlock;      // title/title_block
    public Sprite titleArmada;     // title/title_armada
    public Sprite buttonEndless;   // ui/buttons/button_endless
    public Sprite buttonStory;     // ui/buttons/button_story_mode_locked

    [Header("Gems (board/gems, 16 frames of 90 ms each: red, cyan, yellow, purple, green, then waves 2 to 6)")]
    public Sprite[] gemShine;

    [Header("Special tiles (board/special, 16 frames each)")]
    public Sprite[] specialBomb;     // special_powder_keg
    public Sprite[] specialAnchor;   // special_anchor
    public Sprite[] specialTide;     // special_tide
    public Sprite[] specialStar;     // special_starfish
    public Sprite[] specialHourglass;// special_hourglass
    public Sprite[] specialShark;    // special_shark
    public Sprite[] specialCannonShot;// special_cannon_shot: the skull ball, aimed and landed
    public Sprite chainOverlay;      // board/chain_overlay
    public Sprite[] specialChest;    // special_treasure_chest
    public Sprite dockChestClosed;   // board/dock_chest_closed: the save box, holding a piece
    public Sprite dockChestOpen;     // board/dock_chest_open: the save box, empty
    public Sprite[] specialOrcaA1;   // special_orca_letter_o: the first A tile
    public Sprite[] specialOrcaA2;   // special_orca_letter_r: the second
    public Sprite[] specialOrcaA3;   // special_orca_letter_c: the third
    public Sprite orcaBig;           // orca/orca_big: the strike
    public Sprite orcaFront;         // orca/orca_front: the call
    public Sprite orcaButtonIcon;    // orca/orca_button_icon
    public Sprite orcaSwim;          // orca/orca_swim: waiting in the sea
    public Sprite orcaFin;           // orca/orca_fin: the shark's fin round a gem
    public Sprite orcaFrontSmall;    // orca/orca_front_small: her wink goodbye
    public Sprite buttonRed;         // ui/buttons/blank/button_blank_red_h26 (9-slice)
    public Sprite buttonSlate;       // ui/buttons/blank/button_blank_slate_h26 (9-slice)
    public Sprite panelCard;         // ui/panels/panel_pause: the tutorial card
    public Sprite badgeNewPower;     // ui/panels/badge_new_power
    public Sprite badgeWatchOut;     // ui/panels/badge_watch_out
    public Sprite panelEnd;          // ui/panels/panel_end: the end screen
    public Sprite panelPause;        // ui/panels/panel_pause: the pause screen
    public Sprite badgeSunk;         // ui/panels/badge_sunk
    public Sprite cardStats;         // ui/panels/card_stats
    public Sprite cardScore;         // ui/panels/card_score
    public Sprite buttonPlayAgain;   // ui/buttons/button_play_again
    public Sprite buttonRestart;     // ui/buttons/button_restart
    public Sprite buttonResume;      // ui/buttons/button_resume
    public Sprite buttonHomeEnd;     // ui/buttons/button_home_end
    public Sprite buttonGreen;       // ui/buttons/blank/button_blank_green_h22 (9-slice)
    public Sprite buttonBlue;        // ui/buttons/blank/button_blank_blue_h22 (9-slice)
    public Sprite iconClock, iconCombo, iconPower, iconSkull;   // ui/icons
    public Sprite pirateHatDanger;   // ui/time_bar/pirate_hat_danger_eyes: the hat in the porthole when time runs low
    public Sprite pirateHat;         // ui/time_bar/pirate_hat: the same hat, eyes dark
    public Sprite lobbyBackground;   // backgrounds/game_background_clean: behind the Adventure lobby
    public Sprite lobbySlot;         // board/slots/board_slot_wave_1: a locked level
    public Sprite lobbyGemDone;      // board/gems/gem_yellow_00: a finished level
    public Sprite lobbyGemCurrent;   // board/gems/gem_cyan_00: the level to play
    public Sprite iconLock, iconPlay;// ui/icons
    public Sprite gemStone;          // board/gems/gem_stone: a gem turned to stone at the end of a run

    [Header("Opening screen (png/splash)")]
    public Sprite splashBackground;
    public Sprite splashLogo;        // ORCAAA!
    public Sprite splashFin;

    public Sprite[] SpecialFrames(BlockArmadaSpecial type)
    {
        switch (type)
        {
            case BlockArmadaSpecial.Bomb: return specialBomb;
            case BlockArmadaSpecial.Anchor: return specialAnchor;
            case BlockArmadaSpecial.Tide: return specialTide;
            case BlockArmadaSpecial.Star: return specialStar;
            case BlockArmadaSpecial.Hourglass: return specialHourglass;
            case BlockArmadaSpecial.Shark: return specialShark;
            case BlockArmadaSpecial.Skull: return specialCannonShot;
            case BlockArmadaSpecial.Chest: return specialChest;
            case BlockArmadaSpecial.OrcaA1: return specialOrcaA1;
            case BlockArmadaSpecial.OrcaA2: return specialOrcaA2;
            case BlockArmadaSpecial.OrcaA3: return specialOrcaA3;
            default: return null;
        }
    }

    private static BlockArmadaDecor cached;
    public static BlockArmadaDecor Load()
    {
        if (cached == null) cached = Resources.Load<BlockArmadaDecor>(ResourcePath);
        return cached;
    }
}
