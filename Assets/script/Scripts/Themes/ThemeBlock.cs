using UnityEngine;
using DG.Tweening;

// Attach this to every block prefab (the child GameObjects of a Shape).
// It auto-registers with ThemeManager and updates sprite/color on theme change.
public class ThemeBlock : MonoBehaviour
{
    private SpriteRenderer sr;
    private Sprite originalSprite;
    private Vector3 originalScale;
    private bool isPlacedOnGrid;

    /// <summary>
    /// Call this after placing the block on the grid so the theme uses squareColor instead of blockColor.
    /// </summary>
    public void MarkAsPlaced()
    {
        isPlacedOnGrid = true;
        // Re-apply current theme with placed color
        if (ThemeManager.instance != null && ThemeManager.instance.CurrentTheme != null)
            ApplyTheme(ThemeManager.instance.CurrentTheme, instant: true);
    }

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            originalSprite = sr.sprite;
            originalScale = transform.localScale;
        }
    }

    private void OnEnable()
    {
        ThemeManager.OnThemeChanged += HandleThemeChanged;

        if (ThemeManager.instance != null && ThemeManager.instance.CurrentTheme != null)
            ApplyTheme(ThemeManager.instance.CurrentTheme, instant: true);
    }

    private void OnDisable()
    {
        ThemeManager.OnThemeChanged -= HandleThemeChanged;
    }

    // Classic: a piece never changes colour by being placed. A run starts in mixed colours, and
    // clearing the whole board brings a new sea with one colour of its own: the pieces waiting in
    // the tray take it at once, together with the board.
    // Adventure: while still sitting in the shape tray (not yet placed), a block keeps
    // whatever theme it spawned with — a full-board-clear theme switch shouldn't
    // visibly change a shape the player is currently looking at/deciding whether
    // to place. MarkAsPlaced() re-applies the current theme once it lands on the
    // grid, so the swap still happens, just deferred until the block is placed.
    private void HandleThemeChanged(ThemeData theme, bool instant)
    {
        if (BlockArmadaFeatures.InPirate)
        {
            // A new sea leaves the pieces already here as they are; only a run starting over
            // (an instant change) dresses them anew.
            if (!instant) return;
            keptSprite = null;
        }
        else if (!isPlacedOnGrid && !BlockArmadaFeatures.InClassic)
            return;
        ApplyTheme(theme, instant);
    }

    // Pirate mode: the picture this block first appeared with. It keeps it when it is placed and
    // through every new sea. Serialized so that a copy (the drag ghost) has it too.
    [SerializeField, HideInInspector] private Sprite keptSprite;

    // One colour per piece: taken from the parent Shape while the block still sits in it,
    // and kept after the block is moved onto the board.
    private int variantSeed = -1;

    /// <summary>The colour the block wears, to be kept with a game left in the middle and given back to it.</summary>
    public SavedLook Look
    {
        get => sr != null && ThemeManager.instance != null ? ThemeManager.instance.LookOf(sr.sprite) : new SavedLook();
        set
        {
            if (sr == null || ThemeManager.instance == null || value == null || value.colour == SavedLook.NoColour) return;
            variantSeed = value.colour;
            // In Pirate mode a block keeps the colour of the sea it came in, not of the sea now.
            if (BlockArmadaFeatures.InPirate) keptSprite = ThemeManager.instance.SpriteFor(value);
            ApplyTheme(ThemeManager.instance.CurrentTheme, instant: true);
        }
    }

    private Sprite PickThemeSprite(ThemeData theme)
    {
        var variants = theme.blockSpriteVariants;
        if (variants != null && variants.Length > 0)
        {
            if (variantSeed < 0)
            {
                // A copy of a themed block (e.g. the drag ghost) keeps the colour it was copied with.
                int already = System.Array.IndexOf(variants, sr.sprite);
                if (already >= 0)
                    variantSeed = already;
            }
            if (variantSeed < 0)
            {
                var shape = GetComponentInParent<Shape>();
                variantSeed = shape != null ? shape.ColorVariant : Random.Range(0, 1000);
            }
            var pick = variants[variantSeed % variants.Length];
            if (pick != null)
                return pick;
        }
        return theme.blockSprite;
    }

    private void ApplyTheme(ThemeData theme, bool instant)
    {
        if (sr == null || theme == null)
            return;

        // Lazy-capture originals the first time we run, after sprite is guaranteed set
        if (originalSprite == null && sr.sprite != null)
        {
            originalSprite = sr.sprite;
            originalScale  = transform.localScale;
        }

        bool keeps = BlockArmadaFeatures.InPirate;
        Sprite themeSprite = keeps && keptSprite != null ? keptSprite : PickThemeSprite(theme);
        if (keeps) keptSprite = themeSprite;
        if (themeSprite != null)
        {
            sr.sprite = themeSprite;
        }
        else
        {
            // No sprite in theme — revert to original
            if (originalSprite != null)
                sr.sprite = originalSprite;
        }

        // Choose color based on whether this block is placed on grid or still in shape tray
        Color targetColor = theme.blockColor;
        if (isPlacedOnGrid)
        {
            // Use squareColor if it has non-zero alpha, otherwise fallback to blockColor
            if (theme.squareColor.a > 0f)
                targetColor = theme.squareColor;
        }

        float duration = instant ? 0f : theme.transitionDuration;
        if (instant)
            sr.color = targetColor;
        else
            sr.DOColor(targetColor, duration);
    }
}
