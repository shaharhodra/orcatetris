using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// The look shared by the tutorials that show instead of tell: the screen goes dim, what matters
// stays bright through windows, and a pixel-art finger does the move. It only draws and never
// takes a touch, so the player can do the real thing under it. The dark, the gold and the finger are
// GuideOverlay's, which stops the game to explain something. All places are in screen pixels.
//
//   finger = BlockArmadaFinger.Create("MyTutorial");
//   finger.Show = true;                 // fades in and out by itself
//   finger.Windows.Add(rect);           // left bright
//   finger.Marks.Add(rect);             // left bright, with a soft beat
//   finger.Tip = point; finger.Press = 0..1; finger.FingerAlpha = 0..1;
//   finger.Leave();                     // fades out and is gone
public class BlockArmadaFinger : MonoBehaviour
{
    private const float GameWidth = 195f;      // the game is this many game pixels across
    private const float FadeSeconds = 0.25f;
    private const int SortingOrder = 100;      // over the HUD
    private const float Dot = 2f;              // one pixel of the finger, in game pixels

    /// <summary>Whether it should be seen; it fades both ways.</summary>
    public bool Show;
    /// <summary>Places left bright.</summary>
    public readonly List<Rect> Windows = new List<Rect>();
    /// <summary>Places left bright that also beat softly: put it here.</summary>
    public readonly List<Rect> Marks = new List<Rect>();
    /// <summary>Where the fingertip is.</summary>
    public Vector2 Tip;
    /// <summary>1 = pressing down.</summary>
    public float Press;
    public float FingerAlpha = 1f;
    /// <summary>For pictures between the dim sheet and the finger; one unit is a screen pixel, (0, 0) the bottom left.</summary>
    public RectTransform Content { get; private set; }
    /// <summary>Nothing of it is on the screen.</summary>
    public bool Hidden => group.alpha <= 0f;

    private readonly List<BlockArmadaFirstMoveRules.Box> open = new List<BlockArmadaFirstMoveRules.Box>();
    private CanvasGroup group;
    private BlockArmadaPixelLayer veil;
    private Image hand;
    private bool leaving;

    public static BlockArmadaFinger Create(string name)
    {
        var go = new GameObject("BA_Finger_" + name, typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        PhoneFrame.KeepWhole(canvas);              // everything on it is placed in screen pixels

        var finger = go.AddComponent<BlockArmadaFinger>();
        finger.group = go.AddComponent<CanvasGroup>();
        finger.group.alpha = 0f;
        finger.group.blocksRaycasts = false;
        finger.group.interactable = false;

        Vector2 size = finger.GameSize();
        finger.veil = BlockArmadaPixelLayer.Create(go.transform, "Veil", size);
        finger.Content = (RectTransform)new GameObject("Content", typeof(RectTransform)).transform;
        finger.Content.SetParent(go.transform, false);
        finger.Content.anchorMin = Vector2.zero;
        finger.Content.anchorMax = Vector2.one;
        finger.Content.offsetMin = finger.Content.offsetMax = Vector2.zero;
        finger.hand = new GameObject("Hand", typeof(RectTransform)).AddComponent<Image>();
        finger.hand.transform.SetParent(go.transform, false);
        finger.hand.sprite = GuideOverlay.HandSprite();
        finger.hand.raycastTarget = false;
        finger.hand.rectTransform.anchorMin = finger.hand.rectTransform.anchorMax = Vector2.zero;
        finger.hand.rectTransform.pivot = GuideOverlay.HandTip;
        return finger;
    }

    /// <summary>Fades out and removes itself.</summary>
    public void Leave()
    {
        Show = false;
        leaving = true;
    }

    private Vector2 GameSize() => new Vector2(Screen.width, Screen.height) * (GameWidth / Mathf.Max(1f, PhoneFrame.Area.width));

    private void LateUpdate()
    {
        group.alpha = Mathf.MoveTowards(group.alpha, Show ? 1f : 0f, Time.unscaledDeltaTime / FadeSeconds);
        if (Hidden)
        {
            if (leaving) Destroy(gameObject);
            veil.Wipe();
            return;
        }

        Vector2 size = GameSize();
        float px = size.x / Mathf.Max(1, Screen.width);     // game pixels per screen pixel
        DrawVeil(size, px);
        DrawHand(px);
    }

    private void DrawVeil(Vector2 size, float px)
    {
        open.Clear();
        foreach (Rect r in Windows) open.Add(ToGame(r, size, px));
        foreach (Rect r in Marks) open.Add(ToGame(r, size, px));

        veil.GameSize = size;
        veil.Begin();
        Color32 dark = GuideOverlay.Dark;
        foreach (var b in BlockArmadaFirstMoveRules.Around(size.x, size.y, open))
            veil.Fill(b.X0, b.Y0, b.X1 - b.X0, b.Y1 - b.Y0, dark);

        float beat = 0.22f + 0.16f * Mathf.Sin(Time.unscaledTime * 5f);
        Color32 light = BlockArmadaPixelArt.Fade(GuideOverlay.Gold, beat);
        for (int i = Windows.Count; i < open.Count; i++)
            veil.Fill(open[i].X0 + 1f, open[i].Y0 + 1f, open[i].X1 - open[i].X0 - 2f, open[i].Y1 - open[i].Y0 - 2f, light);
        veil.End();
    }

    private void DrawHand(float px)
    {
        float dot = Dot * Mathf.Lerp(1.12f, 1f, Press);     // a little closer to the eye when it is up
        hand.rectTransform.sizeDelta = hand.sprite.rect.size * (dot / px);
        hand.rectTransform.anchoredPosition = Tip;
        hand.color = new Color(1f, 1f, 1f, FingerAlpha);
    }

    private static BlockArmadaFirstMoveRules.Box ToGame(Rect r, Vector2 size, float px) =>
        new BlockArmadaFirstMoveRules.Box(r.xMin * px, size.y - r.yMax * px, r.xMax * px, size.y - r.yMin * px);
}
