using UnityEngine;
using UnityEngine.UI;

// A big word in Block Armada's pixel letters where a picture of a word used to be: the words of
// plain Classic and Adventure (ComboUIBridge). It sits in the picture's place and grows, shrinks and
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

    /// <summary>Shows a word, in one line or two (split by a line break), in other colours if given.</summary>
    public void Say(string word, Color32[] newLetters = null, Color32? newShadow = null)
    {
        if (newLetters != null && newLetters != letters) { letters = newLetters; shown = null; }
        if (newShadow.HasValue) shadow = newShadow.Value;
        RectTransform rt = layer.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        Canvas canvas = GetComponentInParent<Canvas>(true);
        if (canvas != null) rt.sizeDelta = Size * (((RectTransform)canvas.rootCanvas.transform).rect.width / BlockArmadaLayout.W);

        if (word == shown) return;
        shown = word;
        int k = size;
        string[] lines = word.Split('\n');
        foreach (string line in lines)
            while (k > 1 && BlockArmadaPixelFont.Width(line, k) > MaxWidth) k--;
        float step = 7f * k + 3f, y = Size.y * 0.5f - (lines.Length - 1) * step * 0.5f;
        layer.Begin();
        foreach (string line in lines)
        {
            BlockArmadaPixelArt.Letters(layer, line, Size.x * 0.5f, y, k, letters, shadow);
            y += step;
        }
        layer.End();
    }
}
