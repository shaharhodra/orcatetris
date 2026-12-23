using DG.Tweening;
using TMPro;
using UnityEngine;

// Small shared pieces for the Block Armada features: words that pop up over the
// game, an overlay sprite that follows a block, and whether play is interrupted.
public static class BlockArmadaFx
{
    private static PopUpService[] popups;
    private static SettingsMenuController[] settings;
    private static ReviveManager revive;
    private static int cachedFor = -1;

    /// <summary>A popup, the revive offer or the settings panel is up: the clock and the enemies wait.</summary>
    public static bool PopupShowing()
    {
        int frameScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
        if (cachedFor != frameScene || revive == null && popups == null)
        {
            cachedFor = frameScene;
            popups = Object.FindObjectsByType<PopUpService>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            settings = Object.FindObjectsByType<SettingsMenuController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            revive = Object.FindFirstObjectByType<ReviveManager>();
        }
        if (revive != null && revive.IsPopupOpen) return true;
        if (popups != null)
            foreach (PopUpService p in popups)
                if (p != null && p.gameObject.activeInHierarchy) return true;
        if (settings != null)
            foreach (SettingsMenuController s in settings)
                if (s != null && s.IsOpen) return true;
        return false;
    }

    /// <summary>A big word across the middle of the screen that pops in and fades away.</summary>
    public static void Banner(RectTransform root, TMP_FontAsset font, string text, Color color)
    {
        RectTransform rt = Word(root, font, text, color, 300f);
        if (rt == null) return;
        rt.anchorMin = new Vector2(0.05f, 0.55f);
        rt.anchorMax = new Vector2(0.95f, 0.65f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        Animate(rt, 0.9f, 30f);
    }

    /// <summary>A small word that pops up over a point of the board.</summary>
    public static void Say(RectTransform root, TMP_FontAsset font, string text, Color color, Vector3 worldPos)
    {
        Camera cam = Camera.main;
        Canvas canvas = root != null ? root.GetComponent<Canvas>() : null;
        if (cam == null || canvas == null) return;
        Vector2 screen = cam.WorldToScreenPoint(worldPos);
        Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, uiCam, out Vector2 local)) return;

        RectTransform rt = Word(root, font, text, color, 60f);
        if (rt == null) return;
        float w = root.rect.width * 0.45f, h = root.rect.width * 0.09f;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = local - (root.rect.center);
        Animate(rt, 0.5f, h);
    }

    private static RectTransform Word(RectTransform root, TMP_FontAsset font, string text, Color color, float maxSize)
    {
        if (root == null) return null;
        var go = new GameObject("BA_Word", typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(root, false);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.enableAutoSizing = true;
        t.fontSizeMin = 8f;
        t.fontSizeMax = maxSize;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.outlineWidth = 0.25f;
        t.outlineColor = new Color32(6, 20, 42, 255);
        return rt;
    }

    private static void Animate(RectTransform rt, float hold, float rise)
    {
        var t = rt.GetComponent<TextMeshProUGUI>();
        rt.localScale = Vector3.one * 0.3f;
        var seq = DOTween.Sequence();
        seq.Append(rt.DOScale(1f, 0.3f).SetEase(Ease.OutBack));
        seq.AppendInterval(hold);
        seq.Append(t.DOFade(0f, 0.4f));
        seq.Join(rt.DOAnchorPosY(rt.anchoredPosition.y + rise, 0.4f));
        seq.OnComplete(() => Object.Destroy(rt.gameObject));
        seq.SetLink(rt.gameObject);
    }

    /// <summary>A sprite drawn just above a block's gem, the same size, following it.</summary>
    public static SpriteRenderer Overlay(SpriteRenderer block, string name, Sprite sprite, int above)
    {
        if (block == null || sprite == null) return null;
        var go = new GameObject(name);
        go.transform.SetParent(block.transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        if (block.sprite != null)
        {
            Vector2 want = block.sprite.bounds.size, have = sprite.bounds.size;
            go.transform.localPosition = (Vector3)(Vector2)block.sprite.bounds.center - (Vector3)(Vector2)sprite.bounds.center;
            go.transform.localScale = new Vector3(want.x / have.x, want.y / have.y, 1f);
        }
        sr.sortingLayerID = block.sortingLayerID;
        sr.sortingOrder = block.sortingOrder + above;
        return sr;
    }
}
