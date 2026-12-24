using System.IO;
using UnityEditor;
using UnityEngine;

// Creates and fills Assets/themes/BlockArmada/Resources/BA_Decor.asset with the
// ship animation frames from the art pack, so nobody has to drag 16 sprites by
// hand. Runs after every script reload and only writes when something is missing.
[InitializeOnLoad]
public static class BlockArmadaDecorBuilder
{
    private const string Folder = "Assets/themes/BlockArmada/Resources";
    private const string AssetPath = Folder + "/" + BlockArmadaDecor.ResourcePath + ".asset";
    private const string Ships = "Assets/art/BlockArmada/png/ships/";
    private const string Background = "Assets/art/BlockArmada/png/backgrounds/game_background_clean.png";
    private const string ThemesFolder = "Assets/themes/BlockArmada";
    private const string Png = "Assets/art/BlockArmada/png/";
    private const string Ui = Png + "ui/";
    private const string Boards = "Assets/art/BlockArmada/png/board/boards/";

    // In the order BlockArmadaDecor.gemShine keeps them.
    private static readonly string[] Gems =
    {
        "gem_red", "gem_cyan", "gem_yellow", "gem_purple", "gem_green",
        "gem_wave_theme_1", "gem_wave_theme_2", "gem_wave_theme_3", "gem_wave_theme_4", "gem_wave_theme_5"
    };

    static BlockArmadaDecorBuilder()
    {
        EditorApplication.delayCall += Build;
        // Also right before entering Play, in case Play was pressed before the
        // delayed call above got a chance to run.
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode) Build();
        };
    }

    [MenuItem("Tools/Block Armada/Rebuild Decor Asset")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) return;

        LinkBackgrounds();

        Sprite[] hero = LoadFrames(Ships, "hero_ship", 8);
        Sprite[] pirate = LoadFrames(Ships, "pirate_ship", 8);
        if (hero == null || pirate == null) return;      // art not imported yet

        var decor = AssetDatabase.LoadAssetAtPath<BlockArmadaDecor>(AssetPath);
        if (decor == null)
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            decor = ScriptableObject.CreateInstance<BlockArmadaDecor>();
            AssetDatabase.CreateAsset(decor, AssetPath);
        }

        string before = EditorJsonUtility.ToJson(decor);

        decor.heroShip = hero;
        decor.pirateShip = pirate;

        decor.homeButton = LoadSprite(Ui + "buttons/button_home_square.png");
        decor.settingsButton = LoadSprite(Ui + "buttons/button_settings_wheel.png");
        decor.hudBox = LoadSprite(Ui + "hud/hud_box_blank.png");
        decor.starIcon = LoadSprite(Ui + "hud/star_score.png");
        decor.coinIcon = LoadSprite(Ui + "icons/icon_coin.png");
        decor.clockIcon = LoadSprite(Ui + "icons/icon_clock_hud.png");
        decor.timeBarEmpty = LoadSprite(Ui + "time_bar/time_bar_empty.png");
        decor.timeBarFull = LoadSprite(Ui + "time_bar/time_bar_green_full.png");

        decor.homeBackground = LoadSprite(Png + "backgrounds/home_background.png");
        decor.homeSea = LoadFrames(Png + "backgrounds/", "home_sea", 32);
        decor.heroShipHome = LoadFrames(Ships, "hero_ship_home", 8);
        decor.pirateShipHome = LoadFrames(Ships, "pirate_ship_home", 8);
        decor.titleBlock = LoadSprite(Png + "title/title_block.png");
        decor.titleArmada = LoadSprite(Png + "title/title_armada.png");
        decor.buttonEndless = LoadSprite(Ui + "buttons/button_endless.png");
        decor.buttonStory = LoadSprite(Ui + "buttons/button_story_mode_locked.png");

        var gems = new System.Collections.Generic.List<Sprite>();
        foreach (string gem in Gems)
        {
            Sprite[] frames = LoadFrames(Png + "board/gems/", gem, 16);
            if (frames != null) gems.AddRange(frames);
        }
        if (gems.Count == Gems.Length * 16) decor.gemShine = gems.ToArray();

        string specials = Png + "board/special/";
        decor.specialBomb = LoadFrames(specials, "special_powder_keg", 16);
        decor.specialAnchor = LoadFrames(specials, "special_anchor", 16);
        decor.specialTide = LoadFrames(specials, "special_tide", 16);
        decor.specialStar = LoadFrames(specials, "special_starfish", 16);
        decor.specialHourglass = LoadFrames(specials, "special_hourglass", 16);
        decor.specialShark = LoadFrames(specials, "special_shark", 16);
        decor.specialCannonShot = LoadFrames(specials, "special_cannon_shot", 16);
        decor.chainOverlay = LoadSprite(Png + "board/chain_overlay.png");
        decor.specialChest = LoadFrames(specials, "special_treasure_chest", 16);
        decor.dockChestClosed = LoadSprite(Png + "board/dock_chest_closed.png");
        decor.dockChestOpen = LoadSprite(Png + "board/dock_chest_open.png");
        decor.specialOrcaA1 = LoadFrames(specials, "special_orca_letter_o", 16);
        decor.specialOrcaA2 = LoadFrames(specials, "special_orca_letter_r", 16);
        decor.specialOrcaA3 = LoadFrames(specials, "special_orca_letter_c", 16);
        decor.orcaBig = LoadSprite(Png + "orca/orca_big.png");
        decor.orcaFront = LoadSprite(Png + "orca/orca_front.png");
        decor.orcaButtonIcon = LoadSprite(Png + "orca/orca_button_icon.png");
        decor.orcaSwim = LoadSprite(Png + "orca/orca_swim.png");
        decor.orcaFin = LoadSprite(Png + "orca/orca_fin.png");
        decor.orcaFrontSmall = LoadSprite(Png + "orca/orca_front_small.png");
        decor.buttonRed = LoadSprite(Png + "ui/buttons/blank/button_blank_red_h26.png");
        decor.buttonSlate = LoadSprite(Png + "ui/buttons/blank/button_blank_slate_h26.png");
        decor.panelCard = LoadSprite(Png + "ui/panels/panel_pause.png");
        decor.badgeNewPower = LoadSprite(Png + "ui/panels/badge_new_power.png");
        decor.badgeWatchOut = LoadSprite(Png + "ui/panels/badge_watch_out.png");
        decor.panelEnd = LoadSprite(Png + "ui/panels/panel_end.png");
        decor.panelPause = LoadSprite(Png + "ui/panels/panel_pause.png");
        decor.badgeSunk = LoadSprite(Png + "ui/panels/badge_sunk.png");
        decor.cardStats = LoadSprite(Png + "ui/panels/card_stats.png");
        decor.cardScore = LoadSprite(Png + "ui/panels/card_score.png");
        decor.buttonPlayAgain = LoadSprite(Png + "ui/buttons/button_play_again.png");
        decor.buttonRestart = LoadSprite(Png + "ui/buttons/button_restart.png");
        decor.buttonResume = LoadSprite(Png + "ui/buttons/button_resume.png");
        decor.buttonHomeEnd = LoadSprite(Png + "ui/buttons/button_home_end.png");
        decor.buttonGreen = LoadSprite(Png + "ui/buttons/blank/button_blank_green_h22.png");
        decor.buttonBlue = LoadSprite(Png + "ui/buttons/blank/button_blank_blue_h22.png");
        decor.iconClock = LoadSprite(Png + "ui/icons/icon_clock.png");
        decor.iconCombo = LoadSprite(Png + "ui/icons/icon_combo.png");
        decor.iconPower = LoadSprite(Png + "ui/icons/icon_power.png");
        decor.iconSkull = LoadSprite(Png + "ui/icons/icon_skull.png");
        decor.pirateHatDanger = LoadSprite(Png + "ui/time_bar/pirate_hat_danger_eyes.png");
        decor.pirateHat = LoadSprite(Png + "ui/time_bar/pirate_hat.png");
        decor.lobbyBackground = LoadSprite(Background);
        decor.lobbySlot = LoadSprite(Png + "board/slots/board_slot_wave_1.png");
        decor.lobbyGemDone = LoadSprite(Png + "board/gems/gem_yellow/gem_yellow_00.png");
        decor.lobbyGemCurrent = LoadSprite(Png + "board/gems/gem_cyan/gem_cyan_00.png");
        decor.iconLock = LoadSprite(Png + "ui/icons/icon_lock.png");
        decor.iconPlay = LoadSprite(Png + "ui/icons/icon_play.png");
        decor.gemStone = LoadSprite(Png + "board/gems/gem_stone.png");
        decor.splashBackground = LoadSprite(Png + "splash/splash_background.png");
        decor.splashLogo = LoadSprite(Png + "splash/splash_logo.png");
        decor.splashFin = LoadSprite(Png + "splash/splash_fin.png");

        if (EditorJsonUtility.ToJson(decor) == before) return;
        EditorUtility.SetDirty(decor);
        AssetDatabase.SaveAssets();
        Debug.Log("[Block Armada] Decor asset updated: " + AssetPath);
    }

    // Points every Block Armada theme at the clean game background (the one
    // without a board painted into it), resolving the sprite through the asset
    // database so the reference is always the one Unity actually imported.
    private static void LinkBackgrounds()
    {
        var bg = AssetDatabase.LoadAssetAtPath<Sprite>(Background);
        if (bg == null)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(Background);
            var found = new System.Text.StringBuilder();
            foreach (var a in all) found.Append(a == null ? "null" : a.GetType().Name + " '" + a.name + "'").Append(", ");
            Debug.LogWarning("[Block Armada] Clean background sprite not found at " + Background +
                             ". Assets at that path: " + (all.Length == 0 ? "none" : found.ToString()));
            return;
        }
        foreach (string guid in AssetDatabase.FindAssets("t:ThemeData", new[] { ThemesFolder }))
        {
            var theme = AssetDatabase.LoadAssetAtPath<ThemeData>(AssetDatabase.GUIDToAssetPath(guid));
            if (theme == null) continue;

            bool changed = false;
            if (theme.backgroundSprite != bg)
            {
                theme.backgroundSprite = bg;
                changed = true;
            }

            // Each wave gets its own empty board as the frame behind the cells.
            int wave = System.Array.IndexOf(WaveThemes, theme.name) + 1;
            Sprite frame = wave > 0 ? LoadSprite($"{Boards}board_empty_wave_{wave}.png") : null;
            if (frame != null && theme.boardFrameSprite != frame)
            {
                theme.boardFrameSprite = frame;
                changed = true;
            }

            if (!changed) continue;
            EditorUtility.SetDirty(theme);
            Debug.Log("[Block Armada] Background and board linked on theme " + theme.name);
        }
        AssetDatabase.SaveAssets();
    }

    // The themes in the game's wave order (1 Open Sea ... 6 Ice Waters).
    private static readonly string[] WaveThemes =
        { "BA_OpenSea", "BA_GoldenSea", "BA_CoralReef", "BA_EmeraldBay", "BA_AmethystDeep", "BA_IceWaters" };

    private static Sprite LoadSprite(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogWarning("[Block Armada] Sprite not found: " + path);
        return s;
    }

    // Frames named folder/name/name_00.png, name_01.png ...; null if any is missing.
    private static Sprite[] LoadFrames(string folder, string name, int count)
    {
        var frames = new Sprite[count];
        for (int i = 0; i < count; i++)
        {
            frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}{name}/{name}_{i:00}.png");
            if (frames[i] == null)
            {
                Debug.LogWarning($"[Block Armada] Frame not found: {folder}{name}/{name}_{i:00}.png");
                return null;
            }
        }
        return frames;
    }
}
