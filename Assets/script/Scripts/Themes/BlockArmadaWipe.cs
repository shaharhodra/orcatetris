using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// The way from one screen to another in the HTML game: the picture breaks up into larger and larger
// pixels, the other screen comes in, and the pixels grow fine again. It works on the finished frame:
// each frame is read back from the screen, shrunk, and painted over itself in blocks.
public class BlockArmadaWipe : MonoBehaviour
{
    private const float OutMs = 300f, InMs = 380f, GiveUpAfter = 10f;
    // The new screen loads and is laid out in its first frames; the old one's blocks stay up until then.
    private const int SettlingFrames = 3;
    private static readonly int[] blockSizes = { 1, 2, 3, 4, 6, 8, 12, 16, 24 };

    private static BlockArmadaWipe current;

    private RenderTexture small;                           // the last picture in blocks, a pixel to a block
    private Rect shown;

    /// <summary>Goes to a scene, after the pressed button has bounced. Without Block Armada's art it is loaded at once.</summary>
    public static void Load(int scene, float after = BlockArmadaPress.ActsAfter) => Go(() => SceneManager.LoadScene(scene), after);

    /// <summary>Goes to a scene, after the pressed button has bounced. Without Block Armada's art it is loaded at once.</summary>
    public static void Load(string scene, float after = BlockArmadaPress.ActsAfter) => Go(() => SceneManager.LoadScene(scene), after);

    private static void Go(Action load, float after)
    {
        if (current != null) return;                       // on the way already
        if (BlockArmadaDecor.Load() == null)
        {
            load();
            return;
        }
        // Over everything, taking the touches while it lasts.
        var go = new GameObject("BA_Wipe", typeof(Canvas), typeof(GraphicRaycaster));
        DontDestroyOnLoad(go);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = short.MaxValue;
        PhoneFrame.KeepWhole(canvas);
        var shield = new GameObject("Shield", typeof(RectTransform)).AddComponent<Image>();
        shield.transform.SetParent(go.transform, false);
        shield.color = Color.clear;
        shield.rectTransform.anchorMin = Vector2.zero;
        shield.rectTransform.anchorMax = Vector2.one;
        shield.rectTransform.offsetMin = shield.rectTransform.offsetMax = Vector2.zero;

        current = go.AddComponent<BlockArmadaWipe>();
        current.StartCoroutine(current.Run(load, after));
    }

    private void OnDestroy()
    {
        if (current == this) current = null;
        if (small != null) RenderTexture.ReleaseTemporary(small);
    }

    private IEnumerator Run(Action load, float after)
    {
        var frameEnds = new WaitForEndOfFrame();
        if (after > 0f) yield return new WaitForSecondsRealtime(after);

        for (float at = Time.unscaledTime, k = 0f; k < 1f;)
        {
            yield return frameEnds;
            k = Mathf.Clamp01((Time.unscaledTime - at) * 1000f / OutMs);
            Paint(k * k);
        }

        bool there = false;
        void Arrived(Scene _, LoadSceneMode __) => there = true;
        SceneManager.sceneLoaded += Arrived;
        load();
        for (float until = Time.unscaledTime + GiveUpAfter; !there && Time.unscaledTime < until;)
        {
            yield return frameEnds;
            Show();
        }
        SceneManager.sceneLoaded -= Arrived;
        for (int i = 0; i < SettlingFrames; i++)
        {
            yield return frameEnds;
            Show();
        }

        for (float at = Time.unscaledTime, k = 0f; k < 1f;)
        {
            yield return frameEnds;
            k = Mathf.Clamp01((Time.unscaledTime - at) * 1000f / InMs);
            Paint(1f - BlockArmadaPixelArt.EaseOut(k));
        }
        Destroy(gameObject);
    }

    // The frame on the screen, in blocks: from none at 0 to 24 game pixels at 1.
    private void Paint(float strength)
    {
        int block = blockSizes[Mathf.Clamp(Mathf.FloorToInt(strength * (blockSizes.Length - .01f)), 0, blockSizes.Length - 1)];
        if (block <= 1) return;
        int sw = Screen.width, sh = Screen.height;
        float px = PhoneFrame.Area.width / BlockArmadaLayout.W;                // screen pixels to a game pixel
        int w = Mathf.CeilToInt(sw / px / block), h = Mathf.CeilToInt(sh / px / block);

        RenderTexture onto = RenderTexture.active;
        RenderTexture shot = RenderTexture.GetTemporary(sw, sh, 0);
        ScreenCapture.CaptureScreenshotIntoRenderTexture(shot);
        // Halved again and again, so that every pixel counts in its block. Where textures start at
        // the top the picture was read upside down, so the first step turns it over.
        bool turn = SystemInfo.graphicsUVStartsAtTop;
        RenderTexture from = shot;
        for (int tw = sw, th = sh; tw > w || th > h || turn;)
        {
            tw = Mathf.Max(w, (tw + 1) / 2);
            th = Mathf.Max(h, (th + 1) / 2);
            RenderTexture to = RenderTexture.GetTemporary(tw, th, 0);
            from.filterMode = FilterMode.Bilinear;
            if (turn) Graphics.Blit(from, to, new Vector2(1f, -1f), new Vector2(0f, 1f));
            else Graphics.Blit(from, to);
            turn = false;
            RenderTexture.ReleaseTemporary(from);
            from = to;
        }
        if (small != null) RenderTexture.ReleaseTemporary(small);
        small = from;
        small.filterMode = FilterMode.Point;

        RenderTexture.active = onto;
        shown = new Rect(0f, 0f, w * block * px, h * block * px);
        Show();
    }

    // Puts the last picture in blocks over the frame.
    private void Show()
    {
        if (small == null) return;
        GL.PushMatrix();
        GL.LoadPixelMatrix(0f, Screen.width, Screen.height, 0f);
        Graphics.DrawTexture(shown, small);
        GL.PopMatrix();
    }
}
