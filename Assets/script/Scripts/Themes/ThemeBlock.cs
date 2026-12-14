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

    // While still sitting in the shape tray (not yet placed), a block keeps
    // whatever theme it spawned with — a full-board-clear theme switch shouldn't
    // visibly change a shape the player is currently looking at/deciding whether
    // to place. MarkAsPlaced() re-applies the current theme once it lands on the
    // grid, so the swap still happens, just deferred until the block is placed.
    private void HandleThemeChanged(ThemeData theme, bool instant)
    {
        if (!isPlacedOnGrid)
            return;

        ApplyTheme(theme, instant);
    }

    // One colour per piece: taken from the parent Shape while the block still sits in it,
    // and kept after the block is moved onto the board.
    private int variantSeed = -1;

    // The scale factor this component last applied on top of the block's own scale, so it can
    // be swapped for another without disturbing the scale that the tray, drag and placement
    // code (and re-parenting) give the block. 1 = untouched, which is all old themes ever use.
    private float appliedSizeFactor = 1f;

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

    private void ApplySizeFactor(ThemeData theme)
    {
        float factor = 1f;
        if (theme.matchOriginalSpriteSize && originalSprite != null && sr.sprite != null)
        {
            float from = Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y);
            float to = Mathf.Max(originalSprite.bounds.size.x, originalSprite.bounds.size.y);
            if (from > 0.0001f)
                factor = to / from * Mathf.Max(0.01f, theme.blockSizeMultiplier);
        }

        if (Mathf.Approximately(factor, appliedSizeFactor))
            return;

        transform.localScale *= factor / appliedSizeFactor;
        appliedSizeFactor = factor;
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

        Sprite themeSprite = PickThemeSprite(theme);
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

        ApplySizeFactor(theme);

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
