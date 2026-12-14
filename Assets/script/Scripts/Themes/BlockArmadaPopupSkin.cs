using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Block Armada's look for the Adventure popups (level start, level failed, level complete), used
// with the Block Armada themes. Only the graphics change: the panel, the button, the font and the
// colours. What the popups do is untouched. Applied once by BlockArmadaHud.
public static class BlockArmadaPopupSkin
{
    private static readonly Color Gold = new Color(1f, 0.85f, 0.29f);
    private static readonly Color Ink = new Color32(6, 20, 42, 255);
    private static readonly Color Veil = new Color(0.01f, 0.07f, 0.15f);

    /// <summary>Skins every Adventure popup in the scene, hidden ones too. Their own font stays (it fits their sizes).</summary>
    public static void SkinAll(TMP_FontAsset font)
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        if (decor == null) return;
        foreach (var p in Object.FindObjectsByType<AdventureLevelStartPopup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            p.ApplyBlockArmadaSkin(decor, null);
        foreach (var p in Object.FindObjectsByType<AdventureLevelFailPopup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            p.ApplyBlockArmadaSkin(decor, null);
        foreach (var p in Object.FindObjectsByType<AdventureLevelCompletePopup>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            p.ApplyBlockArmadaSkin(decor, null);
    }

    /// <summary>The panel, its veil, a gold title, a light second line and a green button.</summary>
    public static void Skin(BlockArmadaDecor decor, TMP_FontAsset font, RectTransform panel, Image overlay,
        TextMeshProUGUI title, TextMeshProUGUI line, Button button, bool tall)
    {
        if (panel != null)
        {
            // The card is drawn by plain coloured images under the panel (a frame with the card
            // inside). The innermost one gets the panel art; the frames around it are hidden.
            foreach (Image img in panel.GetComponentsInChildren<Image>(true))
            {
                if (img.transform == panel) continue;
                if (button != null && img.transform.IsChildOf(button.transform)) continue;
                if (img.GetComponentInParent<Button>(true) != null) continue;
                if (img.GetComponent<TMP_Text>() != null) continue;
                bool frame = false;
                foreach (Transform ch in img.transform)
                    if (ch.GetComponent<Image>() != null) { frame = true; break; }
                if (frame)
                {
                    img.color = new Color(1f, 1f, 1f, 0f);
                    continue;
                }
                img.sprite = tall ? decor.panelEnd : decor.panelPause;
                img.color = Color.white;
                Slice(img, 8f);
            }
        }
        if (overlay != null)
        {
            float a = overlay.color.a;
            overlay.color = new Color(Veil.r, Veil.g, Veil.b, a);
        }
        Text(title, font, Gold, 0.3f);
        Text(line, font, new Color32(191, 233, 255, 255), 0.25f);
        if (button != null)
        {
            Image b = button.GetComponent<Image>();
            if (b != null)
            {
                b.sprite = decor.buttonGreen;
                b.color = Color.white;
                Slice(b, 5f);
                // Block Armada's buttons are wide pills, not squares: same width, a third as tall.
                var rt = (RectTransform)button.transform;
                if (rt.sizeDelta.y > rt.sizeDelta.x * 0.6f)
                    rt.sizeDelta = new Vector2(rt.sizeDelta.x * 1.2f, rt.sizeDelta.x * 0.36f);
            }
            foreach (TextMeshProUGUI t in button.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                Text(t, font, Color.white, 0.3f);
                if (t.transform.parent == button.transform)
                {
                    // The label sat under the old square's icon; on the pill it fills the middle.
                    var lt = t.rectTransform;
                    lt.anchorMin = new Vector2(0f, 0f);
                    lt.anchorMax = new Vector2(1f, 1f);
                    lt.pivot = new Vector2(0.5f, 0.5f);
                    lt.offsetMin = new Vector2(10f, 6f);
                    lt.offsetMax = new Vector2(-10f, -6f);
                    lt.anchoredPosition = Vector2.zero;
                    t.alignment = TextAlignmentOptions.Center;
                }
            }
            // Any other picture on the old button (an icon over the square) would sit on the pill.
            foreach (Image other in button.GetComponentsInChildren<Image>(true))
                if (other != b) other.enabled = false;
        }
    }

    public static void Text(TextMeshProUGUI t, TMP_FontAsset font, Color color, float outline)
    {
        if (t == null) return;
        if (font != null) t.font = font;
        t.color = color;
        t.fontStyle = FontStyles.Normal;
        t.outlineWidth = outline;
        t.outlineColor = Ink;
    }

    // A 9-slice art drawn at Block Armada's scale: its border shows `gamePx` game pixels wide
    // (the art is 2x, so its border is 2 * gamePx pixels).
    private static void Slice(Image img, float gamePx)
    {
        if (img.sprite == null) return;
        img.type = Image.Type.Sliced;
        img.fillCenter = true;
        Canvas c = img.canvas;
        if (c == null) return;
        var root = (RectTransform)c.rootCanvas.transform;
        float k = root.rect.width / 195f;   // canvas units per game pixel
        float border = img.sprite.border.x > 0f ? img.sprite.border.x : 2f * gamePx;
        // Drawn border size = border / (ppu * multiplier) * referencePixelsPerUnit; we want gamePx * k.
        img.pixelsPerUnitMultiplier = border * c.referencePixelsPerUnit / (img.sprite.pixelsPerUnit * Mathf.Max(0.0001f, gamePx * k));
    }
}
