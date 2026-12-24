using UnityEngine;
using System;
using System.Collections.Generic;
using DG.Tweening;

public class GridPlacer : MonoBehaviour
{
    [SerializeField] private GridBoard board;
    private ComboUIBridge words;
    private ComboController combo;
    // No need to serialize ScoreManager; use the singleton instance instead.

    [Header("Debug")]
    [SerializeField] private bool debugLogs;

    public event Action<Shape> OnShapePlaced;
    public event Action<LineClearResult> OnLinesCleared;
    public event Action OnNoLinesCleared;
    public event Action<List<Vector2Int>> OnBlocksPlacedBeforeClear;

    [Header("Scoring")]
    [SerializeField] private int scorePerPlacedCell = 1;
    [SerializeField] private int scorePerClearedCell = 2;

    /// <summary>
    /// Overwrites the scoring values from Remote Config. Called by GameConfigApplier after the
    /// scene's Awake pass — the scene file's serialized overrides land before that, and these two
    /// fields are a good example of why that ordering matters: the code defaults are 1 and 2, but
    /// the scene ships 10 and 100.
    /// </summary>
    public void ApplyRemoteSettings()
    {
        scorePerPlacedCell = GameSettings.GetInt(RemoteConfigKeys.ScorePerPlacedCell);
        scorePerClearedCell = GameSettings.GetInt(RemoteConfigKeys.ScorePerClearedCell);
        debugLogs = GameSettings.GetBool(RemoteConfigKeys.DebugLogGridPlacer);
    }

    // Fixed sorting order for any block once it sits on the grid, so tray shapes
    // (sortingOrder 20, set in ShapeTrayManager) always render above them,
    // regardless of whatever order the source prefab happened to be authored with.
    private const int PlacedBlockSortingOrder = 2;

    [Header("Block Entry Animation")]
    [SerializeField] private bool animateBlockEntry = false;
    [SerializeField] private float blockEntryDuration = 0.5f;
    [SerializeField] private Ease blockEntryEase = Ease.OutBack;
    [SerializeField] private float blockEntryDistance = 6f;
    [SerializeField] private float blockEntryDelayPerBlock = 0.05f;

    [Header("Block Pop Animation")]
    [Tooltip("When enabled, every block of an Impressive Placement pops in (scales up from blockPopStartScale to its full size with overshoot) once it reaches its position, right before the celebratory punch below.")]
    [SerializeField] private bool enableBlockPopAnimation = true;
    [SerializeField] private float blockPopStartScale = 0f;
    [SerializeField] private float blockPopDuration = 0.25f;
    [SerializeField] private Ease blockPopEase = Ease.OutBack;
    [SerializeField] private float blockPopDelayPerBlock = 0.03f;

    [Header("Impressive Placement Like Animation")]
    [Tooltip("Sprite popped up briefly over each block of an Impressive Placement (e.g. the 'like button' art, imported as a Sprite). Assign in the Inspector — left empty, this effect is skipped.")]
    [SerializeField] private Sprite impressiveLikeSprite;
    [SerializeField] private Vector3 impressiveLikeLocalOffset = new Vector3(0f, 0.3f, 0f);
    [SerializeField] private float impressiveLikeScale = 0.6f;
    [SerializeField] private float impressiveLikePopDuration = 0.25f;
    [SerializeField] private float impressiveLikeHoldDuration = 0.35f;
    [SerializeField] private float impressiveLikeFadeDuration = 0.2f;
    [SerializeField] private int impressiveLikeSortingOrder = 10;

    [Header("Impressive Placement Feedback")]
    [Tooltip("When a placed shape is bigger than this many cells AND either came from a gift combo or barely had anywhere else to go (see Tight Fit Max Valid Spots below), every one of its blocks gets a little celebratory pop plus a dedicated sound.")]
    [SerializeField] private bool enableImpressivePlacementFeedback = true;
    [Tooltip("Minimum cell count for a shape to ever qualify — small 1-2 cell shapes never feel like an achievement to fit in.")]
    [SerializeField] private int impressivePlacementMinCells = 3;
    [Tooltip("A non-gift shape counts as a tight/impressive fit when, right before this placement, the board had at most this many valid spots left for it (counting the spot just used).")]
    [SerializeField] private int tightFitMaxValidPlacements = 3;
    [SerializeField] private float impressiveBlockPunchScale = 0.25f;
    [SerializeField] private float impressiveBlockPunchDuration = 0.35f;
    [SerializeField] private int impressiveBlockPunchVibrato = 6;
    [SerializeField] private float impressiveBlockDelayPerBlock = 0.04f;

    public bool CanPlaceShape(Shape shape, Vector2Int targetCell)
    {
        var offsets = shape.GetCells(board.cellSize);
        foreach (var offset in offsets)
        {
            Vector2Int cell = targetCell + offset;

            if (!board.IsInside(cell))
            {
                //Debug.Log($"[CanPlaceShape] '{shape.name}' FAIL at {targetCell}: cell {cell} is outside grid.");
                return false;
            }

            if (board.IsOccupied(cell))
            {
                //Debug.Log($"[CanPlaceShape] '{shape.name}' FAIL at {targetCell}: cell {cell} is occupied.");
                return false;
            }
        }

        //Debug.Log($"[CanPlaceShape] '{shape.name}' can be placed at {targetCell}.");
        return true;
    }

    // Returns true if this placement cleared at least one line — callers use this to
    // skip the generic "place" sound in favor of the line-clear/combo/board-cleared
    // sound, instead of stacking both on the same placement.
    public bool PlaceShape(Shape shape, Vector2Int targetCell)
    {
        if (shape == null)
            return false;

        var offsets = shape.GetCells(board.cellSize);

        // Must be judged against the board as it stood before this placement, so compute it
        // now, before the loop below starts occupying cells.
        bool isImpressivePlacement = enableImpressivePlacementFeedback && IsImpressivePlacement(shape, offsets);

        var childBlocks = new System.Collections.Generic.Dictionary<Vector2Int, Transform>(offsets.Length);
        int childCount = shape.transform.childCount;
        for (int i = 0; i < childCount; i++)
        {
            var child = shape.transform.GetChild(i);
            if (child == null)
                continue;

            if (child.GetComponent<Collider2D>() == null)
                continue;

            Vector3 lp = child.localPosition;
            int x = Mathf.RoundToInt(lp.x / board.cellSize);
            int y = Mathf.RoundToInt(lp.y / board.cellSize);
            var key = new Vector2Int(x, y);
            if (!childBlocks.ContainsKey(key))
                childBlocks.Add(key, child);
        }

        var placedCells = new List<Vector2Int>(offsets.Length);
        int blockIndex = 0;
        var landing = new List<(Transform block, Vector3 from)>(offsets.Length);

        foreach (var offset in offsets)
        {
            Vector2Int cell = targetCell + offset;
            board.SetOccupied(cell, true);
            placedCells.Add(cell);

            if (childBlocks.TryGetValue(offset, out var block) && block != null)
            {
                block.SetParent(board.transform, true);

                var blockRenderer = block.GetComponent<SpriteRenderer>();
                if (blockRenderer != null)
                    blockRenderer.sortingOrder = PlacedBlockSortingOrder;

                Vector3 targetPosition = board.GridToWorld(cell);

                if (animateBlockEntry)
                {
                    AnimateBlockEntry(block, targetPosition, blockIndex * blockEntryDelayPerBlock);
                }
                else
                {
                    landing.Add((block, block.position));
                    block.position = targetPosition;
                }

                if (isImpressivePlacement)
                {
                    float entryDelay = animateBlockEntry ? blockEntryDuration : 0f;
                    float popDuration = 0f;

                    if (enableBlockPopAnimation)
                    {
                        popDuration = blockPopDuration;
                        AnimateBlockPop(block, entryDelay + blockIndex * blockPopDelayPerBlock);
                    }

                    // Punch starts after the pop finishes so the two scale tweens never fight
                    // over the same transform at once.
                    float punchDelay = entryDelay + popDuration + blockIndex * impressiveBlockDelayPerBlock;
                    AnimateImpressiveBlock(block, punchDelay);
                    if (!BlockArmadaFeatures.InPirate)      // no thumbs up in Block Armada
                        AnimateImpressiveLike(block, punchDelay);
                }

                board.SetPlacedBlock(cell, block.gameObject);

                // Mark as placed so ThemeBlock uses squareColor
                var themeBlock = block.GetComponent<ThemeBlock>();
                if (themeBlock != null)
                    themeBlock.MarkAsPlaced();

                // If the block has a predefined symbol, register it on the grid
                var blockSymbol = block.GetComponent<BlockSymbol>();
                if (blockSymbol != null && blockSymbol.HasSymbol)
                {
                    var icon = blockSymbol.DetachIcon();
                    if (icon != null)
                        icon.transform.SetParent(board.transform, true);
                    board.SetSymbol(cell, blockSymbol.SymbolType, icon);
                }
                
                blockIndex++;
            }
        }

        // Layered on top of whatever placement/line-clear sound plays below, same as
        // PlayLineClearPossible elsewhere in this codebase — a distinct "well done" cue,
        // not a replacement for the normal placement feedback.
        if (isImpressivePlacement && SoundManager.instance != null)
            SoundManager.instance.PlayImpressivePlacement();

        // Fire before line clearing so Adventure symbols can be assigned to just-placed blocks
        OnBlocksPlacedBeforeClear?.Invoke(placedCells);

        var scoreManager = ScoreManager.instance;

        LineClearResult clearResult;

        bool isClassicMode = AppManager.instance != null &&
                             AppManager.instance.CurrentGameMode == AppManager.GameMode.Classic;

        if (scoreManager != null && isClassicMode && BlockArmadaFeatures.Scoring)
        {
            clearResult = board.ClearFullLinesDetailed();
            bool cleared = clearResult.LinesCleared > 0 && board.IsBoardEmpty();
            scoreManager.AddScore(scoreManager.BlockArmadaRules.ScoreMove(offsets.Length, clearResult.LinesCleared, cleared,
                clearResult.ExtraCellsCleared, clearResult.StarsFired));
        }
        else if (scoreManager != null && isClassicMode)
        {
            scoreManager.AddScore(offsets.Length * scorePerPlacedCell);
            clearResult = board.ClearFullLinesDetailed();
            if (combo == null) combo = FindFirstObjectByType<ComboController>();
            int inARow = combo != null && combo.ComboManager != null ? combo.ComboManager.ClearsInARow + 1 : 1;
            scoreManager.ClassicClearPoints = ClassicMoveRules.ClearPoints(clearResult.CellsCleared, scorePerClearedCell, inARow,
                clearResult.LinesCleared > 0 && board.IsBoardEmpty());
            if (scoreManager.ClassicClearPoints > 0)
                scoreManager.AddScore(scoreManager.ClassicClearPoints);
        }
        else
        {
            clearResult = board.ClearFullLinesDetailed();
        }

        if (clearResult.LinesCleared > 0)
        {
            if (debugLogs)
            {
               // Debug.Log($"[GridPlacer] Lines cleared: lines={clearResult.LinesCleared} (rows={clearResult.RowsCleared}, cols={clearResult.ColumnsCleared}), cells={clearResult.CellsCleared}");
            }

            bool boardCleared = board.IsBoardEmpty();

            // Play only one sound for this placement: the full-board-clear sting takes
            // over instead of stacking on top of the regular line-clear sound. The
            // combo's rising note and the word are NOT played here: ComboUIBridge.ClassicMove
            // does it below (in Pirate mode BlockArmadaBigWords says the words).
            // Adventure has no combo, only the words of praise.
            if (!isClassicMode)
            {
                if (words == null) words = FindFirstObjectByType<ComboUIBridge>();
                if (words != null) words.PraiseMove(clearResult.LinesCleared);
            }

            if (SoundManager.instance != null)
            {
                if (boardCleared)
                    SoundManager.instance.PlayBoardCleared();
                else
                    SoundManager.instance.PlayLineClear(clearResult.LinesCleared);
            }

            if (boardCleared && ThemeManager.instance != null)
                ThemeManager.instance.TriggerBoardCleared();

            OnLinesCleared?.Invoke(clearResult);
        }
        else
        {
            if (debugLogs)
            {
              //  Debug.Log("[GridPlacer] No lines cleared -> breaking combo");
            }
            OnNoLinesCleared?.Invoke();
            Settle(landing, !isImpressivePlacement);
        }

        // Plain Classic's word for the move, once the score and the combo know about it.
        if (isClassicMode && !BlockArmadaFeatures.InPirate)
        {
            if (words == null) words = FindFirstObjectByType<ComboUIBridge>();
            if (words != null) words.ClassicMove(clearResult.LinesCleared, clearResult.LinesCleared > 0 && board.IsBoardEmpty());
        }

        // אחרי שהלוח עודכן וקווים נמחקו, נודיע על הצבת הצורה.
        OnShapePlaced?.Invoke(shape);

        // כעת אפשר להשמיד את אובייקט הצורה המקורי
        Destroy(shape.gameObject);

        return clearResult.LinesCleared > 0;
    }

    // The dropped piece slides the last bit into its cells and gives a little, instead of jumping there.
    // Only the look, and only when nothing was cleared: the blocks already belong to their cells.
    private static void Settle(List<(Transform block, Vector3 from)> landing, bool give)
    {
        float seconds = GameSettings.GetFloat(RemoteConfigKeys.DragSettleSeconds);
        if (seconds <= 0f) return;
        foreach (var (block, from) in landing)
        {
            if (block == null) continue;
            Vector3 cell = block.position;
            block.position = new Vector3(from.x, from.y, cell.z);
            block.DOMove(cell, seconds).SetEase(Ease.OutQuad).SetLink(block.gameObject);
            if (give) block.DOPunchScale(block.localScale * -0.08f, 0.16f, 1, 0f).SetDelay(seconds * 0.6f).SetLink(block.gameObject);
        }
    }

    // A shape counts as an impressive placement when it's bigger than a trivial 1-2 cell
    // piece AND either arrived as a gift combo (curated to fill a gap the player couldn't
    // have set up on their own) or was a genuine tight fit — very few other spots on the
    // board would have accepted it. CountValidPlacements is checked against the board as
    // it stood before this placement, so callers must call this before any occupancy
    // mutation.
    private bool IsImpressivePlacement(Shape shape, Vector2Int[] offsets)
    {
        if (offsets == null || offsets.Length < impressivePlacementMinCells)
            return false;

        if (shape.IsGiftShape)
            return true;

        return board.CountValidPlacements(shape, tightFitMaxValidPlacements) <= tightFitMaxValidPlacements;
    }

    private void AnimateBlockPop(Transform block, float delay)
    {
        if (block == null)
            return;

        Vector3 originalScale = block.localScale;
        DOTween.Sequence()
            .AppendInterval(delay)
            .AppendCallback(() => block.localScale = originalScale * blockPopStartScale)
            .Append(block.DOScale(originalScale, blockPopDuration).SetEase(blockPopEase))
            .SetLink(block.gameObject);
    }

    private void AnimateImpressiveLike(Transform block, float delay)
    {
        if (block == null || impressiveLikeSprite == null)
            return;

        var likeObject = new GameObject("ImpressiveLike");
        likeObject.transform.SetParent(block, false);
        likeObject.transform.localPosition = impressiveLikeLocalOffset;
        likeObject.transform.localScale = Vector3.zero;

        var renderer = likeObject.AddComponent<SpriteRenderer>();
        renderer.sprite = impressiveLikeSprite;
        renderer.sortingOrder = impressiveLikeSortingOrder;

        Vector3 targetScale = Vector3.one * impressiveLikeScale;

        DOTween.Sequence()
            .AppendInterval(delay)
            .Append(likeObject.transform.DOScale(targetScale, impressiveLikePopDuration).SetEase(Ease.OutBack))
            .AppendInterval(impressiveLikeHoldDuration)
            .Append(renderer.DOFade(0f, impressiveLikeFadeDuration))
            .OnComplete(() => Destroy(likeObject))
            .SetLink(likeObject);       // its block may burst first
    }

    private void AnimateImpressiveBlock(Transform block, float delay)
    {
        if (block == null)
            return;

        block.DOPunchScale(Vector3.one * impressiveBlockPunchScale, impressiveBlockPunchDuration, impressiveBlockPunchVibrato)
            .SetDelay(delay);
    }

    private void AnimateBlockEntry(Transform block, Vector3 targetPosition, float delay)
    {
        // Choose random side to enter from
        Vector3 entryDirection = GetRandomEntryDirection();
        Vector3 startPosition = targetPosition + entryDirection * blockEntryDistance;
        
        block.position = startPosition;
        
        // Animate to target position
        block.DOMove(targetPosition, blockEntryDuration)
            .SetDelay(delay)
            .SetEase(blockEntryEase);
    }

    private Vector3 GetRandomEntryDirection()
    {
        // Randomly choose one of 4 sides (left, right, top, bottom)
        int side = UnityEngine.Random.Range(0, 4);
        
        switch (side)
        {
            case 0: return Vector3.left;   // From left
            case 1: return Vector3.right;  // From right
            case 2: return Vector3.up;     // From top
            case 3: return Vector3.down;   // From bottom
            default: return Vector3.left;
        }
    }
}
