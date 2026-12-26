using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Shows the player what to do: the game goes dark but for one lit place, and a finger taps there or
// drags something, over and over. Built in code on any canvas; nothing here knows what it explains.
//
//   GuideOverlay.Open(canvasRoot, font)
//       .Light(area, touchable: false)                   // the dark, with a lit place in it
//       .Say("DRAG A PIECE TO THE BOARD", area)          // words next to the place
//       .Drag(from, to).Carry(piece.gameObject)          // or .Tap(at)
//       .CloseOnTap(2f, () => ...);                      // after 2 s, a tap calls this; it closes nothing itself
//
// Areas and points are in the canvas root's own space: AreaOf and PointOf turn world things into them.
// One guide at a time: see Showing. It does not stop the battle or block drags; whoever opens it does.
public class GuideOverlay : MonoBehaviour, IPointerClickHandler
{
    private static GuideOverlay current;

    /// <summary>A guide is on the screen.</summary>
    public static bool Showing => current != null;

    private const float GameWidth = 195f;            // the finger and the words are sized in game pixels
    private const float TapSeconds = 1.3f, DragSeconds = 2.6f;
    public static readonly Color Dark = new Color(0.01f, 0.05f, 0.12f, 0.78f);
    public static readonly Color Gold = new Color(1f, 0.85f, 0.29f);

    private RectTransform root, self, hand, carried, ripple;
    private Image handImage, rippleImage;
    private CanvasGroup group, carriedGroup;
    private TMP_FontAsset font;
    private TextMeshProUGUI hint;
    private readonly List<Image> frame = new List<Image>();
    private float k = 1f;                            // canvas units per game pixel
    private float openedAt, tapAfter;
    private Vector2 from, to;
    private bool drags;
    private Action onTap;

    public static GuideOverlay Open(RectTransform root, TMP_FontAsset font)
    {
        if (current != null) current.Close();
        RectTransform rt = New("GuideOverlay", root);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        rt.SetAsLastSibling();
        var g = rt.gameObject.AddComponent<GuideOverlay>();
        g.root = root;
        g.self = rt;
        g.font = font;
        g.k = root.rect.width / GameWidth;
        g.openedAt = Time.unscaledTime;
        g.group = rt.gameObject.AddComponent<CanvasGroup>();
        g.group.alpha = 0f;
        return current = g;
    }

    public void Close()
    {
        if (current == this) current = null;
        if (this == null) return;
        gameObject.SetActive(false);                 // gone at once, also for touches
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (current == this) current = null;
    }

    // ---- what it shows ----

    /// <summary>Darkens all but this place. Touchable: what is in it still gets its taps.</summary>
    public GuideOverlay Light(Rect lit, bool touchable)
    {
        float pad = 4f * k;
        Rect all = root.rect;
        lit = Rect.MinMaxRect(Mathf.Max(all.xMin, lit.xMin - pad), Mathf.Max(all.yMin, lit.yMin - pad),
            Mathf.Min(all.xMax, lit.xMax + pad), Mathf.Min(all.yMax, lit.yMax + pad));
        const float over = 50f;                      // past the edges, for a screen that shakes
        Box("Dark", Rect.MinMaxRect(all.xMin - over, lit.yMax, all.xMax + over, all.yMax + over), Dark, true);
        Box("Dark", Rect.MinMaxRect(all.xMin - over, all.yMin - over, all.xMax + over, lit.yMin), Dark, true);
        Box("Dark", Rect.MinMaxRect(all.xMin - over, lit.yMin, lit.xMin, lit.yMax), Dark, true);
        Box("Dark", Rect.MinMaxRect(lit.xMax, lit.yMin, all.xMax + over, lit.yMax), Dark, true);
        if (!touchable) Box("Lit", lit, Color.clear, true);

        float w = 1.5f * k;
        frame.Add(Box("Frame", Rect.MinMaxRect(lit.xMin, lit.yMax - w, lit.xMax, lit.yMax), Gold, false));
        frame.Add(Box("Frame", Rect.MinMaxRect(lit.xMin, lit.yMin, lit.xMax, lit.yMin + w), Gold, false));
        frame.Add(Box("Frame", Rect.MinMaxRect(lit.xMin, lit.yMin + w, lit.xMin + w, lit.yMax - w), Gold, false));
        frame.Add(Box("Frame", Rect.MinMaxRect(lit.xMax - w, lit.yMin + w, lit.xMax, lit.yMax - w), Gold, false));
        return this;
    }

    /// <summary>Words above the place, or below it when it is in the upper half of the screen.</summary>
    public GuideOverlay Say(string words, Rect near)
    {
        Rect all = root.rect;
        bool above = near.center.y < all.center.y;
        float h = 34f * k, y = above ? near.yMax + 26f * k + h / 2f : near.yMin - 14f * k - h / 2f;
        y = Mathf.Clamp(y, all.yMin + h, all.yMax - h);
        Text("Words", new Vector2(all.center.x, y), new Vector2(170f * k, h), words, new Color(1f, 0.91f, 0.56f), true);
        hint = Text("Hint", new Vector2(all.center.x, y - h / 2f - 7f * k), new Vector2(110f, 9f) * k, "TAP TO CONTINUE", new Color(0.56f, 0.82f, 1f), false);
        hint.enabled = false;
        return this;
    }

    /// <summary>The finger taps here.</summary>
    public GuideOverlay Tap(Vector2 at)
    {
        from = to = at;
        drags = false;
        BuildHand();
        return this;
    }

    /// <summary>The finger presses, drags and lets go.</summary>
    public GuideOverlay Drag(Vector2 from, Vector2 to)
    {
        this.from = from;
        this.to = to;
        drags = true;
        BuildHand();
        return this;
    }

    /// <summary>The finger takes a picture of this along (a piece made of sprites). After Drag.</summary>
    public GuideOverlay Carry(GameObject thing)
    {
        carried = New("Carried", self);
        carried.sizeDelta = Vector2.zero;
        carriedGroup = carried.gameObject.AddComponent<CanvasGroup>();
        carriedGroup.blocksRaycasts = false;
        var parts = new List<SpriteRenderer>(thing.GetComponentsInChildren<SpriteRenderer>());
        parts.RemoveAll(r => !r.enabled || r.sprite == null);
        parts.Sort((a, b) => a.sortingOrder.CompareTo(b.sortingOrder));
        Vector2 middle = AreaOf(root, BoundsOf(thing)).center;
        foreach (SpriteRenderer r in parts)
        {
            Rect at = AreaOf(root, r.bounds);
            RectTransform rt = New("Part", carried);
            rt.sizeDelta = at.size;
            rt.anchoredPosition = at.center - middle;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = r.sprite;
            img.color = r.color;
            img.raycastTarget = false;
        }
        carried.SetSiblingIndex(ripple.GetSiblingIndex());   // under the finger
        return this;
    }

    /// <summary>From this many seconds on, a tap outside what is touchable calls this.</summary>
    public GuideOverlay CloseOnTap(float after, Action then)
    {
        tapAfter = after;
        onTap = then;
        return this;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (onTap != null && Time.unscaledTime - openedAt >= tapAfter) onTap();
    }

    // ---- the finger ----

    private void BuildHand()
    {
        ripple = New("Ripple", self);
        ripple.sizeDelta = Vector2.one * 14f * k;
        ripple.localRotation = Quaternion.Euler(0f, 0f, 45f);
        rippleImage = ripple.gameObject.AddComponent<Image>();
        rippleImage.raycastTarget = false;

        hand = New("Finger", self);
        hand.pivot = HandTip;
        hand.sizeDelta = new Vector2(HandArt[0].Length, HandArt.Length) * 2f * k;
        handImage = hand.gameObject.AddComponent<Image>();
        handImage.sprite = HandSprite();
        handImage.raycastTarget = false;
        Move();
    }

    private void Update()
    {
        float age = Time.unscaledTime - openedAt;
        group.alpha = Mathf.Clamp01(age / 0.25f);
        foreach (Image f in frame) f.color = new Color(Gold.r, Gold.g, Gold.b, 0.65f + 0.35f * Mathf.Sin(age * 6f));
        if (hint != null) hint.enabled = onTap != null && age >= tapAfter && Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0;
        if (hand != null) Move();
    }

    private void Move()
    {
        float age = Time.unscaledTime - openedAt, seconds = drags ? DragSeconds : TapSeconds;
        float t = age % seconds;
        float press, along = 0f, alpha = 1f;         // press: 0 lifted, 1 down
        if (drags)
        {
            press = Mathf.Clamp01((t - 0.2f) / 0.2f) - Mathf.Clamp01((t - 1.9f) / 0.2f);
            along = Mathf.SmoothStep(0f, 1f, (t - 0.5f) / 1.1f);
            alpha = Mathf.Clamp01(t / 0.2f) - Mathf.Clamp01((t - 2.1f) / 0.3f);
        }
        else press = Mathf.Clamp01((t - 0.35f) / 0.15f) - Mathf.Clamp01((t - 0.65f) / 0.2f);

        Vector2 at = Vector2.Lerp(from, to, along);
        hand.anchoredPosition = at + new Vector2(5f, -9f) * k * (1f - press);
        hand.localScale = Vector3.one * (1f - 0.1f * press);
        handImage.color = new Color(1f, 1f, 1f, alpha);

        float since = t - (drags ? 0.4f : 0.5f);     // a ripple where it goes down
        bool on = since >= 0f && since < 0.4f;
        rippleImage.enabled = on;
        if (on)
        {
            ripple.anchoredPosition = from;
            ripple.localScale = Vector3.one * (0.5f + since * 4f);
            rippleImage.color = new Color(1f, 1f, 1f, 0.6f * (1f - since / 0.4f));
        }
        if (carried != null)
        {
            carried.anchoredPosition = at;
            carriedGroup.alpha = alpha * Mathf.Clamp01(press * 2f);
        }
    }

    // K: outline, W: white, S: shade, C: cuff. The tip is at the top of the second column block.
    private static readonly string[] HandArt =
    {
        "....KK.........",
        "...KWWK........",
        "...KWWK........",
        "...KWWK........",
        "...KWWK........",
        "...KWWKKK......",
        "...KWWKWWKKK...",
        "...KWWKWWKWWKK.",
        ".KKKWWKWWKWWKWK",
        "KWWKWWWWWWWWKWK",
        "KWWWWWWWWWWWWWK",
        ".KWWWWWWWWWWWWK",
        "..KWWWWWWWWWWSK",
        "..KWWWWWWWWWWSK",
        "...KWWWWWWWWSK.",
        "...KWWWWWWWWSK.",
        "....KWWWWWWSK..",
        "....KCCCCCCCK..",
        "....KKKKKKKKK..",
    };

    /// <summary>The fingertip, as a pivot of the picture.</summary>
    public static Vector2 HandTip => new Vector2(5f / HandArt[0].Length, 1f - 1f / HandArt.Length);

    private static Sprite handSprite;

    /// <summary>The finger, one unit per pixel of it; its tip is at HandTip.</summary>
    public static Sprite HandSprite()
    {
        if (handSprite != null) return handSprite;
        int w = HandArt[0].Length, h = HandArt.Length;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                char c = HandArt[h - 1 - y][x];
                tex.SetPixel(x, y, c == 'K' ? new Color32(18, 6, 10, 255) : c == 'W' ? new Color32(255, 255, 255, 255) :
                    c == 'S' ? new Color32(191, 210, 228, 255) : c == 'C' ? new Color32(196, 28, 52, 255) : new Color32(0, 0, 0, 0));
            }
        tex.Apply();
        return handSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 1f);
    }

    // ---- places ----

    /// <summary>A world point in the canvas root's space.</summary>
    public static Vector2 PointOf(RectTransform root, Vector3 world)
    {
        Camera cam = Camera.main;
        return cam == null ? Vector2.zero : FromScreen(root, cam.WorldToScreenPoint(world));
    }

    /// <summary>A world box in the canvas root's space.</summary>
    public static Rect AreaOf(RectTransform root, Bounds world)
    {
        Vector2 a = PointOf(root, world.min), b = PointOf(root, world.max);
        return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
    }

    /// <summary>A canvas element in the canvas root's space.</summary>
    public static Rect AreaOf(RectTransform root, RectTransform element)
    {
        var corners = new Vector3[4];
        element.GetWorldCorners(corners);
        Vector2 a = root.InverseTransformPoint(corners[0]), b = root.InverseTransformPoint(corners[2]);
        return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }

    /// <summary>All the sprites of a thing.</summary>
    public static Bounds BoundsOf(GameObject thing)
    {
        var all = new Bounds(thing.transform.position, Vector3.zero);
        bool any = false;
        foreach (SpriteRenderer r in thing.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!r.enabled || r.sprite == null) continue;
            if (any) all.Encapsulate(r.bounds);
            else all = r.bounds;
            any = true;
        }
        return all;
    }

    private static Vector2 FromScreen(RectTransform root, Vector2 screen)
    {
        Canvas canvas = root.GetComponentInParent<Canvas>();
        if (canvas != null) canvas = canvas.rootCanvas;
        Camera ui = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, ui, out Vector2 local);
        return local;
    }

    // ---- building ----

    // A child placed from the root's own origin (its pivot), as the areas and points are.
    private static RectTransform New(string name, RectTransform parent)
    {
        var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = parent.pivot;
        return rt;
    }

    private Image Box(string name, Rect r, Color color, bool takesTaps)
    {
        RectTransform rt = New(name, self);
        rt.sizeDelta = new Vector2(Mathf.Max(0f, r.width), Mathf.Max(0f, r.height));
        rt.anchoredPosition = r.center;
        var img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = takesTaps;
        return img;
    }

    private TextMeshProUGUI Text(string name, Vector2 at, Vector2 size, string words, Color color, bool wrap)
    {
        RectTransform rt = New(name, self);
        rt.sizeDelta = size;
        rt.anchoredPosition = at;
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = words;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.enableAutoSizing = true;
        t.fontSizeMin = 4f;
        t.fontSizeMax = 200f;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.outlineWidth = 0.25f;
        t.outlineColor = new Color32(6, 20, 42, 255);
        return t;
    }
}
