using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Block Armada top bar, laid over the game's own HUD elements:
//   [home] [star  score] [BEST  best] [settings]
// and a coin box between the two ships. It moves and restyles the existing
// objects (the back button, the score texts, the coins text, the settings
// button) instead of replacing them, so every script that drives them keeps
// working. Positions are in Block Armada game pixels (the screen is 195 wide).
// ThemeManager adds this only while the Block Armada themes are on.
public class BlockArmadaHud : MonoBehaviour
{
    [System.Serializable]
    public class Refs
    {
        public RectTransform backButton;
        public RectTransform settingsButton;
        public TextMeshProUGUI scoreText;
        public TextMeshProUGUI bestText;
        public TextMeshProUGUI coinsText;
        public Image oldCoinImage;
    }

    private const float ScreenW = 195f;

    private static readonly Rect HomeRect = new Rect(5f, 5f, 26f, 29f);
    private static readonly Rect ScoreRect = new Rect(35f, 7f, 64f, 25f);
    private static readonly Rect BestRect = new Rect(103f, 7f, 64f, 25f);
    private static readonly Rect SettingsRect = new Rect(170f, 6f, 22f, 22f);
    private static readonly Rect CoinsRect = new Rect(74f, 36f, 50f, 20f);

    private static readonly Color Gold = new Color(1f, 0.84f, 0.35f, 1f);

    private struct Placed { public RectTransform rt; public Rect rect; }
    private readonly System.Collections.Generic.List<Placed> placed = new System.Collections.Generic.List<Placed>();
    private Vector2Int laidOutFor;

    public static BlockArmadaHud Attach(Refs refs)
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        if (refs == null || decor == null) return null;

        var hud = new GameObject("BlockArmadaHud").AddComponent<BlockArmadaHud>();
        hud.Build(refs, decor);
        return hud;
    }

    private void Build(Refs r, BlockArmadaDecor decor)
    {
        // Home: the back button wears the home square; its arrow is hidden.
        if (r.backButton != null && decor.homeButton != null)
        {
            var img = r.backButton.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = decor.homeButton;
                img.color = Color.white;
                img.preserveAspect = false;
            }
            for (int i = 0; i < r.backButton.childCount; i++)
                r.backButton.GetChild(i).gameObject.SetActive(false);
            Track(r.backButton, HomeRect);
        }

        // Score: a box with the star, the number on its right.
        if (r.scoreText != null)
        {
            RectTransform box = MakeBox(CanvasRoot(r.scoreText.transform), "BA_ScoreBox", decor.hudBox, ScoreRect,
                                        r.scoreText.transform.parent);
            MakeIcon(box, "Star", decor.starIcon, new Rect(4f, 6f, 13.5f, 12f), ScoreRect);
            FitText(r.scoreText, box, 19f, 4f, Color.white);
        }

        // Best: a box with a small BEST label and the number.
        if (r.bestText != null)
        {
            RectTransform box = MakeBox(CanvasRoot(r.bestText.transform), "BA_BestBox", decor.hudBox, BestRect,
                                        r.bestText.transform.parent);
            var label = new GameObject("BestLabel", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(box, false);
            label.font = r.bestText.font;
            label.text = "BEST";
            label.color = Gold;
            label.raycastTarget = false;
            FitText(label, box, 5f, 64f - 22f, Gold);
            FitText(r.bestText, box, 26f, 5f, Color.white);
        }

        // Coins: their own box between the ships, coin icon on the left.
        if (r.coinsText != null)
        {
            RectTransform box = MakeBox(CanvasRoot(r.coinsText.transform), "BA_CoinsBox", decor.hudBox, CoinsRect, null);
            MakeIcon(box, "Coin", decor.coinIcon, new Rect(4f, 3f, 14f, 14f), CoinsRect);
            FitText(r.coinsText, box, 20f, 4f, Color.white);
            if (r.oldCoinImage != null) r.oldCoinImage.enabled = false;
        }

        // Settings: same button, moved into the bar.
        if (r.settingsButton != null)
            Track(r.settingsButton, SettingsRect);

        Layout();
    }

    private static RectTransform CanvasRoot(Transform t)
    {
        Canvas c = t.GetComponentInParent<Canvas>();
        return c != null ? (RectTransform)c.rootCanvas.transform : null;
    }

    // A box image placed in a canvas root. With a parent given (the text's own
    // parent), it is placed there instead, so it shows and hides with it (the
    // score texts are hidden in Adventure by turning their parent off).
    private RectTransform MakeBox(RectTransform root, string boxName, Sprite sprite, Rect rect, Transform parent)
    {
        var go = new GameObject(boxName, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent != null ? parent : root, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        Track(rt, rect);
        return rt;
    }

    // An icon inside a box, its rect given in game px relative to the box.
    private static void MakeIcon(RectTransform box, string iconName, Sprite sprite, Rect r, Rect boxRect)
    {
        if (sprite == null) return;
        var go = new GameObject(iconName, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(box, false);
        rt.anchorMin = new Vector2(r.x / boxRect.width, 1f - (r.y + r.height) / boxRect.height);
        rt.anchorMax = new Vector2((r.x + r.width) / boxRect.width, 1f - r.y / boxRect.height);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        img.preserveAspect = true;
    }

    // Moves a text into a box, filling it between the given left and right
    // margins (game px), sized to fit.
    private static void FitText(TextMeshProUGUI text, RectTransform box, float left, float right, Color color)
    {
        RectTransform rt = text.rectTransform;
        rt.SetParent(box, false);
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        float w = box.GetComponent<Image>() != null ? BoxWidth(box) : 64f;
        rt.anchorMin = new Vector2(left / w, 0.18f);
        rt.anchorMax = new Vector2(1f - right / w, 0.86f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        text.enableAutoSizing = true;
        text.fontSizeMin = 4f;
        text.fontSizeMax = 200f;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.margin = Vector4.zero;               // the coins text had a wide old margin that squeezed it
        text.enableVertexGradient = false;        // the old blue-purple gradient fades the numbers on the boxes
        text.colorGradientPreset = null;
        text.color = color;
    }

    private static float BoxWidth(RectTransform box)
    {
        if (box.name == "BA_CoinsBox") return CoinsRect.width;
        return ScoreRect.width;      // the score and best boxes share a width
    }

    private void Track(RectTransform rt, Rect rect)
    {
        placed.Add(new Placed { rt = rt, rect = rect });
    }

    // Places every tracked element at its game-pixel rect, measured from the
    // top left of its canvas. Run again whenever the screen size changes.
    private void Layout()
    {
        laidOutFor = new Vector2Int(Screen.width, Screen.height);
        foreach (Placed p in placed)
        {
            if (p.rt == null) continue;
            RectTransform root = CanvasRoot(p.rt);
            RectTransform parent = p.rt.parent as RectTransform;
            if (root == null || parent == null) continue;

            float k = root.rect.width / ScreenW;      // canvas units per game pixel

            // The rect is given relative to the canvas root's top left; convert
            // that point into the parent's space.
            Vector3 topLeftWorld = root.TransformPoint(new Vector3(root.rect.xMin + p.rect.x * k,
                                                                     root.rect.yMax - p.rect.y * k, 0f));
            Vector2 local = parent.InverseTransformPoint(topLeftWorld);
            Vector2 parentScale = new Vector2(parent.lossyScale.x / root.lossyScale.x,
                                              parent.lossyScale.y / root.lossyScale.y);

            p.rt.localScale = Vector3.one;
            p.rt.localRotation = Quaternion.identity;
            p.rt.anchorMin = p.rt.anchorMax = parent.pivot;
            p.rt.pivot = new Vector2(0f, 1f);
            // The anchor sits on the parent's pivot, and InverseTransformPoint
            // measures from the pivot too, so the local point is the position.
            p.rt.anchoredPosition = local;
            p.rt.sizeDelta = new Vector2(p.rect.width * k / parentScale.x, p.rect.height * k / parentScale.y);
        }
    }

    private int framesSinceBuild;

    private void Update()
    {
        // The canvases may not have their final size on the first frames, so
        // lay out again for a few frames, then only when the screen changes.
        if (framesSinceBuild++ < 5 || laidOutFor.x != Screen.width || laidOutFor.y != Screen.height)
            Layout();
    }
}
