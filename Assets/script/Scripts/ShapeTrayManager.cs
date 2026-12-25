using UnityEngine;
using System;
using Random = UnityEngine.Random;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using OrcaTetris.Adventure;

public class ShapeTrayManager : MonoBehaviour
{
    public event Action OnNoMovesDetected;

    [SerializeField] private GridBoard board;
    [SerializeField] private GridPlacer placer;
    [SerializeField] private Transform[] slots;

    // Shape geometry pool, shared by Classic and Adventure mode.
    [SerializeField] private Shape[] classicShapePrefabs;

    [Header("Adventure")]
    [Tooltip("Used to weight symbol assignment toward whichever ColectionTypes still need the most.")]
    [SerializeField] private AdventureManager adventureManager;

    [Tooltip("Fallback shape source for ShapeWaves name-matching when Addressables aren't used/loaded.")]
    [SerializeField] private Shape[] shapePrefabs;

    [Header("Addressables")]
    [SerializeField] private bool useAddressables;
    [SerializeField] private string shapesLabel;

    [Header("Revive Timing")]
    [SerializeField] private float noMovesReviveDelay = 0.7f;

    [Header("Move Threshold")]
    [SerializeField] private int minPlaceableToConsiderMovable = 1;

    [Header("Difficulty")]
    [Tooltip("0 = Easy: all 3 tray slots stay genuinely placeable, all 3 may arrive with a ready-made multi-line clear, and fallback ties prefer whichever option leaves the board healthiest. 1 = Hard: only 1 slot is guaranteed placeable (the other 2 are decoys that fit nowhere on the board right now — Classic only; Adventure always keeps all 3 placeable), only 1 slot may arrive with a multi-line clear so building the big combo is the player's job, and fallback ties ignore board health. Single-line clears are never withheld and the cap lifts on a crowded board — the board needs that relief to stay playable.")]
    [SerializeField, Range(0f, 1f)] private float difficulty = 0.3f;

    [Header("Score-based Difficulty Ramp (Classic only)")]
    [Tooltip("0 = gift chance at its highest and difficulty at its lowest (start of game). Automatically overwrites Difficulty and Gift Chance above as the score climbs — editing it directly will just get overwritten on the next score update. Read-only display of the current ramp value; edit scoreForMaxDifficulty below to change its behavior. Adventure has no score, so it ramps off target progress instead — see RecomputeAdventureDifficulty.")]
    [SerializeField, Range(0f, 1f)] private float scoreProgress = 0f;
    [Tooltip("Score at which the ramp reaches 1 (hardest). Scales smoothly and continuously between 0 and this score, instead of jumping in visible steps, so difficulty climbs gradually across the whole game rather than hitting a hard wall partway through.")]
    [SerializeField] private float scoreForMaxDifficulty = 500000f;

    // Adventure: each level's LevelData.DifficultyLevel (0-100, unused by Adventure until now —
    // Classic mode reads it separately via palceManager) seeds the automation's starting
    // toughness, so a late-campaign level starts harder than an early one instead of every level
    // starting equally easy. RecomputeAdventureDifficulty climbs from this base as the level's
    // targets get collected, so even late levels keep in-level room to escalate further. Stays 0
    // for Classic mode / levels without a set DifficultyLevel.
    private float baseDifficulty;

    private bool IsAdventureMode => AppManager.instance != null &&
                                    AppManager.instance.CurrentGameMode == AppManager.GameMode.Adventure;

    private void SeedDifficultyForLevel()
    {
        baseDifficulty = 0f;

        var app = AppManager.instance;
        if (app == null || app.CurrentGameMode != AppManager.GameMode.Adventure || app.CurrentLevelData == null)
            return;

        baseDifficulty = Mathf.Clamp01(app.CurrentLevelData.DifficultyLevel / 100f);
        RecomputeAdventureDifficulty();
    }

    /// <summary>
    /// Adventure's stand-in for the score ramp: difficulty climbs from the level's baseDifficulty
    /// toward AdventureLevelCurves.InLevelDifficultyPeak as the level's symbol targets get
    /// collected, so a level opens fair and tightens as the player closes it out. Without this,
    /// Adventure difficulty is frozen for the whole level — ScoreManager refuses to track score in
    /// Adventure, so the score-driven ramp never fires there and the tray keeps dealing ready-made
    /// multi-line clears right up to the win.
    ///
    /// Driven by AdventureManager.OnTargetsUpdated, which fires on every collection as well as on
    /// init and on a resumed session, so a level picked back up mid-play resumes at the toughness
    /// it was left at rather than restarting from its base.
    /// </summary>
    private void RecomputeAdventureDifficulty()
    {
        if (!IsAdventureMode)
            return;

        float targetProgress = adventureManager != null ? adventureManager.TargetProgress : 0f;
        difficulty = Mathf.Clamp01(AdventureLevelCurves.GetDifficultyAtProgress(baseDifficulty, targetProgress));

        // Adventure gifts are scaled down on top of the usual inverse-of-difficulty: the combo
        // detector hands over an exact multi-line clear, which is by far the largest single source
        // of "this is too easy" in a mode with no score pressure to outrun it.
        giftChance = Mathf.Clamp01((1f - difficulty) * adventureGiftScale);
    }

    private void HandleAdventureTargetsUpdated(Dictionary<ColectionTypes, int> remainingTargets)
    {
        RecomputeAdventureDifficulty();
    }

    // adventureManager may still be unresolved when OnEnable runs (Start does the
    // FindFirstObjectByType fallback), so both call this and it re-subscribes idempotently.
    private void SubscribeToAdventureTargets()
    {
        if (adventureManager == null)
            return;

        adventureManager.OnTargetsUpdated -= HandleAdventureTargetsUpdated;
        adventureManager.OnTargetsUpdated += HandleAdventureTargetsUpdated;
    }

    private readonly ShapeSelectionAlgorithm shapeSelectionAlgorithm = new ShapeSelectionAlgorithm();

    [Header("Gift Opportunities")]
    [Tooltip("When enabled, occasionally checks whether 2-3 fully empty rows/columns can be exactly filled by a small combo of shapes from the pool, and if so offers exactly those shapes so the player can pull off a satisfying multi-line clear.")]
    [SerializeField] private bool enableGiftOpportunities = true;
    [Tooltip("Chance (per refill, once the cooldown below has passed) to actually offer a found gift combo instead of the normal smart pick. Overwritten by the difficulty ramp once the game is running.")]
    [SerializeField, Range(0f, 1f)] private float giftChance = 0.5f;
    [Tooltip("Minimum number of refills that must pass between gifts, so they can't happen back-to-back even if opportunities keep appearing.")]
    [SerializeField] private int giftCooldownRefills = 3;
    [Tooltip("Adventure only: scales the gift chance down on top of the usual inverse-of-difficulty. A gift hands the player an exact multi-line clear, so in a mode with no score pressure it should read as a rare surprise rather than a metronome.")]
    [SerializeField, Range(0f, 1f)] private float adventureGiftScale = 0.35f;
    [Tooltip("Adventure only: the cooldown used instead of Gift Cooldown Refills above.")]
    [SerializeField] private int adventureGiftCooldownRefills = 6;

    private readonly GiftOpportunityDetector giftOpportunityDetector = new GiftOpportunityDetector();
    // Large enough that a gift can still fire on the very first refill of a level.
    private int refillsSinceLastGift = int.MaxValue / 2;

    // Which prefabs in this refill's selectedPrefabs actually came from the gift combo
    // (as opposed to filler shapes appended when the combo was shorter than 3), so the
    // instantiated Shape can be tagged IsGiftShape for GridPlacer's celebratory feedback.
    // Reset at the top of every TryOfferGiftCombo call, so a refill with no gift never
    // carries over a stale tag from a previous one.
    private readonly HashSet<Shape> giftComboPrefabsThisRefill = new HashSet<Shape>();

    /// <summary>
    /// Overwrites the tunable tray settings from Remote Config.
    ///
    /// Note which fields are deliberately absent: <c>difficulty</c> and <c>giftChance</c>. Both are
    /// recomputed from scratch on every score update (HandleScoreUpdatedForDifficultyRamp) and every
    /// target update (RecomputeAdventureDifficulty), so anything written here would survive until
    /// the player's next placement and no longer — a remote override that appears to work in the
    /// inspector and silently does nothing in play. The real knobs are the inputs those two
    /// functions read: scoreForMaxDifficulty for Classic and adventureGiftScale for Adventure.
    /// </summary>
    public void ApplyRemoteSettings()
    {
        scoreForMaxDifficulty = GameSettings.GetFloat(RemoteConfigKeys.ClassicScoreForMaxDifficulty);

        enableGiftOpportunities = GameSettings.GetBool(RemoteConfigKeys.GiftEnabled);
        giftCooldownRefills = GameSettings.GetInt(RemoteConfigKeys.GiftCooldownRefillsClassic);
        adventureGiftScale = GameSettings.GetFloat(RemoteConfigKeys.GiftAdventureScale);
        adventureGiftCooldownRefills = GameSettings.GetInt(RemoteConfigKeys.GiftAdventureCooldownRefills);

        noMovesReviveDelay = GameSettings.GetFloat(RemoteConfigKeys.NoMovesReviveDelay);
        debugLogShapeSelection = GameSettings.GetBool(RemoteConfigKeys.DebugLogShapeSelection);

        // giftChance is derived from difficulty; recompute so a new adventureGiftScale takes
        // effect immediately rather than waiting for the next target collection.
        RecomputeAdventureDifficulty();
    }

    [Header("Debug")]
    [Tooltip("Logs every candidate shape's best achievable score for each refill, so a confusing tray choice can be diagnosed from the Console instead of guessed at.")]
    [SerializeField] private bool debugLogShapeSelection = false;

    private readonly List<Shape> activeShapes = new List<Shape>();
    private bool noMovesReviveTriggered;

    [Header("Revive")]
    [SerializeField] private ReviveManager reviveManager;

    private readonly List<GameObject> loadedPrefabs = new List<GameObject>();
    private AsyncOperationHandle<IList<GameObject>> loadHandle;
    private bool addressablesLoaded;

    private bool waitingForAdventureLevelData;

    // ===== Per-level override: if a level's JSON defines ShapeWaves, use that fixed
    // sequence instead of the adaptive algorithm (e.g. Level 1's tutorial, which
    // depends on specific shapes appearing in a specific order). Levels that omit
    // ShapeWaves fall through to the adaptive picker in RefillIfNeeded(). =====
    private List<ShapeWave> shapeWaves;
    private int currentWaveIndex;
    private bool useAdventureWaves;

    // Guards RefillIfNeeded's saved-game check so it only fires on the very first
    // fill after this component loads, not on every subsequent tray refill during play.
    private bool savedTrayAsked;

    // Fixed sorting order for any shape sitting idle in a tray slot, so it always
    // renders above blocks already placed on the grid (sortingOrder 2) regardless
    // of whatever order the source prefab happened to be authored with.
    private const int TraySortingOrder = 20;

    private void SetTraySortingOrder(Shape shape)
    {
        if (shape == null)
            return;

        var renderers = shape.GetComponentsInChildren<SpriteRenderer>();
        foreach (var r in renderers)
            r.sortingOrder = TraySortingOrder;
    }

    /// <summary>
    /// Builds a pool of ColectionTypes weighted by how many are still needed to
    /// complete the level (each remaining count adds one entry), so types needed
    /// more are drawn more often and stop being drawn once satisfied.
    /// </summary>
    private List<ColectionTypes> BuildWeightedNeededTypes()
    {
        var result = new List<ColectionTypes>();

        if (adventureManager == null)
            return result;

        foreach (var kvp in adventureManager.RemainingTargets)
        {
            for (int i = 0; i < kvp.Value; i++)
                result.Add(kvp.Key);
        }

        return result;
    }

    /// <summary>
    /// Assigns a random symbol type (drawn from the weighted needed-types pool) to
    /// one random block of the given shape.
    /// </summary>
    private void AssignRandomSymbol(Shape shape, List<ColectionTypes> neededTypes)
    {
        var blocks = shape.GetComponentsInChildren<BlockSymbol>();
        if (blocks.Length == 0 || neededTypes.Count == 0)
            return;

        var block = blocks[Random.Range(0, blocks.Length)];
        var type = neededTypes[Random.Range(0, neededTypes.Count)];
        block.SetSymbolType(type);
    }

    private void OnEnable()
    {
        if (placer != null)
            placer.OnShapePlaced += HandleShapePlaced;

        if (ScoreManager.instance != null)
            ScoreManager.instance.OnScoreUpdatedEvent += HandleScoreUpdatedForDifficultyRamp;

        SubscribeToAdventureTargets();
    }

    // Classic's difficulty ramp: drives difficulty/giftChance from the current score, climbing to
    // fully-hard as the score does.
    //
    // Adventure deliberately does not use this. ScoreManager refuses to track score in Adventure
    // at all, so this never fired there in practice — it just left difficulty pinned at
    // baseDifficulty and giftChance at whatever the scene had serialized. Adventure ramps off
    // target progress in RecomputeAdventureDifficulty instead; bailing out here keeps this from
    // stomping those values if Adventure scoring is ever turned on.
    private void HandleScoreUpdatedForDifficultyRamp(int score)
    {
        if (IsAdventureMode)
            return;

        if (scoreForMaxDifficulty <= 0f)
            return;

        scoreProgress = Mathf.Clamp01(score / scoreForMaxDifficulty);
        difficulty = Mathf.Clamp01(baseDifficulty + scoreProgress * (1f - baseDifficulty));
        giftChance = 1f - difficulty;
    }

    // Picks the 3 tray shapes via ShapeSelectionAlgorithm (see that file for the
    // beam-search + board-health + difficulty logic). This class only builds the
    // current occupancy grid to hand off and logs the debug summary.
    private List<Shape> PickSmartBestSet(Shape[] prefabs)
    {
        if (prefabs == null || prefabs.Length == 0 || board == null)
            return new List<Shape>();

        // ShapeSelectionAlgorithm takes a "helpfulness" weight (1 = always healthiest),
        // which is the inverse of this component's Difficulty field (0 = easy).
        float helpfulness = 1f - difficulty;

        // Adventure never gets decoys: the tray only refills once every shape is placed, and
        // Adventure has no revive, so an unplaceable slot ends the level outright instead of
        // making it harder.
        //
        // Adventure also doesn't use the plain SelectTray at all — it uses the chained variant,
        // which scores the tray's later slots against the board as it would look after the
        // earlier ones land and clear, rather than against today's board independently. That's
        // what makes clearing with one shape the thing that opens room for the next, instead of
        // all 3 shapes always fitting comfortably regardless of what the player does. See
        // TraySelectionCore.SelectTrayChained for the full rationale.
        bool isAdventureMode = IsAdventureMode;

        var result = isAdventureMode
            ? shapeSelectionAlgorithm.SelectTrayChained(BuildOccupancyGrid(), prefabs, board.cellSize, helpfulness)
            : shapeSelectionAlgorithm.SelectTray(BuildOccupancyGrid(), prefabs, board.cellSize, helpfulness, allowDecoys: true);

        if (debugLogShapeSelection)
        {
            Debug.Log($"[ShapeTrayManager] Refill (occupied={GetOccupiedCellCount()}, difficulty={difficulty}) chose: " +
                $"{string.Join(", ", result.Select(s => s.name))}");
        }

        return result;
    }

    /// <summary>
    /// Occasionally (giftChance, gated by giftCooldownRefills so it can't repeat
    /// back-to-back) checks whether 2-3 completely empty rows/columns can be filled
    /// exactly by a small combo of shapes from the pool, and if so returns exactly
    /// those shapes so the player can pull off a satisfying multi-line clear. Returns
    /// null when no gift is offered this refill — opportunity missing, cooldown still
    /// active, or the chance roll didn't hit — so the caller falls back to the normal
    /// smart pick.
    /// </summary>
    private List<Shape> TryOfferGiftCombo()
    {
        refillsSinceLastGift++;
        giftComboPrefabsThisRefill.Clear();

        // Adventure never hands out gift combos: they fought the level's own tray rules.
        if (!enableGiftOpportunities || board == null || IsAdventureMode)
            return null;

        int cooldown = IsAdventureMode ? adventureGiftCooldownRefills : giftCooldownRefills;
        if (refillsSinceLastGift <= cooldown)
            return null;

        if (Random.value > giftChance)
            return null;

        var combo = giftOpportunityDetector.TryFindGift(BuildOccupancyGrid(), classicShapePrefabs, board.cellSize);
        if (combo == null || combo.Count == 0)
            return null;

        giftComboPrefabsThisRefill.UnionWith(combo);

        var selected = new List<Shape>(combo);
        if (selected.Count < 3)
        {
            foreach (var extra in PickSmartBestSet(classicShapePrefabs))
            {
                if (selected.Count >= 3)
                    break;
                selected.Add(extra);
            }
        }

        refillsSinceLastGift = 0;

        if (debugLogShapeSelection)
            Debug.Log($"[ShapeTrayManager] Gift opportunity offered: {string.Join(", ", selected.Select(s => s.name))}");

        return selected;
    }

    private bool[,] BuildOccupancyGrid()
    {
        var grid = new bool[board.width, board.height];
        for (int x = 0; x < board.width; x++)
            for (int y = 0; y < board.height; y++)
                grid[x, y] = board.IsOccupied(new Vector2Int(x, y));
        return grid;
    }

    private void OnDisable()
    {
        if (placer != null)
            placer.OnShapePlaced -= HandleShapePlaced;

        if (ScoreManager.instance != null)
            ScoreManager.instance.OnScoreUpdatedEvent -= HandleScoreUpdatedForDifficultyRamp;

        if (adventureManager != null)
            adventureManager.OnTargetsUpdated -= HandleAdventureTargetsUpdated;
    }

    private void Start()
    {
        if (adventureManager == null)
            adventureManager = FindFirstObjectByType<AdventureManager>();

        SubscribeToAdventureTargets();

        GameManager.instance.OnLevelRestartedEvent += HandleOnLevelRestartedEvent;

        // Seed before the initial ramp calculation below so it starts from the right base
        // (a no-op — stays 0 — if CurrentLevelData isn't loaded yet; HandleLevelDataLoadedForTray
        // re-seeds and recomputes once it is).
        SeedDifficultyForLevel();

        // ScoreManager may not have run its own Awake yet when this component's
        // OnEnable fired, so make sure the subscription is actually attached here too.
        if (ScoreManager.instance != null)
        {
            ScoreManager.instance.OnScoreUpdatedEvent -= HandleScoreUpdatedForDifficultyRamp;
            ScoreManager.instance.OnScoreUpdatedEvent += HandleScoreUpdatedForDifficultyRamp;
            HandleScoreUpdatedForDifficultyRamp(ScoreManager.instance.Score);
        }

        // Reset revive state whenever the tray is created
        noMovesReviveTriggered = false;
        savedTrayAsked = false;

        var app = AppManager.instance;

        if (app != null && app.CurrentGameMode == AppManager.GameMode.Adventure)
        {
            if (app.CurrentLevelData != null)
            {
                waitingForAdventureLevelData = false;
                InitAdventureWaves();

                if (useAddressables)
                    LoadAddressablesAndRefill();
                else
                    RefillIfNeeded();
            }
            else
            {
                waitingForAdventureLevelData = true;
                app.OnDataLoaded -= HandleLevelDataLoadedForTray; // avoid double subscription
                app.OnDataLoaded += HandleLevelDataLoadedForTray;
            }

            return;
        }

        // Classic (or no AppManager): use random refill immediately.
        noMovesReviveTriggered = false;

        if (useAddressables)
        {
            LoadAddressablesAndRefill();
            return;
        }
        RefillIfNeeded();
    }

    private void HandleLevelDataLoadedForTray(LevelData levelData)
    {
        var app = AppManager.instance;
        if (app == null || app.CurrentGameMode != AppManager.GameMode.Adventure)
            return;

        if (!waitingForAdventureLevelData)
            return;

        if (levelData == null)
            return;

        waitingForAdventureLevelData = false;
        app.OnDataLoaded -= HandleLevelDataLoadedForTray;
        InitAdventureWaves();

        // Level data wasn't ready when Start() ran its initial seed, so redo it now that
        // CurrentLevelData is actually available, and recompute the ramp against it.
        // SeedDifficultyForLevel folds in the Adventure ramp itself; the score call below is the
        // Classic path and no-ops in Adventure.
        SeedDifficultyForLevel();
        if (ScoreManager.instance != null)
            HandleScoreUpdatedForDifficultyRamp(ScoreManager.instance.Score);

        if (useAddressables)
        {
            LoadAddressablesAndRefill();
        }
        else
        {
            RefillIfNeeded();
        }
    }

    /// <summary>
    /// Checks whether the current level's JSON defines a fixed ShapeWaves sequence
    /// (used to pin curated/tutorial levels like Level 1 to specific shapes). If not,
    /// RefillIfNeeded() falls through to the adaptive picker instead.
    /// </summary>
    private void InitAdventureWaves()
    {
        useAdventureWaves = false;
        currentWaveIndex = 0;
        shapeWaves = null;

        if (AppManager.instance == null)
            return;

        if (AppManager.instance.CurrentGameMode != AppManager.GameMode.Adventure)
            return;

        var levelData = AppManager.instance.CurrentLevelData;
        if (levelData == null || levelData.ShapeWaves == null || levelData.ShapeWaves.Count == 0)
            return;

        shapeWaves = levelData.ShapeWaves;
        useAdventureWaves = true;
        currentWaveIndex = 0;

        Debug.Log($"[ShapeTrayManager] Level defines {shapeWaves.Count} fixed ShapeWaves — using them instead of the adaptive picker.");
    }

    private static int ShapeCellCount(Shape shapePrefab)
    {
        if (shapePrefab == null)
            return 0;

        var cells = shapePrefab.GetCells(1f);
        return cells?.Length ?? 0;
    }

    private int GetOccupiedCellCount()
    {
        if (board == null)
            return 0;

        int count = 0;
        for (int x = 0; x < board.width; x++)
            for (int y = 0; y < board.height; y++)
                if (board.IsOccupied(new Vector2Int(x, y)))
                    count++;

        return count;
    }

    private void OnDestroy()
    {
        GameManager.instance.OnLevelRestartedEvent -= HandleOnLevelRestartedEvent;

        if (AppManager.instance != null)
            AppManager.instance.OnDataLoaded -= HandleLevelDataLoadedForTray;

        if (useAddressables && loadHandle.IsValid())
            Addressables.Release(loadHandle);
    }

    private void LoadAddressablesAndRefill()
    {
        if (addressablesLoaded)
        {
            RefillIfNeeded();
            return;
        }

        if (string.IsNullOrEmpty(shapesLabel))
        {
            RefillIfNeeded();
            return;
        }

        loadHandle = Addressables.LoadAssetsAsync<GameObject>(shapesLabel, null);
        loadHandle.Completed += handle =>
        {
            if (handle.Status == AsyncOperationStatus.Succeeded && handle.Result != null)
            {
                loadedPrefabs.Clear();
                foreach (var go in handle.Result)
                {
                    if (go != null)
                        loadedPrefabs.Add(go);
                }

                addressablesLoaded = true;
            }
            else
            {
                addressablesLoaded = false;
            }

            RefillIfNeeded();
        };
    }

    private void HandleShapePlaced(Shape placed)
    {
        if (placed != null)
            activeShapes.Remove(placed);

        if (activeShapes.Count == 0)
        {
            noMovesReviveTriggered = false;
            RefillIfNeeded();
            return;
        }

        CheckNoMovesAndMaybeRevive();
    }

    /// <summary>
    /// A tray piece left the tray without being placed (kept in the Block Armada save box):
    /// deals a new tray if it was the last one, as placing it would.
    /// </summary>
    public void ReleaseShape(Shape shape)
    {
        HandleShapePlaced(shape);
    }

    private void RefillIfNeeded()
    {
        if (activeShapes.Count > 0)
            return;

        if (slots == null || slots.Length < 3)
            return;

        bool isAdventureMode = AppManager.instance != null &&
                               AppManager.instance.CurrentGameMode == AppManager.GameMode.Adventure;

        // Resume the tray of a game left in the middle instead of drawing a fresh one, but only
        // on the first fill after load — later refills during play must behave normally.
        if (!savedTrayAsked)
        {
            savedTrayAsked = true;

            SavedGame saved = SavedGameKeeper.Resuming;
            if (saved != null && RestoreTray(saved))
                return;
        }

        // Per-level override: a level whose JSON defines ShapeWaves (e.g. Level 1's
        // tutorial) uses that fixed, curated sequence first. Once every wave has been
        // played through once, fall through to the adaptive picker below (the same
        // "automation" Classic mode and wave-less levels use) for the rest of the
        // level, instead of looping the same handful of curated waves forever.
        if (useAdventureWaves && shapeWaves != null)
        {
            if (shapeWaves.Count > 0 && currentWaveIndex < shapeWaves.Count)
            {
                RefillFromWave(shapeWaves[currentWaveIndex]);
                currentWaveIndex++;

                CheckNoMovesAndMaybeRevive();
                return;
            }

            useAdventureWaves = false;
        }

        if (classicShapePrefabs == null || classicShapePrefabs.Length == 0)
            return;

        List<Shape> selectedPrefabs = TryOfferGiftCombo();

        if (selectedPrefabs == null)
        {
            // Always pick the 3 shapes that best help complete rows/columns on the
            // current board right now, in every mode.
            selectedPrefabs = PickSmartBestSet(classicShapePrefabs);
        }

        // Guarantee at least one is placeable BEFORE anything is shown in the tray,
        // so shapes never change after the player already sees them.
        selectedPrefabs = EnsureSelectionHasPlaceable(selectedPrefabs, classicShapePrefabs);

        // Adventure: weight symbol assignment toward whichever ColectionTypes still need the most.
        var neededTypes = isAdventureMode ? BuildWeightedNeededTypes() : null;

        for (int i = 0; i < 3; i++)
        {
            var slot = slots[i];
            if (slot == null)
                continue;

            Shape shape = null;

            if (i < selectedPrefabs.Count && selectedPrefabs[i] != null)
            {
                shape = Instantiate(selectedPrefabs[i], slot.position, slot.rotation, slot);
                shape.IsGiftShape = giftComboPrefabsThisRefill.Contains(selectedPrefabs[i]);
            }

            if (shape == null)
                continue;

            SetTraySortingOrder(shape);
            activeShapes.Add(shape);

            if (neededTypes != null && neededTypes.Count > 0)
                AssignRandomSymbol(shape, neededTypes);

            var handler = shape.GetComponent<ShapeDragHandler>();
            if (handler != null)
                handler.Init(board, placer, shape);
        }

        // Block Armada special tiles: Classic only.
        if (!isAdventureMode)
            BlockArmadaSpecialBlock.Deal(activeShapes);

        CheckNoMovesAndMaybeRevive();
    }

    /// <summary>
    /// Spawns shapes defined in a ShapeWave by matching names to loaded prefabs.
    /// Used only for levels that define a fixed ShapeWaves sequence in their JSON.
    /// </summary>
    private void RefillFromWave(ShapeWave wave)
    {
        if (wave == null || wave.Shapes == null || wave.Shapes.Count == 0)
            return;

        // Always spawn 3 shapes in Adventure mode
        int shapesToSpawn = 3;

        for (int i = 0; i < shapesToSpawn && i < slots.Length; i++)
        {
            var slot = slots[i];
            if (slot == null)
                continue;

            // Cycle through wave shapes if we need more than defined
            int shapeIndex = i % wave.Shapes.Count;
            string shapeName = wave.Shapes[shapeIndex].Name;

            if (string.IsNullOrEmpty(shapeName))
                continue;

            Shape shape = InstantiateShapeByName(shapeName, slot);

            if (shape == null)
            {
                Debug.LogWarning($"[ShapeTrayManager] Wave shape '{shapeName}' not found in any prefab source!");
                continue;
            }

            SetTraySortingOrder(shape);
            activeShapes.Add(shape);

            // Apply symbols from JSON data to the shape
            shape.FromWave = true;
            var shapeData = wave.Shapes[shapeIndex];
            if (shapeData.Symbols != null && shapeData.Symbols.Count > 0)
            {
                ApplySymbolsToShape(shape, shapeData.Symbols);
            }

            var handler = shape.GetComponent<ShapeDragHandler>();
            if (handler != null)
                handler.Init(board, placer, shape);
        }
    }

    /// <summary>
    /// Apply symbols from JSON data to shape blocks, matching each symbol's JSON
    /// grid position to the block sitting at that normalized position in the shape.
    /// </summary>
    private void ApplySymbolsToShape(Shape shape, List<SymbolData> symbols)
    {
        if (shape == null || symbols == null)
            return;

        var gridMap = BuildShapeGridMap(shape);
        if (gridMap.Count == 0)
            return;

        // Apply each symbol from JSON to the matching grid block
        foreach (var symbolData in symbols)
        {
            var jsonPos = new Vector2Int(
                Mathf.RoundToInt(symbolData.Position.x),
                Mathf.RoundToInt(symbolData.Position.y)
            );

            if (gridMap.TryGetValue(jsonPos, out BlockSymbol targetBlock))
            {
                targetBlock.SetSymbolType(symbolData.Type);
            }
            else
            {
                Debug.LogWarning($"[ShapeTrayManager] No block at grid ({jsonPos.x},{jsonPos.y}) for symbol {symbolData.Type} on shape '{shape.name}'.");
            }
        }
    }

    /// <summary>
    /// Maps each of a shape's blocks to its normalized (spacing-relative) grid
    /// position, shared by ApplySymbolsToShape (JSON → block) and SavePiece
    /// (block → JSON) so both directions agree on the same coordinate system.
    /// </summary>
    private Dictionary<Vector2Int, BlockSymbol> BuildShapeGridMap(Shape shape)
    {
        var gridMap = new Dictionary<Vector2Int, BlockSymbol>();

        if (shape == null)
            return gridMap;

        var blocks = shape.GetComponentsInChildren<BlockSymbol>();
        if (blocks.Length == 0)
            return gridMap;

        // Find min x/y and the spacing between blocks
        float minX = float.MaxValue, minY = float.MaxValue;
        foreach (var block in blocks)
        {
            Vector3 lp = block.transform.localPosition;
            if (lp.x < minX) minX = lp.x;
            if (lp.y < minY) minY = lp.y;
        }

        // Find the smallest non-zero distance between blocks (the cell spacing)
        float spacing = float.MaxValue;
        for (int i = 0; i < blocks.Length; i++)
        {
            for (int j = i + 1; j < blocks.Length; j++)
            {
                float dx = Mathf.Abs(blocks[i].transform.localPosition.x - blocks[j].transform.localPosition.x);
                float dy = Mathf.Abs(blocks[i].transform.localPosition.y - blocks[j].transform.localPosition.y);
                if (dx > 0.01f && dx < spacing) spacing = dx;
                if (dy > 0.01f && dy < spacing) spacing = dy;
            }
        }
        if (spacing == float.MaxValue || spacing < 0.01f) spacing = 1f;

        foreach (var block in blocks)
        {
            Vector3 lp = block.transform.localPosition;
            int gx = Mathf.RoundToInt((lp.x - minX) / spacing);
            int gy = Mathf.RoundToInt((lp.y - minY) / spacing);
            var gridPos = new Vector2Int(gx, gy);

            if (!gridMap.ContainsKey(gridPos))
                gridMap[gridPos] = block;
        }

        return gridMap;
    }

    /// <summary>
    /// Finds a shape prefab by name (Addressables first, then inspector fallback pools)
    /// and instantiates it into the given slot. Used by both the fixed-wave refill and
    /// the session-restore path, which both need to spawn a shape from a saved name.
    /// </summary>
    private Shape InstantiateShapeByName(string shapeName, Transform slot)
    {
        if (string.IsNullOrEmpty(shapeName) || slot == null)
            return null;

        if (useAddressables && addressablesLoaded && loadedPrefabs.Count > 0)
        {
            var goPrefab = loadedPrefabs.Find(p => p != null && p.name == shapeName);
            if (goPrefab != null)
            {
                var go = Instantiate(goPrefab, slot.position, slot.rotation, slot);
                var fromAddressable = go != null ? go.GetComponent<Shape>() : null;
                if (fromAddressable != null)
                    return fromAddressable;
            }
        }

        Shape prefab = null;
        if (shapePrefabs != null)
            prefab = shapePrefabs.FirstOrDefault(p => p != null && p.name == shapeName);
        if (prefab == null && classicShapePrefabs != null)
            prefab = classicShapePrefabs.FirstOrDefault(p => p != null && p.name == shapeName);

        return prefab != null ? Instantiate(prefab, slot.position, slot.rotation, slot) : null;
    }

    private static string StripCloneSuffix(string instanceName)
    {
        const string suffix = "(Clone)";
        return instanceName != null && instanceName.EndsWith(suffix)
            ? instanceName.Substring(0, instanceName.Length - suffix.Length).TrimEnd()
            : instanceName;
    }

    // ===== A game left in the middle (SavedGameKeeper) =====

    /// <summary>The tray has been dealt.</summary>
    public bool HasPieces => activeShapes.Exists(shape => shape != null);

    public void Save(SavedGame game)
    {
        game.wave = currentWaveIndex;
        game.refillsSinceGift = refillsSinceLastGift;
        foreach (Shape shape in GetAvailableShapes())
        {
            SavedPiece piece = SavePiece(shape);
            piece.slot = System.Array.IndexOf(slots, shape.transform.parent);
            game.tray.Add(piece);
        }
    }

    /// <summary>Which prefab a piece is, with its colour, its special block and its symbols.</summary>
    public SavedPiece SavePiece(Shape shape)
    {
        var piece = new SavedPiece { name = StripCloneSuffix(shape.name), fromWave = shape.FromWave, gift = shape.IsGiftShape };
        var gem = shape.GetComponentInChildren<ThemeBlock>();
        if (gem != null) piece.look = gem.Look;
        var special = shape.GetComponentInChildren<BlockArmadaSpecialBlock>();
        if (special != null)
        {
            piece.special = (int)special.Type;
            piece.specialChild = special.transform.GetSiblingIndex();
        }
        foreach (var kvp in BuildShapeGridMap(shape))
        {
            if (kvp.Value != null && kvp.Value.HasSymbol)
                piece.symbols.Add(new SavedSymbol { type = (int)kvp.Value.SymbolType, x = kvp.Key.x, y = kvp.Key.y });
        }
        return piece;
    }

    // Puts the saved pieces back in their slots. False when none could be, so that a new tray is dealt.
    // Their colours and specials come later, from Dress: the theme is not there yet.
    private bool RestoreTray(SavedGame game)
    {
        currentWaveIndex = game.wave;
        refillsSinceLastGift = game.refillsSinceGift;
        noMovesReviveTriggered = false;

        foreach (SavedPiece piece in game.tray)
        {
            if (piece.slot < 0 || piece.slot >= slots.Length || slots[piece.slot] == null)
                continue;

            Shape shape = SpawnPiece(piece, slots[piece.slot]);
            if (shape != null)
                activeShapes.Add(shape);
        }

        return activeShapes.Count > 0;
    }

    /// <summary>Makes a saved piece again; null when its prefab is gone.</summary>
    public Shape SpawnPiece(SavedPiece piece, Transform parent)
    {
        // Some of the Addressables have the names of other prefabs of the ordinary pool.
        Shape prefab = piece.fromWave || classicShapePrefabs == null ? null
            : classicShapePrefabs.FirstOrDefault(p => p != null && p.name == piece.name);
        Shape shape = prefab != null ? Instantiate(prefab, parent.position, parent.rotation, parent) : InstantiateShapeByName(piece.name, parent);
        if (shape == null)
        {
            Debug.LogWarning($"[ShapeTrayManager] Could not restore piece '{piece.name}' — prefab not found.");
            return null;
        }

        shape.FromWave = piece.fromWave;
        shape.IsGiftShape = piece.gift;
        SetTraySortingOrder(shape);
        if (piece.symbols.Count > 0)
            ApplySymbolsToShape(shape, piece.symbols.ConvertAll(s => new SymbolData { Type = (ColectionTypes)s.type, Position = new Vector2(s.x, s.y) }));

        var handler = shape.GetComponent<ShapeDragHandler>();
        if (handler != null)
            handler.Init(board, placer, shape);
        return shape;
    }

    /// <summary>Gives the restored tray its colours and its special blocks.</summary>
    public void Dress(SavedGame game)
    {
        foreach (Shape shape in GetAvailableShapes())
        {
            int slot = System.Array.IndexOf(slots, shape.transform.parent);
            SavedPiece piece = game.tray.Find(p => p.slot == slot);
            if (piece != null)
                DressPiece(shape, piece);
        }
    }

    public void DressPiece(Shape shape, SavedPiece piece)
    {
        foreach (ThemeBlock gem in shape.GetComponentsInChildren<ThemeBlock>())
            gem.Look = piece.look;

        var special = (BlockArmadaSpecial)piece.special;
        if (special == BlockArmadaSpecial.None || piece.specialChild < 0 || piece.specialChild >= shape.transform.childCount)
            return;
        BlockArmadaSpecialBlock.Make(shape.transform.GetChild(piece.specialChild).gameObject, special);
        BlockArmadaTutorial.Teach(special);
    }

    private void CheckNoMovesAndMaybeRevive()
    {
        // Revive is only available in Classic mode.
        var app = AppManager.instance;
        if (app == null || app.CurrentGameMode != AppManager.GameMode.Classic)
            return;

        if (noMovesReviveTriggered)
            return;

        if (board == null || placer == null)
            return;

        if (HasAnyMove())
            return;

        if (reviveManager != null && reviveManager.CanRevive)
        {
            noMovesReviveTriggered = true;
            StartCoroutine(NoMovesReviveRoutine());
        }
    }

    private IEnumerator NoMovesReviveRoutine()
    {
        yield return new WaitForSeconds(noMovesReviveDelay);

        if (board == null || placer == null)
        {
            noMovesReviveTriggered = false;
            yield break;
        }

        if (HasAnyMove())
        {
            noMovesReviveTriggered = false;
            yield break;
        }

        OnNoMovesDetected?.Invoke();
    }

    private bool HasAnyMove()
    {
        if (board == null || placer == null)
            return true;

        if (activeShapes.Count == 0)
            return true;

        for (int i = 0; i < activeShapes.Count; i++)
        {
            var s = activeShapes[i];
            if (s == null)
                continue;

            if (HasAnyMoveForShape(s))
                return true;
        }

        // Block Armada save box (Classic, chest and hold switch): its piece, or room to keep one.
        var hold = BlockArmadaHold.Current;
        if (hold != null && hold.GivesMove(activeShapes.Count(shape => shape != null), HasAnyMoveForShape))
            return true;

        return false;
    }

    public bool HasAnyMoveAvailable()
    {
        return HasAnyMove();
    }

    private bool HasAnyMoveForShape(Shape s)
    {
        for (int x = 0; x < board.width; x++)
        {
            for (int y = 0; y < board.height; y++)
            {
                var cell = new Vector2Int(x, y);
                if (placer.CanPlaceShape(s, cell))
                    return true;
            }
        }

        return false;
    }

    /// <summary>The piece has a place on the board.</summary>
    public bool HasPlace(Shape shape) => board == null || placer == null || HasAnyMoveForShape(shape);

    public IEnumerable<Shape> GetAvailableShapes()
    {
        return activeShapes.Where(shape => shape != null);
    }

    public bool EnsureSpaceForOneShape()
    {
        foreach (var shape in GetAvailableShapes())
        {
            if (shape == null)
                continue;

            for (int row = 0; row < board.Rows; row++)
            {
                for (int col = 0; col < board.Columns; col++)
                {
                    Vector2Int targetCell = new Vector2Int(col, row);
                    if (board.CanPlaceShape(shape, targetCell))
                    {
                        board.ClearCellsForShape(shape, targetCell);
                        return true;
                    }
                }
            }
        }

        return false;
    }

    public void HandleOnLevelRestartedEvent(LevelData levelData)
    {
        Restart();
    }

    public void Restart()
    {
        if (activeShapes != null)
        {
            for (int i = 0; i < activeShapes.Count; i++)
            {
                Destroy(activeShapes[i].gameObject);
            }

            activeShapes.Clear();
        }

        var app = AppManager.instance;

        // If we are in Adventure mode, re-init the wave override and refill once LevelData is ready.
        if (app != null && app.CurrentGameMode == AppManager.GameMode.Adventure)
        {
            if (app.CurrentLevelData == null)
            {
                waitingForAdventureLevelData = true;
                app.OnDataLoaded -= HandleLevelDataLoadedForTray;
                app.OnDataLoaded += HandleLevelDataLoadedForTray;
                return;
            }

            InitAdventureWaves();

            SeedDifficultyForLevel();
            if (ScoreManager.instance != null)
                HandleScoreUpdatedForDifficultyRamp(ScoreManager.instance.Score);

            if (useAddressables)
                LoadAddressablesAndRefill();
            else
                RefillIfNeeded();
            return;
        }

        if (useAddressables)
            LoadAddressablesAndRefill();
        else
            RefillIfNeeded();
    }

    // Checks whether any prefab in a candidate set has at least one valid placement
    // on the current board, using a temporary hidden instance (nothing visible in
    // the tray yet at this point).
    private bool IsPrefabPlaceableNow(Shape prefab)
    {
        if (prefab == null || board == null || placer == null)
            return false;

        var temp = Instantiate(prefab);
        temp.gameObject.SetActive(false);
        bool placeable = HasAnyMoveForShape(temp);
        Destroy(temp.gameObject);
        return placeable;
    }

    /// <summary>
    /// If none of the selected prefabs can be placed anywhere, swaps the most
    /// complex one for the simplest prefab (from the full pool) that actually
    /// fits. Runs on the prefab list BEFORE the tray shapes are instantiated, so
    /// once a shape appears in a slot it's never swapped out from under the player.
    /// </summary>
    private List<Shape> EnsureSelectionHasPlaceable(List<Shape> selected, Shape[] allPrefabs)
    {
        if (board == null || placer == null || selected == null || selected.Count == 0)
            return selected;

        if (selected.Any(p => IsPrefabPlaceableNow(p)))
            return selected;

        var candidates = allPrefabs != null
            ? allPrefabs.Where(p => p != null).OrderBy(p => ShapeCellCount(p))
            : Enumerable.Empty<Shape>();

        Shape placeablePrefab = candidates.FirstOrDefault(c => IsPrefabPlaceableNow(c));
        if (placeablePrefab == null)
            return selected; // truly no move possible anywhere — revive will handle it

        int replaceIndex = 0;
        int maxCells = -1;
        for (int i = 0; i < selected.Count; i++)
        {
            int cells = ShapeCellCount(selected[i]);
            if (cells > maxCells)
            {
                maxCells = cells;
                replaceIndex = i;
            }
        }

        selected[replaceIndex] = placeablePrefab;
        return selected;
    }

}
