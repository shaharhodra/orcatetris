using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// On a screen much wider than a phone (PhoneFrameRules) the whole game goes into a phone-shaped frame
// in the middle, with the sea on both sides. The main camera draws into the frame only, and the
// canvases that lie over the screen are put on a camera with the same frame, so all that is laid out
// from its canvas or camera fits by itself. On an ordinary phone nothing is touched. It follows the
// screen, which changes as a folding phone opens or a tablet turns. Self-bootstrapping.
[DefaultExecutionOrder(-10000)]
public class PhoneFrame : MonoBehaviour
{
    private const int SidesOrder = -30000, LookEvery = 10, SettlingFrames = 4;
    private const float PlaneDistance = 10f;
    // Far from the board, so that the canvases' camera sees nothing but them.
    private static readonly Vector3 FarAway = new Vector3(0f, 2000f, 0f);

    private class Held
    {
        public Canvas canvas;
        public bool wasOverlay;
        public CanvasScaler scaler;                        // null: it does not scale with the screen
    }

    private static PhoneFrame instance;
    private static readonly HashSet<Canvas> wholeScreen = new HashSet<Canvas>();

    private readonly List<Held> held = new List<Held>();
    private Camera main, ui;
    private GameObject sides;
    private RawImage left, right;
    private Vector2Int screen;
    private int settling;

    // ---- for those who lay things out ----

    /// <summary>The part of the screen the game is on, in screen pixels; mostly all of it.</summary>
    public static Rect Area
    {
        get
        {
            int w = Screen.width, h = Screen.height;
            return new Rect(PhoneFrameRules.Left(w, h), 0f, PhoneFrameRules.Width(w, h), h);
        }
    }

    /// <summary>Changes whenever things have to be laid out again: with the screen, and in the few frames after until every canvas has its size.</summary>
    public static Vector3Int Stamp => new Vector3Int(Screen.width, Screen.height, instance != null ? instance.settling : 0);

    /// <summary>This canvas stays on the whole screen, sides and all.</summary>
    public static void KeepWhole(Canvas canvas)
    {
        wholeScreen.RemoveWhere(c => c == null);
        wholeScreen.Add(canvas);
    }

    /// <summary>Takes in a canvas that was just made, before anything is placed on it.</summary>
    public static void Add(Canvas canvas)
    {
        if (instance != null && instance.ui != null && PhoneFrameRules.Needed(Screen.width, Screen.height)) instance.Take(canvas);
    }

    /// <summary>A canvas goes over the screen again, for a script that is about to put it on a camera itself; it keeps its size.</summary>
    public static void GiveBack(Canvas canvas)
    {
        if (instance == null) return;
        foreach (Held h in instance.held)
            if (h.canvas == canvas && h.wasOverlay)
            {
                h.wasOverlay = false;
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
    }

    // ---- the frame ----

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;
        var go = new GameObject("PhoneFrame");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<PhoneFrame>();
        SceneManager.sceneLoaded += instance.HandleScene;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= HandleScene;
        if (instance == this) instance = null;
    }

    // Before the scene's own Start calls, which lay things out.
    private void HandleScene(Scene _, LoadSceneMode __) => Fit();

    private void Update()
    {
        if (settling > 0) settling--;
        bool turned = screen.x != Screen.width || screen.y != Screen.height;
        if (turned || (ui != null && ui.gameObject.activeSelf && (main == null || Time.frameCount % LookEvery == 0))) Fit();
    }

    private void Fit()
    {
        bool turned = screen.x != Screen.width || screen.y != Screen.height;
        screen = new Vector2Int(Screen.width, Screen.height);
        if (turned) settling = SettlingFrames;

        if (!PhoneFrameRules.Needed(screen.x, screen.y))
        {
            LetGo();
            return;
        }

        if (ui == null) Build();
        ui.gameObject.SetActive(true);
        sides.SetActive(true);

        Rect area = Area;
        var view = new Rect(area.x / screen.x, 0f, area.width / screen.x, 1f);
        Camera now = Camera.main;
        if (now != main) main = now;
        if (main != null)
        {
            main.rect = view;
            ui.depth = main.depth + 1f;                    // its canvases get the touches first
            var stack = main.GetUniversalAdditionalCameraData().cameraStack;
            if (stack != null && !stack.Contains(ui)) stack.Add(ui);
        }
        ui.rect = view;

        held.RemoveAll(h => h.canvas == null);
        foreach (Held h in held) Scale(h);
        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Take(canvas);
        if (turned) LayOutSides(area);
    }

    private void Take(Canvas canvas)
    {
        if (canvas == null || wholeScreen.Contains(canvas) || canvas.renderMode == RenderMode.WorldSpace) return;
        // An inactive canvas does not know its root.
        if (canvas.transform.parent != null && canvas.transform.parent.GetComponentInParent<Canvas>(true) != null) return;
        foreach (Held known in held) if (known.canvas == canvas) return;

        var h = new Held { canvas = canvas, wasOverlay = canvas.renderMode == RenderMode.ScreenSpaceOverlay };
        if (canvas.TryGetComponent(out CanvasScaler scaler) && scaler.uiScaleMode == CanvasScaler.ScaleMode.ScaleWithScreenSize) h.scaler = scaler;
        if (h.wasOverlay)
        {
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = ui;
            canvas.planeDistance = PlaneDistance;
        }
        held.Add(h);
        Scale(h);
    }

    // The scaler goes by the whole screen, so it gets the size for the frame instead.
    private void Scale(Held h)
    {
        if (h.scaler == null) return;
        Rect area = Area;
        Vector2 reference = h.scaler.referenceResolution;
        float match = h.scaler.matchWidthOrHeight;
        // Expand and Shrink take the smaller or the larger of the two.
        if (h.scaler.screenMatchMode != CanvasScaler.ScreenMatchMode.MatchWidthOrHeight)
            match = area.width / reference.x < area.height / reference.y == (h.scaler.screenMatchMode == CanvasScaler.ScreenMatchMode.Expand) ? 0f : 1f;
        float scale = PhoneFrameRules.Scale(area.width, area.height, reference.x, reference.y, match);
        h.scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
        h.scaler.scaleFactor = scale;
        h.canvas.scaleFactor = scale;                      // at once, not at the scaler's next update
    }

    // The screen is a phone's again: a folding phone was closed, or a window made narrow.
    private void LetGo()
    {
        if (ui == null || !ui.gameObject.activeSelf) return;
        foreach (Held h in held)
        {
            if (h.canvas == null) continue;
            if (h.wasOverlay) h.canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            if (h.scaler != null)
            {
                h.scaler.scaleFactor = 1f;
                h.scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            }
        }
        held.Clear();
        if (main != null)
        {
            main.rect = new Rect(0f, 0f, 1f, 1f);
            var stack = main.GetUniversalAdditionalCameraData().cameraStack;
            if (stack != null) stack.Remove(ui);
        }
        main = null;
        ui.gameObject.SetActive(false);
        sides.SetActive(false);
    }

    // ---- the canvases' camera and the sea on the sides ----

    private void Build()
    {
        ui = new GameObject("Canvases", typeof(Camera)).GetComponent<Camera>();
        ui.transform.SetParent(transform, false);
        ui.transform.position = FarAway;
        ui.orthographic = true;
        ui.orthographicSize = 5f;
        ui.nearClipPlane = .1f;
        ui.farClipPlane = 100f;
        UniversalAdditionalCameraData data = ui.GetUniversalAdditionalCameraData();
        data.renderType = CameraRenderType.Overlay;
        data.renderPostProcessing = false;                 // canvases over the screen had none either

        sides = new GameObject("Sides", typeof(RectTransform), typeof(Canvas));
        sides.transform.SetParent(transform, false);
        var canvas = sides.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SidesOrder;
        KeepWhole(canvas);
        left = Side("Left");
        right = Side("Right");
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        Sprite sea = decor != null ? decor.homeBackground : null;
        foreach (RawImage side in new[] { left, right })
        {
            side.texture = sea != null ? sea.texture : null;
            side.color = sea != null ? new Color(.45f, .5f, .6f) : new Color(.03f, .13f, .25f);     // dim: the game is the bright part
        }
    }

    private RawImage Side(string sideName)
    {
        var image = new GameObject(sideName, typeof(RectTransform)).AddComponent<RawImage>();
        image.transform.SetParent(sides.transform, false);
        image.raycastTarget = false;
        return image;
    }

    // The part of the home screen's picture that is only sea, from its bottom.
    private const float SeaShare = .52f;

    private void LayOutSides(Rect area)
    {
        float wide = area.x / screen.x;
        float aspect = 1f;                                 // of the sea in the picture
        var sea = new Rect(0f, 0f, 1f, 1f);
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        if (left.texture != null && decor != null)
        {
            Rect r = decor.homeBackground.textureRect;
            float tw = left.texture.width, th = left.texture.height;
            sea = new Rect(r.x / tw, r.y / th, r.width / tw, r.height * SeaShare / th);
            aspect = r.width / (r.height * SeaShare);
        }
        float share = Mathf.Min(1f, area.x / (screen.y * aspect));
        Lay(left, 0f, wide, new Rect(sea.x, sea.y, sea.width * share, sea.height));
        Lay(right, 1f - wide, 1f, new Rect(sea.xMax - sea.width * share, sea.y, sea.width * share, sea.height));
    }

    private static void Lay(RawImage image, float from, float to, Rect uv)
    {
        RectTransform rt = image.rectTransform;
        rt.anchorMin = new Vector2(from, 0f);
        rt.anchorMax = new Vector2(to, 1f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        image.uvRect = uv;
    }
}
