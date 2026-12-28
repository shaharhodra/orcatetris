using UnityEngine;
using UnityEngine.Rendering.Universal;

// Places UI in Block Armada's own pixel grid: the screen is 195x422 game
// pixels. The grid is fitted to cover the real screen (cropping evenly where
// the aspect differs), so pieces placed on any canvas line up with each other.
public static class BlockArmadaLayout
{
    public const float W = 195f, H = 422f;

    // ---- where the board goes ----
    // Pirate mode has the HTML game's layout: the board's frame 162 px down, the ships' bars lying on
    // its top edge and the ships above that, the tray under it and the save box at the bottom. On a
    // screen too short for all of it the board moves up. The other modes keep Remote Config's top.

    private const float PirateBoardTop = 162f, FrameHeight = 184f;
    /// <summary>In Pirate mode: from the board's frame down to the middle of the tray, and on to the save box.</summary>
    public const float FrameToTray = 26f, TrayToBox = 36f;
    private const float BoxToBottom = 14f;

    /// <summary>The top of the board's frame, in game px from the top of the screen.</summary>
    public static float BoardTop
    {
        get
        {
            float top = GameSettings.GetFloat(RemoteConfigKeys.LayoutBoardTop);
            if (!BlockArmadaFeatures.InPirate) return top;
            float s = Mathf.Max(0.0001f, Mathf.Max(PhoneFrame.Area.width / W, Screen.height / H));
            float room = Screen.height / s - (FrameHeight + FrameToTray + TrayToBox + BoxToBottom);
            return Mathf.Clamp(room, Mathf.Min(top, PirateBoardTop), PirateBoardTop);
        }
    }

    /// <summary>The top of the ships' bars with their porthole and level tag, in game px from the top of the screen.</summary>
    public static float BarTop => BoardTop - 35f;

    /// <summary>How far above the board's frame the ships' waterline is, in game px: room for the ships' bars.</summary>
    public static float WaterAboveBoard =>
        BlockArmadaFeatures.InPirate ? Mathf.Lerp(26f, 45f, Mathf.InverseLerp(92f, PirateBoardTop, BoardTop)) : 0f;

    /// <summary>A place in the world in game px from the board's top left cell corner, y down (a cell is 22).</summary>
    public static Vector2 WorldToBoard(GridBoard board, Vector3 world)
    {
        Vector3 origin = board.GridToWorld(new Vector2Int(0, board.Rows - 1));
        float px = 22f / Mathf.Max(0.0001f, board.cellSize);
        return new Vector2((world.x - origin.x) * px + 11f, (origin.y - world.y) * px + 11f);
    }

    // Game pixels -> screen pixels (origin bottom left), covering the screen.
    // On screens wider than 195:422 the grid is cropped at the bottom, so the
    // top stays clear for the title under the account badge; pieces placed
    // with fromBottom keep their distance to the bottom edge instead (the
    // menu buttons), so nothing that matters is cut off.
    public static Rect GameToScreen(Rect r, bool fromBottom = false)
    {
        Rect area = PhoneFrame.Area;
        float s = Mathf.Max(area.width / W, Screen.height / H);
        float offX = area.x + (area.width - W * s) * 0.5f;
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

    // The middle of a small word between the coin box (it ends 56 px down) and the board.
    private const float WordAboveBoard = 16f, TwoLinesAboveBoard = 19f;

    /// <summary>Moves a picture to the free sky over the board, between the ships and under the coin box.</summary>
    public static void CentreAboveBoard(RectTransform rt, bool twoLines = false)
    {
        Canvas canvas = rt.GetComponentInParent<Canvas>(true);
        if (canvas == null) return;
        canvas = canvas.rootCanvas;
        Camera cam = canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector2 at = GameToScreen(new Rect(W * 0.5f, BoardTop - (twoLines ? TwoLinesAboveBoard : WordAboveBoard), 0f, 0f)).position;
        if (RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)canvas.transform, at, cam, out Vector3 world))
            rt.position = world;
    }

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

    /// <summary>
    /// The art in its own colours: without the glow the camera adds, which makes the pixel art pale
    /// and its dark outlines grey.
    /// </summary>
    public static void ShowTrueColors(Camera cam)
    {
        if (cam != null) cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
    }

    public static Sprite Frame(Sprite[] frames, float time, float frameTime, int offset = 0)
    {
        if (frames == null || frames.Length == 0) return null;
        int i = Mathf.FloorToInt(time / Mathf.Max(0.02f, frameTime)) + offset;
        return frames[((i % frames.Length) + frames.Length) % frames.Length];
    }
}
