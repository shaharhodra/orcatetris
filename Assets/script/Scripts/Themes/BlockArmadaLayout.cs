using UnityEngine;

// Places UI in Block Armada's own pixel grid: the screen is 195x422 game
// pixels. The grid is fitted to cover the real screen (cropping evenly where
// the aspect differs), so pieces placed on any canvas line up with each other.
public static class BlockArmadaLayout
{
    public const float W = 195f, H = 422f;

    // Game pixels -> screen pixels (origin bottom left), covering the screen.
    // On screens wider than 195:422 the grid is cropped at the bottom, so the
    // top stays clear for the title under the account badge; pieces placed
    // with fromBottom keep their distance to the bottom edge instead (the
    // menu buttons), so nothing that matters is cut off.
    public static Rect GameToScreen(Rect r, bool fromBottom = false)
    {
        float s = Mathf.Max(Screen.width / W, Screen.height / H);
        float offX = (Screen.width - W * s) * 0.5f;
        float spare = Screen.height - H * s;                                    // negative when cropping
        float offY = spare < 0f ? (fromBottom ? spare : 0f) : spare * 0.5f;    // measured down from the top
        float x = offX + r.x * s;
        float yTop = Screen.height - (offY + r.y * s);
        return new Rect(x, yTop - r.height * s, r.width * s, r.height * s);
    }

    // Puts a RectTransform exactly over a screen rect, whatever its parent and
    // canvas (overlay or camera).
    public static void PlaceOnScreen(RectTransform rt, Rect screenRect)
    {
        var parent = rt.parent as RectTransform;
        if (parent == null) return;
        Canvas canvas = rt.GetComponentInParent<Canvas>();
        Camera cam = canvas != null && canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.rootCanvas.worldCamera : null;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenRect.min, cam, out Vector2 bl);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenRect.max, cam, out Vector2 tr);

        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        rt.anchorMin = rt.anchorMax = parent.pivot;     // the anchor sits on the parent's pivot, where local (0,0) is
        rt.pivot = Vector2.zero;
        rt.anchoredPosition = bl;
        rt.sizeDelta = tr - bl;
    }

    public static void Place(RectTransform rt, Rect gameRect, bool fromBottom = false) =>
        PlaceOnScreen(rt, GameToScreen(gameRect, fromBottom));

    // An image child with a sprite, not catching clicks unless asked.
    public static UnityEngine.UI.Image MakeImage(Transform parent, string name, Sprite sprite, bool raycast = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(UnityEngine.UI.Image));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<UnityEngine.UI.Image>();
        img.sprite = sprite;
        img.raycastTarget = raycast;
        return img;
    }

    public static Sprite Frame(Sprite[] frames, float time, float frameTime, int offset = 0)
    {
        if (frames == null || frames.Length == 0) return null;
        int i = Mathf.FloorToInt(time / Mathf.Max(0.02f, frameTime)) + offset;
        return frames[((i % frames.Length) + frames.Length) % frames.Length];
    }
}
