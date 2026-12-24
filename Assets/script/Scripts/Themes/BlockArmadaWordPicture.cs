using UnityEngine;
using UnityEngine.UI;

// A big word in Block Armada's pixel letters where a picture of a word used to be: plain Classic's
// COMBO and AMAZING popups (ComboUIBridge). It sits in the picture's place and grows, shrinks and
// hides with it.
public class BlockArmadaWordPicture : MonoBehaviour
{
    private static readonly Vector2 Size = new Vector2(190f, 44f);     // game pixels
    private const float MaxWidth = 180f;
    /// <summary>Letter sizes: Small fits between the ships, over the board.</summary>
    public const int Large = 3, Small = 2;

    private BlockArmadaPixelLayer layer;
    private Color32[] letters;
    private Color32 shadow;
    private int size;
    private string shown;

    /// <summary>Hides the picture's own images and puts a word there instead.</summary>
    public static BlockArmadaWordPicture Replace(RectTransform picture, Color32[] letters, Color32 shadow, int size = Large)
    {
        foreach (Image image in picture.GetComponentsInChildren<Image>(true)) image.enabled = false;
        var word = picture.gameObject.AddComponent<BlockArmadaWordPicture>();
        word.letters = letters;
        word.shadow = shadow;
        word.size = size;
        word.layer = BlockArmadaPixelLayer.Create(picture, "BA_Word", Size);
        return word;
    }

    public void Say(string word)
    {
        RectTransform rt = layer.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        Canvas canvas = GetComponentInParent<Canvas>(true);
        if (canvas != null) rt.sizeDelta = Size * (((RectTransform)canvas.rootCanvas.transform).rect.width / BlockArmadaLayout.W);

        if (word == shown) return;
        shown = word;
        int k = size;
        while (k > 1 && BlockArmadaPixelFont.Width(word, k) > MaxWidth) k--;
        layer.Begin();
        BlockArmadaPixelArt.Letters(layer, word, Size.x * 0.5f, Size.y * 0.5f, k, letters, shadow);
        layer.End();
    }
}
