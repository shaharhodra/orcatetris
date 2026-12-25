using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System.Collections.Generic;

public class ThemeManager : MonoBehaviour
{
    public static ThemeManager instance;

    // ThemeBlock components subscribe to this to update themselves
    public static System.Action<ThemeData, bool> OnThemeChanged;

    public ThemeData CurrentTheme => currentTheme;

    [Header("Themes")]
    [SerializeField] private ThemeData defaultTheme;
    [SerializeField] private ThemeData[] themes;

    [Header("Block Armada Art")]
    [Tooltip("On: the game uses the Block Armada themes below. Off: the original themes above, exactly as before.")]
    [SerializeField] private bool useBlockArmadaThemes = false;
    [SerializeField] private ThemeData blockArmadaDefaultTheme;
    [Tooltip("The sea waves, in order. A full board clear moves to the next one, like the original themes.")]
    [SerializeField] private ThemeData[] blockArmadaThemes;

    private bool UsingBlockArmada => useBlockArmadaThemes && blockArmadaDefaultTheme != null;
    private ThemeData ActiveDefault => UsingBlockArmada ? blockArmadaDefaultTheme : defaultTheme;
    private ThemeData[] ActiveThemes => UsingBlockArmada ? blockArmadaThemes : themes;

    [Header("Scene References")]
    [SerializeField] private Camera mainCamera;
    [SerializeField] private SpriteRenderer backgroundRenderer;
    [SerializeField] private Image backgroundImage;
    [SerializeField] private GridBoard gridBoard;
    [Tooltip("The frame drawn around the board. Themes with a board frame sprite replace it; others leave it exactly as it is.")]
    [SerializeField] private SpriteRenderer boardFrameRenderer;

    [Header("Block Armada HUD (used only with the Block Armada themes)")]
    [SerializeField] private BlockArmadaHud.Refs blockArmadaHud;

    [Header("Optional Tintable Objects")]
    [SerializeField] private List<Image> uiImages = new List<Image>();

    private ThemeData currentTheme;
    private int currentThemeIndex = -1;
    private Sequence transitionSequence;
    private GameObject gridGlowInstance;
    private ParticleSystem[] gridGlowParticleSystems;
    private Tween gridGlowStopTween;

    // The scene's own board frame, restored for themes without a frame sprite.
    private Sprite originalFrameSprite;
    private Color originalFrameColor;
    private Vector3 originalFrameScale;
    private int originalFrameOrder;

    private void Awake()
    {
        DOTween.SetTweensCapacity(500, 312);      // a wave's sweep starts a sequence for every cell and block
        if (instance == null)
            instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }

        if (boardFrameRenderer != null)
        {
            originalFrameSprite = boardFrameRenderer.sprite;
            originalFrameColor = boardFrameRenderer.color;
            originalFrameScale = boardFrameRenderer.transform.localScale;
            originalFrameOrder = boardFrameRenderer.sortingOrder;
        }
    }

    private void Start()
    {
        if (mainCamera == null)
            mainCamera = Camera.main;

        ApplyTheme(ActiveDefault, instant: true);

        if (UsingBlockArmada && ActiveDefault.backgroundSprite == null)
            Debug.LogWarning("[Block Armada] Theme " + ActiveDefault.name + " has no background sprite; the old background stays.");

        if (UsingBlockArmada && backgroundImage != null)
            BlockArmadaShips.Attach(backgroundImage.rectTransform, gridBoard);

        if (UsingBlockArmada)
            BlockArmadaHud.Attach(blockArmadaHud);

        if (GameManager.instance != null)
            GameManager.instance.OnLevelRestartedEvent += HandleOnLevelRestartedEvent;
    }

    private void OnDestroy()
    {
        if (GameManager.instance != null)
            GameManager.instance.OnLevelRestartedEvent -= HandleOnLevelRestartedEvent;
    }

    // Whenever the level restarts (e.g. after game over in Classic mode), the theme
    // should go back to the default one instead of staying on whatever theme was
    // reached via full-clears during the previous run.
    private void HandleOnLevelRestartedEvent(LevelData levelData)
    {
        boardClearedTween?.Kill();
        currentThemeIndex = -1;
        ApplyTheme(ActiveDefault, instant: true);
    }

    // ===== A game left in the middle (SavedGameKeeper) =====

    /// <summary>Which theme is on; -1 is the one a game starts with.</summary>
    public int ThemeIndex => currentThemeIndex;

    /// <summary>Back to the sea the game was in.</summary>
    public void Restore(SavedGame game)
    {
        if (game.theme == currentThemeIndex || ThemeAt(game.theme) == null) return;
        currentThemeIndex = game.theme;
        ApplyTheme(ThemeAt(game.theme), instant: true);
    }

    private ThemeData ThemeAt(int index) =>
        index < 0 ? ActiveDefault : ActiveThemes != null && index < ActiveThemes.Length ? ActiveThemes[index] : null;

    /// <summary>The theme and the colour a block's picture comes from; the theme that is on comes first.</summary>
    public SavedLook LookOf(Sprite sprite)
    {
        var look = new SavedLook { theme = currentThemeIndex, colour = ColourIn(currentTheme, sprite) };
        for (int i = -1; look.colour == SavedLook.NoColour && ActiveThemes != null && i < ActiveThemes.Length; i++)
            look = new SavedLook { theme = i, colour = ColourIn(ThemeAt(i), sprite) };
        return look;
    }

    /// <summary>The picture of a look; null when its theme is gone.</summary>
    public Sprite SpriteFor(SavedLook look)
    {
        Sprite[] colours = ThemeAt(look.theme)?.blockSpriteVariants;
        return colours != null && look.colour >= 0 && look.colour < colours.Length ? colours[look.colour] : null;
    }

    private static int ColourIn(ThemeData theme, Sprite sprite) =>
        theme == null || theme.blockSpriteVariants == null || sprite == null ? SavedLook.NoColour : System.Array.IndexOf(theme.blockSpriteVariants, sprite);

    // ===== Public API =====

    public void ApplyThemeToGrid(GridBoard board)
    {
        if (currentTheme == null || board == null)
            return;

        var gridCells = board.GetComponentsInChildren<GridCell>();
        foreach (var cell in gridCells)
        {
            if (currentTheme.gridCellSprite != null)
                cell.ApplyTheme(currentTheme.gridCellSprite, currentTheme.gridCellEmptyColor);
            else
                cell.ApplyThemeColor(currentTheme.gridCellEmptyColor);

            if (currentTheme.previewClearParticlePrefab != null)
                cell.SetPreviewClearParticlePrefab(currentTheme.previewClearParticlePrefab);
        }
    }

    /// <summary>
    /// Call whenever the player fully clears the grid. Advances to the next theme
    /// in the list each time (wrapping around), instead of switching by score.
    /// </summary>
    public void TriggerBoardCleared()
    {
        PlayBoardClearedParticle();

        // Emptying the whole board is the game's high point and its only theme-unlock trigger, so
        // how often it actually happens is worth knowing — it is the difference between a reward
        // players chase and one most of them never see.
        AnalyticsManager.instance?.SendEvent(
            AnalyticsManager.AnalyticsEvent.BoardCleared.ToString());

        // In Classic the last gems are still bursting: the new sea waits for them.
        boardClearedTween?.Kill();
        if (BlockArmadaClearFx.Current != null)
            boardClearedTween = DOVirtual.DelayedCall(ClearSweepDelay, AdvanceTheme, ignoreTimeScale: false).SetLink(gameObject);
        else
            AdvanceTheme();
    }

    private const float ClearSweepDelay = 0.77f;
    private Tween boardClearedTween;

    /// <summary>Moves to the next theme in the list, wrapping around (a board clear, or a new Block Armada wave).</summary>
    public void AdvanceTheme()
    {
        if (ActiveThemes == null || ActiveThemes.Length == 0)
            return;

        int nextIndex = (currentThemeIndex + 1) % ActiveThemes.Length;
        SwitchToTheme(nextIndex);
    }

    // Plays the outgoing theme's board-cleared particle (if assigned) at the grid's position.
    private void PlayBoardClearedParticle()
    {
        if (currentTheme == null || currentTheme.boardClearedParticlePrefab == null)
            return;

        Vector3 spawnPos = gridBoard != null ? gridBoard.transform.position : Vector3.zero;
        GameObject instance = Instantiate(currentTheme.boardClearedParticlePrefab, spawnPos, Quaternion.identity);

        // Its prefab goes up to order 5000: keep it under a dragged piece (120).
        foreach (var r in instance.GetComponentsInChildren<ParticleSystemRenderer>(true))
            r.sortingOrder = Mathf.Min(r.sortingOrder, 60);

        float maxDuration = 0f;
        foreach (var ps in instance.GetComponentsInChildren<ParticleSystem>(true))
        {
            ps.Play();
            float duration = ps.main.duration + ps.main.startLifetime.constantMax;
            if (duration > maxDuration)
                maxDuration = duration;
        }

        Destroy(instance, maxDuration > 0f ? maxDuration : 2f);
    }

    public void SwitchToTheme(int index)
    {
        if (ActiveThemes == null || index < 0 || index >= ActiveThemes.Length)
            return;

        if (currentThemeIndex == index)
            return;

        currentThemeIndex = index;
        ApplyTheme(ActiveThemes[index], instant: false);
    }

    public void ResetToDefault()
    {
        boardClearedTween?.Kill();
        currentThemeIndex = -1;
        ApplyTheme(ActiveDefault, instant: false);
    }

    // ===== Internal =====

    private void ApplyTheme(ThemeData theme, bool instant)
    {
        if (theme == null)
            return;

        // In Pirate mode the new sea runs across the board from its top left corner.
        bool sweep = !instant && currentTheme != null && currentTheme != theme && BlockArmadaFeatures.InPirate && gridBoard != null;
        sweepStart = sweep ? Time.time : float.NegativeInfinity;

        currentTheme = theme;
        float duration = instant ? 0f : theme.transitionDuration;

        transitionSequence?.Kill();
        transitionSequence = DOTween.Sequence();

        // Camera background color
        if (mainCamera != null)
        {
            if (instant)
                mainCamera.backgroundColor = theme.cameraBackgroundColor;
            else
                transitionSequence.Join(DOTween.To(() => mainCamera.backgroundColor,
                    c => mainCamera.backgroundColor = c,
                    theme.cameraBackgroundColor, duration));
        }

        // Background SpriteRenderer
        if (backgroundRenderer != null)
        {
            if (theme.backgroundSprite != null)
                backgroundRenderer.sprite = theme.backgroundSprite;

            if (instant)
                backgroundRenderer.color = theme.backgroundTint;
            else
                transitionSequence.Join(backgroundRenderer.DOColor(theme.backgroundTint, duration));
        }

        // Background UI Image
        if (backgroundImage != null)
        {
            if (theme.backgroundSprite != null)
                backgroundImage.sprite = theme.backgroundSprite;

            if (instant)
                backgroundImage.color = theme.backgroundTint;
            else
                transitionSequence.Join(backgroundImage.DOColor(theme.backgroundTint, duration));
        }

        if (sweep)
            AfterSweep(SweepSeconds * 0.5f, theme, () => ApplyBoardFrame(theme));
        else
            ApplyBoardFrame(theme);

        // Grid cells — apply sprite and/or color
        if (gridBoard != null)
        {
            var gridCells = gridBoard.GetComponentsInChildren<GridCell>();
            foreach (var gridCell in gridCells)
            {
                GridCell cell = gridCell;
                if (sweep)
                {
                    AfterSweep(SweepDelay(cell.gridPos), theme, () => { if (cell != null) ApplyToCell(cell, theme); });
                    continue;
                }
                ApplyToCell(cell, theme);
            }
        }

        // UI images tint
        foreach (var img in uiImages)
        {
            if (img == null) continue;
            if (instant)
                img.color = theme.uiPrimaryColor;
            else
                transitionSequence.Join(img.DOColor(theme.uiPrimaryColor, duration));
        }

        // Notify all ThemeBlock components (shapes + placed blocks)
        OnThemeChanged?.Invoke(theme, instant);

        ApplyGridGlowParticle(theme);
    }

    private void ApplyToCell(GridCell cell, ThemeData theme)
    {
        // Check if cell is occupied
        Color targetColor = gridBoard.IsOccupied(cell.gridPos) ? theme.gridCellOccupiedColor : theme.gridCellEmptyColor;

        if (theme.gridCellSprite != null)
            cell.ApplyTheme(theme.gridCellSprite, targetColor);
        else
            cell.ApplyThemeColor(targetColor);

        if (theme.previewClearParticlePrefab != null)
            cell.SetPreviewClearParticlePrefab(theme.previewClearParticlePrefab);
    }

    // ---- the sweep: a new theme crossing the board corner to corner (Pirate mode) ----

    private const float SweepSeconds = 0.7f;
    private float sweepStart = float.NegativeInfinity;

    /// <summary>
    /// How far the sweep has come, counted in diagonals from the top left cell (0) to the bottom
    /// right one; negative when no sweep is running.
    /// </summary>
    public float SweepFront
    {
        get
        {
            float age = Time.time - sweepStart;
            return gridBoard == null || age < 0f || age >= SweepSeconds ? -1f : Mathf.Max(0f, age / SweepSeconds * Diagonals - 0.5f);
        }
    }

    private int Diagonals => gridBoard.Columns + gridBoard.Rows + 1;

    // Seconds until the sweep reaches a cell.
    private float SweepDelay(Vector2Int cell) =>
        Mathf.Max(0f, (cell.x + gridBoard.Rows - 1 - cell.y + 0.5f) / Diagonals * SweepSeconds - (Time.time - sweepStart));

    // Runs an action later, unless the theme has changed again by then.
    private void AfterSweep(float seconds, ThemeData theme, System.Action action) =>
        DOVirtual.DelayedCall(seconds, () => { if (currentTheme == theme) action(); }, ignoreTimeScale: false).SetLink(gameObject);

    // Swaps the grid-glow particle instance to match the active theme, ready to be
    // burst-played by PlayGridGlowBurst() — it no longer plays continuously.
    // A theme with a board frame sprite draws a whole board behind the cells,
    // sized so its 8x8 slots line up with the grid (the Block Armada boards
    // are 184 game px for 176 px of cells: a 4 px frame on each side).
    private const float BoardImageToCells = 184f / 176f;

    private void ApplyBoardFrame(ThemeData theme)
    {
        if (boardFrameRenderer == null)
            return;

        if (theme.boardFrameSprite == null)
        {
            boardFrameRenderer.sprite = originalFrameSprite;
            boardFrameRenderer.color = originalFrameColor;
            boardFrameRenderer.transform.localScale = originalFrameScale;
            boardFrameRenderer.sortingOrder = originalFrameOrder;
            return;
        }

        boardFrameRenderer.sprite = theme.boardFrameSprite;
        boardFrameRenderer.color = Color.white;
        boardFrameRenderer.sortingOrder = 0;      // behind the cells (1) and blocks (2)

        if (gridBoard != null)
        {
            Vector2 spriteSize = theme.boardFrameSprite.bounds.size;
            float targetW = gridBoard.width * gridBoard.cellSize * BoardImageToCells;
            float targetH = gridBoard.height * gridBoard.cellSize * BoardImageToCells;
            Vector3 parentScale = boardFrameRenderer.transform.parent != null
                ? boardFrameRenderer.transform.parent.lossyScale : Vector3.one;
            boardFrameRenderer.transform.localScale = new Vector3(
                targetW / spriteSize.x / parentScale.x,
                targetH / spriteSize.y / parentScale.y, 1f);
        }
    }

    private void ApplyGridGlowParticle(ThemeData theme)
    {
        gridGlowStopTween?.Kill();

        if (gridGlowInstance != null)
        {
            Destroy(gridGlowInstance);
            gridGlowInstance = null;
            gridGlowParticleSystems = null;
        }

        if (theme.gridGlowParticlePrefab == null)
            return;

        // Parented to ThemeManager's own transform rather than gridBoard's — GridBoard.BuildGrid()
        // destroys all of its transform's children whenever the grid is (re)built (e.g. every
        // adventure level), which was destroying this particle moments after it spawned.
        Vector3 spawnPos = gridBoard != null ? gridBoard.transform.position : transform.position;
        gridGlowInstance = Instantiate(theme.gridGlowParticlePrefab, transform);
        gridGlowInstance.transform.position = spawnPos;

        gridGlowParticleSystems = gridGlowInstance.GetComponentsInChildren<ParticleSystem>(true);
        foreach (var ps in gridGlowParticleSystems)
        {
            var main = ps.main;
            main.loop = true;
            main.stopAction = ParticleSystemStopAction.None;
        }

        gridGlowInstance.SetActive(false);
    }

    /// <summary>
    /// Plays the current theme's grid-glow particle for exactly <paramref name="duration"/>
    /// seconds, then stops it. Meant to be called alongside the "Amazing" (multi-line clear)
    /// popup so the glow is only visible while that popup is on screen.
    /// </summary>
    public void PlayGridGlowBurst(float duration)
    {
        if (gridGlowInstance == null || gridGlowParticleSystems == null)
            return;

        gridGlowStopTween?.Kill();

        gridGlowInstance.SetActive(true);
        foreach (var ps in gridGlowParticleSystems)
            ps.Play();

        gridGlowStopTween = DOVirtual.DelayedCall(duration, StopGridGlowBurst);
    }

    /// <summary>
    /// Stops the grid-glow particle immediately, e.g. if the "Amazing" popup is
    /// dismissed early (a new combo starts before the previous one finished).
    /// </summary>
    public void StopGridGlowBurst()
    {
        gridGlowStopTween?.Kill();

        if (gridGlowParticleSystems == null)
            return;

        foreach (var ps in gridGlowParticleSystems)
            ps.Stop();
        if (gridGlowInstance != null)
            gridGlowInstance.SetActive(false);
    }
}
