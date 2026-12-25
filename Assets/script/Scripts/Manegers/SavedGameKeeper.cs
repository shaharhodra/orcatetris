using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Keeps the game being played, so that a player who goes to another game, home, or out of the app
/// comes back to the same board, pieces, score and time. A game starts over only when it was lost
/// (or won, in Adventure), or when the player presses RESTART.
///
/// It is written after every piece, on the way out of the scene and when the app goes to the
/// background. The board, the tray and Adventure's targets ask for the save while the scene is being
/// set up; the rest is put back once all of them are there. GridController adds this to the scene.
/// </summary>
public class SavedGameKeeper : MonoBehaviour
{
    public const string ClassicKey = "saved_game_classic", PirateKey = "saved_game_pirate", AdventureKey = "saved_game_adventure";
    // The scene's Start calls, and those of the parts BlockArmadaHud adds, are over by then.
    private const int SettlingFrames = 3;
    private const float NoMovesDelay = 0.7f;

    private static SavedGameKeeper current;

    private SavedGame saved;            // being put back; null once done
    private bool ready;                 // the game on the screen is the player's own
    private bool over;                  // lost or won: nothing to come back to
    private bool leaving;               // already written, on the way to another scene
    private int writeAt = -1;           // the frame to write in

    private string key;
    private GridBoard board;
    private GridPlacer placer;
    private ShapeTrayManager tray;

    // ---- asked by the parts of the scene ----

    /// <summary>The save this scene goes on from, if it is of this level (only Adventure has levels); null for a new game.</summary>
    public static SavedGame For(LevelData level)
    {
        SavedGame game = current != null ? current.saved : null;
        if (game == null) return null;
        if (level == null) return InAdventure ? null : game;       // Classic's pieces may come before its level
        if (InAdventure && game.level != level.Level) return null;
        return game.columns == level.GridColumns && game.rows == level.GridRows ? game : null;
    }

    /// <summary>The save this scene goes on from; null for a new game.</summary>
    public static SavedGame Resuming => For(AppManager.instance != null ? AppManager.instance.CurrentLevelData : null);

    /// <summary>The game was lost, or Adventure's level won: next time a new one starts.</summary>
    public static void End()
    {
        if (current == null || current.leaving) return;
        current.over = true;
        current.Forget();
    }

    /// <summary>The player leaves the game scene: the game is kept as it is now.</summary>
    public static void Leave()
    {
        if (current == null || current.leaving) return;
        current.Write();
        current.leaving = true;
    }

    // ---- the scene ----

    private static bool InAdventure => AppManager.instance != null && AppManager.instance.CurrentGameMode == AppManager.GameMode.Adventure;

    private void Awake()
    {
        current = this;
        if (AppManager.instance == null) return;       // the scene was opened on its own, in the editor
        key = InAdventure ? AdventureKey : AppManager.instance.PirateMode ? PirateKey : ClassicKey;
        saved = SavedGame.Parse(PlayerPrefs.GetString(key, ""));
    }

    private IEnumerator Start()
    {
        board = FindFirstObjectByType<GridBoard>();
        placer = FindFirstObjectByType<GridPlacer>();
        tray = FindFirstObjectByType<ShapeTrayManager>();
        if (placer != null) placer.OnShapePlaced += HandlePlaced;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent += HandleRestart;
        if (key == null || board == null || placer == null || tray == null) yield break;

        // The level and the pieces are loaded in their own time.
        while (AppManager.instance.CurrentLevelData == null || !board.IsBuilt || !tray.HasPieces) yield return null;
        for (int i = 0; i < SettlingFrames; i++) yield return null;
        if (ready) yield break;         // started over meanwhile

        SavedGame game = Resuming;
        if (game != null) PutBack(game);
        saved = null;
        ready = true;
        if (game == null) yield break;

        // Left with no move to make: the offer to go on comes again.
        yield return new WaitForSeconds(NoMovesDelay);
        if (!over && !leaving && !tray.HasAnyMoveAvailable() && GameManager.instance != null) GameManager.instance.CheckGameOver();
    }

    private void OnDestroy()
    {
        if (current == this) current = null;
        if (placer != null) placer.OnShapePlaced -= HandlePlaced;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent -= HandleRestart;
    }

    private void HandleRestart(LevelData _)
    {
        saved = null;
        over = false;
        ready = true;
        Forget();
    }

    // Written a frame later, when the played piece is gone and what it set off has been counted.
    private void HandlePlaced(Shape _) => writeAt = Time.frameCount + 1;

    private void LateUpdate()
    {
        if (writeAt < 0 || Time.frameCount < writeAt) return;
        Write();
    }

    private void OnApplicationPause(bool paused) { if (paused) Write(); }
    private void OnApplicationFocus(bool focused) { if (!focused) Write(); }
    private void OnApplicationQuit() => Write();

    // ---- writing ----

    private void Forget()
    {
        writeAt = -1;
        if (key == null || !PlayerPrefs.HasKey(key)) return;
        PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
    }

    private void Write()
    {
        writeAt = -1;
        if (key == null || !ready || over || leaving || board == null || tray == null || !board.IsBuilt || !tray.HasPieces) return;
        PlayerPrefs.SetString(key, Take().ToJson());
        PlayerPrefs.Save();
    }

    private SavedGame Take()
    {
        LevelData level = AppManager.instance.CurrentLevelData;
        var game = new SavedGame { level = level != null ? level.Level : 0, columns = board.Columns, rows = board.Rows };
        if (ThemeManager.instance != null) game.theme = ThemeManager.instance.ThemeIndex;
        for (int x = 0; x < board.Columns; x++)
            for (int y = 0; y < board.Rows; y++)
            {
                var cell = new Vector2Int(x, y);
                if (board.IsOccupied(cell)) game.blocks.Add(TakeBlock(cell));
            }
        tray.Save(game);

        if (InAdventure)
        {
            var adventure = FindFirstObjectByType<AdventureManager>();
            if (adventure != null)
                foreach (KeyValuePair<ColectionTypes, int> t in adventure.RemainingTargets)
                    game.targets.Add(new SavedTarget { type = (int)t.Key, left = t.Value });
            return game;
        }

        if (ScoreManager.instance != null) ScoreManager.instance.Save(game);
        FindFirstObjectByType<ReviveManager>()?.Save(game);
        FindFirstObjectByType<ComboController>()?.ComboManager?.Save(game);
        FindFirstObjectByType<ComboUIBridge>()?.Save(game);
        if (!BlockArmadaFeatures.InPirate || BlockArmadaTimer.Current == null) return game;

        game.pirate = true;
        BlockArmadaTimer.Current.Save(game.armada);
        BlockArmadaSpecialBlock.SaveRun(game.armada);
        BlockArmadaTutorial.Save(game.armada);
        FindFirstObjectByType<BlockArmadaEnemies>()?.Save(game.armada);
        if (BlockArmadaOrca.Current != null) BlockArmadaOrca.Current.Save(game.armada);
        if (BlockArmadaHold.Current != null) BlockArmadaHold.Current.Save(game.armada);
        if (BlockArmadaEndScreen.Current != null) BlockArmadaEndScreen.Current.Save(game);
        return game;
    }

    private SavedBlock TakeBlock(Vector2Int cell)
    {
        GameObject block = board.GetPlacedBlock(cell);
        var b = new SavedBlock { x = cell.x, y = cell.y, symbol = board.GetSymbolType(cell), chained = BlockArmadaChain.IsChained(block) };
        if (block == null) return b;
        if (block.TryGetComponent(out ThemeBlock gem)) b.look = gem.Look;
        if (block.TryGetComponent(out BlockArmadaSpecialBlock special))
        {
            b.special = (int)special.Type;
            b.count = special.Count;
        }
        return b;
    }

    // ---- putting back ----

    // The blocks and the pieces are in place already; they still need their colours and their signs.
    private void PutBack(SavedGame game)
    {
        if (ThemeManager.instance != null) ThemeManager.instance.Restore(game);     // before the colours: it dresses every block anew
        if (game.pirate && BlockArmadaTimer.Current != null)
        {
            // The clock and what was met first: the signs below ask about them.
            BlockArmadaTimer.Current.Restore(game.armada);
            BlockArmadaTutorial.Restore(game.armada);
            BlockArmadaSpecialBlock.RestoreRun(game.armada);
            FindFirstObjectByType<BlockArmadaEnemies>()?.Restore(game.armada);
            if (BlockArmadaOrca.Current != null) BlockArmadaOrca.Current.Restore(game.armada);
            if (BlockArmadaHold.Current != null) BlockArmadaHold.Current.Restore(game.armada);
            if (BlockArmadaEndScreen.Current != null) BlockArmadaEndScreen.Current.Restore(game);
            if (BlockArmadaBigWords.Current != null) BlockArmadaBigWords.Current.Restore(game);
        }

        foreach (SavedBlock b in game.blocks) DressBlock(b);
        tray.Dress(game);
        if (InAdventure) return;

        if (ScoreManager.instance != null) ScoreManager.instance.Restore(game);
        FindFirstObjectByType<ReviveManager>()?.Restore(game);
        FindFirstObjectByType<ComboController>()?.ComboManager?.Restore(game);
        FindFirstObjectByType<ComboUIBridge>()?.Restore(game);
    }

    private void DressBlock(SavedBlock b)
    {
        GameObject block = board.GetPlacedBlock(new Vector2Int(b.x, b.y));
        if (block == null) return;
        if (block.TryGetComponent(out ThemeBlock gem)) gem.Look = b.look;
        var special = (BlockArmadaSpecial)b.special;
        if (special != BlockArmadaSpecial.None)
        {
            BlockArmadaSpecialBlock sign = BlockArmadaSpecialBlock.Make(block, special);
            if (special == BlockArmadaSpecial.Shark) sign.SetCount(b.count);
            BlockArmadaTutorial.Teach(special);
        }
        if (!b.chained) return;
        BlockArmadaChain.Lock(block);
        BlockArmadaTutorial.Teach(BlockArmadaTutorialRules.Chain);
    }
}
