using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Block Armada's look for the revive offer ("no moves: watch an ad to keep playing"), used with the
// Block Armada themes. Only the graphics change: the veil, the card, the countdown ring, the button
// and the words. What the offer does (the countdown, the ad, the revive) stays ReviveManager's job:
// it still writes the seconds into its own countdown text and the ring's fill, and this just shows
// them in the new look. Built the first time the offer is shown (a TMP can't be styled while its
// object is off), added to the popup by BlockArmadaHud.
public class BlockArmadaReviveSkin : MonoBehaviour
{
    private static readonly Color Gold = new Color(1f, 0.85f, 0.29f);
    private static readonly Color Ink = new Color32(6, 20, 42, 255);
    private static readonly Color Sky = new Color32(191, 233, 255, 255);

    private TMP_FontAsset font;
    private ReviveManager manager;
    private bool built;
    private Text sourceNumber;
    private TextMeshProUGUI number, title;

    public static void Attach(ReviveManager manager, TMP_FontAsset font)
    {
        GameObject popup = manager != null ? manager.RevivePopup : null;
        if (popup == null || popup.GetComponent<BlockArmadaReviveSkin>() != null) return;
        var skin = popup.AddComponent<BlockArmadaReviveSkin>();
        skin.manager = manager;
        skin.font = font;
    }

    private void OnEnable()
    {
        if (built) return;
        built = true;
        try { Build(); }
        catch (System.Exception e) { Debug.LogWarning("[BlockArmadaReviveSkin] " + e.Message); }
    }

    private void Update()
    {
        // The seconds ReviveManager writes, shown in the pixel font.
        if (number != null && sourceNumber != null && number.text != sourceNumber.text)
            number.text = sourceNumber.text;
        string why = manager != null && manager.ShipSank ? "SHIP SUNK!" : "OUT OF MOVES!";
        if (title != null && title.text != why) title.text = why;
    }

    private void Build()
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        var root = (RectTransform)transform;
        if (decor == null || root == null) return;
        float k = root.rect.width / 195f;       // canvas units per game pixel

        // Everything the offer already had, found by what it is.
        Image ring = manager.CountdownCircle;
        Text oldNumber = manager.CountdownText;
        Button button = GetComponentInChildren<Button>(true);
        Image disc = null;
        foreach (Image img in GetComponentsInChildren<Image>(true))
            if (img != ring && img != (button != null ? button.GetComponent<Image>() : null) && img.GetComponent<Text>() == null)
                disc = img;                      // the dark circle behind the number

        // The veil and the card go behind everything.
        RectTransform veil = Child(root, "BA_Veil");
        veil.anchorMin = Vector2.zero;
        veil.anchorMax = Vector2.one;
        veil.offsetMin = veil.offsetMax = Vector2.zero;
        var veilImg = veil.gameObject.AddComponent<Image>();
        veilImg.color = new Color(0.01f, 0.07f, 0.15f, 0.7f);
        veilImg.raycastTarget = true;           // no taps through to the board
        veil.SetAsFirstSibling();

        RectTransform card = Place(root, "BA_Card", 0f, 2f, 143f, 128f, k);
        var cardImg = card.gameObject.AddComponent<Image>();
        cardImg.sprite = decor.panelPause;
        cardImg.raycastTarget = false;
        BlockArmadaPopupSkin.Slice(cardImg, 8f);
        card.SetSiblingIndex(1);

        title = Words(root, "BA_Title", "OUT OF MOVES!", 0f, 73f, 130f, 16f, k, Gold, 0.3f);
        Words(root, "BA_Caption", AdsManager.HasAds ? "WATCH AN AD TO CONTINUE" : "KEEP ON PLAYING", 0f, -4f, 112f, 7f, k, Sky, 0.25f);

        // The countdown: a gold ring that empties around a dark disc with the seconds in it.
        if (ring != null)
        {
            Fit((RectTransform)ring.transform, 0f, 36f, 50f, 50f, k);
            ring.color = Gold;
            ring.raycastTarget = false;
        }
        if (disc != null)
        {
            Fit((RectTransform)disc.transform, 0f, 36f, 38f, 38f, k);
            disc.color = new Color32(12, 38, 78, 255);
            disc.raycastTarget = false;
        }
        if (oldNumber != null)
        {
            oldNumber.color = new Color(1f, 1f, 1f, 0f);     // ReviveManager keeps writing into it
            oldNumber.raycastTarget = false;
            sourceNumber = oldNumber;
        }
        number = Words(root, "BA_Seconds", oldNumber != null ? oldNumber.text : "", 0f, 36f, 30f, 22f, k, Color.white, 0.3f);

        // The button: a green pill that says what it does.
        if (button != null)
        {
            var brt = (RectTransform)button.transform;
            Fit(brt, 0f, -33f, 115f, 29f, k);
            Image b = button.GetComponent<Image>();
            if (b != null)
            {
                b.sprite = decor.buttonGreen;
                b.color = Color.white;
                BlockArmadaPopupSkin.Slice(b, 5f);
            }
            foreach (TextMeshProUGUI t in button.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                t.text = "REVIVE";
                BlockArmadaPopupSkin.Text(t, font, Color.white, 0.3f);
                t.alignment = TextAlignmentOptions.Center;
                t.enableAutoSizing = true;
                t.fontSizeMin = 8f;
                t.fontSizeMax = 10f * k;
                var lt = t.rectTransform;
                lt.anchorMin = Vector2.zero;
                lt.anchorMax = Vector2.one;
                lt.offsetMin = new Vector2(8f * k, 6f * k);
                lt.offsetMax = new Vector2(-8f * k, -6f * k);
            }
            foreach (Image other in button.GetComponentsInChildren<Image>(true))
                if (other != b) other.enabled = false;
            brt.SetAsLastSibling();
        }
    }

    private static RectTransform Child(RectTransform parent, string name)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    // Centred at (x, y) game px from the middle of the screen (y up), w x h game px.
    private static RectTransform Place(RectTransform parent, string name, float x, float y, float w, float h, float k)
    {
        RectTransform rt = Child(parent, name);
        Fit(rt, x, y, w, h, k);
        return rt;
    }

    private static void Fit(RectTransform rt, float x, float y, float w, float h, float k)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h) * k;
        rt.anchoredPosition = new Vector2(x, y) * k;
        rt.localScale = Vector3.one;
    }

    private TextMeshProUGUI Words(RectTransform parent, string name, string s, float x, float y, float w, float h, float k, Color color, float outline)
    {
        var t = Place(parent, name, x, y, w, h, k).gameObject.AddComponent<TextMeshProUGUI>();
        t.text = s;
        t.raycastTarget = false;
        BlockArmadaPopupSkin.Text(t, font, color, outline);
        t.alignment = TextAlignmentOptions.Center;
        t.enableAutoSizing = true;
        t.fontSizeMin = 4f;
        t.fontSizeMax = 300f;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }
}
