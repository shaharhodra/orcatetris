using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Where Pirate mode's enemies and powers play their effects, over the board and the HUD: shards,
// shock rings, smoke, small words, pictures, and acts, which draw themselves for as long as they
// last. In game pixels from the board's top left cell corner, times in ms. It stands still, out of
// sight, while a popup, the pause or end screen or a tutorial card is up. Built by BlockArmadaHud.
[DefaultExecutionOrder(5)]
public class BlockArmadaStage : MonoBehaviour
{
    public static BlockArmadaStage Current { get; private set; }

    /// <summary>One effect that draws itself, given the canvas and its age, until its life is over.</summary>
    public class Act
    {
        internal float at, life;
        internal Action<IBlockArmadaCanvas, float> draw;
        internal Action done;
        internal bool stopped;
        internal readonly List<Picture> pictures = new List<Picture>();

        /// <summary>Ends it now, without its ending.</summary>
        public void Stop() => stopped = true;

        /// <summary>A picture that goes with the act; it is out of sight until placed, and each frame it is not.</summary>
        public Picture Show(Sprite sprite, bool silhouette = false)
        {
            Picture p = Current.NewPicture(sprite, silhouette);
            pictures.Add(p);
            return p;
        }
    }

    /// <summary>A sprite on the stage.</summary>
    public class Picture
    {
        internal Image image;
        internal bool placed;

        /// <summary>Centred on a point, this large, for this frame. Negative widths mirror it.</summary>
        public void Place(Vector2 centre, float width, float height, float alpha = 1f)
        {
            if (image == null) return;
            placed = true;
            image.color = new Color(image.color.r, image.color.g, image.color.b, alpha);
            Vector2 board = Current.layer.GameSize;
            RectTransform rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(centre.x / board.x, 1f - centre.y / board.y);
            rt.anchoredPosition = Vector2.zero;
            float px = Current.layer.rectTransform.rect.width / board.x;
            rt.sizeDelta = new Vector2(Mathf.Abs(width), height) * px;
            rt.localScale = new Vector3(width < 0f ? -1f : 1f, 1f, 1f);
        }

        public Sprite Sprite { set { if (image != null && image.sprite != value) image.sprite = value; } }
        public Color32 Color { set { if (image != null) image.color = value; } }
    }

    private struct Shard { public Vector2 p, v; public float life, gravity; public int size; public Color32 color; }
    private struct Wave { public Vector2 p; public float radius, at, life; public int width; public Color32 color; }
    private struct Puff { public Vector2 p, v; public float radius, at, life; public int seed; public bool grey; }
    private struct Spark { public Vector2 p; public float at, life; }
    private struct Word { public string text; public Vector2 p; public float rise, at, life; public int size; public Color32 color, outline; }

    private readonly List<Act> acts = new List<Act>();
    private readonly List<Shard> shards = new List<Shard>();
    private readonly List<Wave> rings = new List<Wave>();
    private readonly List<Puff> puffs = new List<Puff>();
    private readonly List<Spark> sparks = new List<Spark>();
    private readonly List<Word> words = new List<Word>();

    private RectTransform root, stage;
    private GridBoard board;
    private BlockArmadaPixelLayer layer, top;             // under and over the pictures
    private static readonly Dictionary<Sprite, Sprite> silhouettes = new Dictionary<Sprite, Sprite>();

    /// <summary>The stage's own clock, in ms.</summary>
    public float Now { get; private set; }

    /// <summary>What an act paints over the pictures; the canvas it is given is under them.</summary>
    public IBlockArmadaCanvas Over => top;

    public void Init(RectTransform canvasRoot) => root = canvasRoot;

    private void Awake() => Current = this;

    private void Start()
    {
        board = FindFirstObjectByType<GridBoard>();
        if (root != null)
        {
            // Its own canvas, so that a moving effect does not redraw the whole HUD.
            stage = (RectTransform)new GameObject("BA_Stage", typeof(RectTransform), typeof(Canvas)).transform;
            stage.SetParent(root, false);
            stage.anchorMin = Vector2.zero;
            stage.anchorMax = Vector2.one;
            stage.offsetMin = stage.offsetMax = Vector2.zero;
            layer = BlockArmadaPixelLayer.Create(stage, "Effects", new Vector2(176f, 176f));
            top = BlockArmadaPixelLayer.Create(stage, "Words", new Vector2(176f, 176f));
        }
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent += HandleRestart;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent -= HandleRestart;
        if (stage != null) Destroy(stage.gameObject);
    }

    private void HandleRestart(LevelData _)
    {
        foreach (Act a in acts) Drop(a);
        acts.Clear();
        shards.Clear();
        rings.Clear();
        puffs.Clear();
        sparks.Clear();
        words.Clear();
    }

    // ---- places ----

    /// <summary>The middle of a gem in a cell of the board.</summary>
    public Vector2 Middle(Vector2Int cell) =>
        new Vector2((cell.x + .5f) * BlockArmadaPixelLayer.Cell - .5f, (board.Rows - 1 - cell.y + .5f) * BlockArmadaPixelLayer.Cell - .5f);

    /// <summary>A place in the world.</summary>
    public Vector2 FromWorld(Vector3 world) => BlockArmadaLayout.WorldToBoard(board, world);

    /// <summary>The middle of something on the HUD.</summary>
    public Vector2 FromHud(RectTransform rt)
    {
        if (layer == null || rt == null) return Vector2.zero;
        layer.LieOverBoard(board);
        return layer.ToGame(rt.TransformPoint(rt.rect.center));
    }

    /// <summary>A point on the screen, in its pixels.</summary>
    public Vector2 FromScreen(Vector2 screen)
    {
        Camera cam = Camera.main;
        if (cam == null) return Vector2.zero;
        return FromWorld(cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, Mathf.Abs(cam.transform.position.z - board.transform.position.z))));
    }

    /// <summary>The screen's top left and bottom right.</summary>
    public Rect ScreenArea
    {
        get
        {
            Vector2 a = FromScreen(new Vector2(0f, Screen.height)), b = FromScreen(new Vector2(Screen.width, 0f));
            return new Rect(a, b - a);
        }
    }

    // ---- what can be played ----

    /// <summary>Plays an act for life ms, after a delay; done is called at its end.</summary>
    public Act Play(float life, Action<IBlockArmadaCanvas, float> draw, Action done = null, float delay = 0f)
    {
        var act = new Act { at = Now + delay, life = life, draw = draw, done = done };
        acts.Add(act);
        return act;
    }

    /// <summary>Calls something later.</summary>
    public Act After(float delay, Action done) => Play(delay, null, done);

    /// <summary>A shock ring growing to this radius.</summary>
    public void Ring(Vector2 at, float radius, int color, float life, int width = 2) =>
        rings.Add(new Wave { p = at, radius = radius, color = BlockArmadaPixelArt.Hex(color), at = Now, life = life, width = width });

    /// <summary>Shards of these colours thrown out at speeds in px a ms, up of it upwards; sizes are taken in turn.</summary>
    public void Burst(Vector2 at, int count, int[] colors, float slow, float fast, int smallest, int largest, float life, float up = 0f, float gravity = .00032f)
    {
        for (int i = 0; i < count; i++)
        {
            float a = UnityEngine.Random.value * Mathf.PI * 2f, v = slow + UnityEngine.Random.value * (fast - slow);
            shards.Add(new Shard
            {
                p = at, v = new Vector2(Mathf.Cos(a) * v, Mathf.Sin(a) * v - up), color = BlockArmadaPixelArt.Hex(colors[i % colors.Length]),
                size = smallest + i % (largest - smallest + 1), life = life * (.6f + UnityEngine.Random.value * .6f), gravity = gravity
            });
        }
    }

    /// <summary>One shard, for effects that throw their own.</summary>
    public void Throw(Vector2 at, Vector2 speed, int color, float life) =>
        shards.Add(new Shard { p = at, v = speed, color = BlockArmadaPixelArt.Hex(color), size = 1, life = life, gravity = .00032f });

    /// <summary>A puff of smoke drifting off; grey, or first lit by fire.</summary>
    public void Smoke(Vector2 at, Vector2 speed, float radius, float life, int seed, bool grey, float delay = 0f) =>
        puffs.Add(new Puff { p = at, v = speed, radius = radius, at = Now + delay, life = life, seed = seed, grey = grey });

    public void Twinkle(Vector2 at, float life, float delay = 0f) => sparks.Add(new Spark { p = at, at = Now + delay, life = life });

    /// <summary>A small word rising over a cell.</summary>
    public void Say(string text, Vector2Int cell, int color, int outline, int size = 1, float delay = 0f) =>
        Text(text, new Vector2(cell.x * BlockArmadaPixelLayer.Cell + 10f, Mathf.Max(4f, (board.Rows - 1 - cell.y) * BlockArmadaPixelLayer.Cell - 8f)),
            10f, color, outline, size, 1000f, delay);

    /// <summary>A small word rising from a place; at is the middle of its top.</summary>
    public void Text(string text, Vector2 at, float rise, int color, int outline, int size, float life, float delay = 0f) =>
        words.Add(new Word
        {
            text = text, p = at, rise = rise, color = BlockArmadaPixelArt.Hex(color), outline = BlockArmadaPixelArt.Hex(outline),
            size = size, at = Now + delay, life = life
        });

    // Players found the shaking too strong: every shake is a quarter of what its caller asks, 1.5 px at most.
    private const float ShakeScale = .25f, MostShake = 1.5f;

    /// <summary>The board nudges once and settles; px is how hard the hit is, not how far the board moves.</summary>
    public void Shake(float px)
    {
        if (board == null) return;
        float strength = Mathf.Min(px * ShakeScale, MostShake) * board.cellSize / BlockArmadaPixelLayer.Cell;
        DG.Tweening.ShortcutExtensions.DOKill(board.transform, true);
        DG.Tweening.ShortcutExtensions.DOShakePosition(board.transform, .3f, new Vector3(0f, strength, 0f), 20, 0f);
    }

    private Picture NewPicture(Sprite sprite, bool asSilhouette)
    {
        var image = new GameObject("Picture", typeof(RectTransform)).AddComponent<Image>();
        image.rectTransform.SetParent(layer.transform, false);
        image.sprite = asSilhouette ? Silhouette(sprite) : sprite;
        image.raycastTarget = false;
        image.enabled = false;
        return new Picture { image = image };
    }

    /// <summary>A picture's shape in plain white, made from it once.</summary>
    public static Sprite Silhouette(Sprite sprite)
    {
        if (sprite == null) return null;
        if (silhouettes.TryGetValue(sprite, out Sprite white) && white != null) return white;
        Rect r = sprite.textureRect;
        int w = Mathf.RoundToInt(r.width), h = Mathf.RoundToInt(r.height);
        // The art is not readable from scripts, so it is copied through a render texture.
        RenderTexture before = RenderTexture.active, copy = RenderTexture.GetTemporary(sprite.texture.width, sprite.texture.height, 0);
        Graphics.Blit(sprite.texture, copy);
        RenderTexture.active = copy;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = sprite.name + " white" };
        tex.ReadPixels(new Rect(r.x, r.y, w, h), 0, 0);
        RenderTexture.active = before;
        RenderTexture.ReleaseTemporary(copy);
        Color32[] px = tex.GetPixels32();
        for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, px[i].a);
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return silhouettes[sprite] = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), sprite.pixelsPerUnit);
    }

    // ---- the show ----

    private void LateUpdate()
    {
        if (layer == null) return;
        bool covered = BlockArmadaFx.PopupShowing() || BlockArmadaEndScreen.Showing || BlockArmadaTutorial.Showing;
        bool idle = acts.Count + shards.Count + rings.Count + puffs.Count + sparks.Count + words.Count == 0;
        if (stage.gameObject.activeSelf == (covered || idle)) stage.gameObject.SetActive(!covered && !idle);
        if (covered || idle) return;

        float dt = Mathf.Min(Time.deltaTime, .05f) * 1000f;
        Now += dt;
        layer.LieOverBoard(board);
        top.LieOverBoard(board);
        layer.Begin();
        top.Begin();
        RunActs();
        DrawRings();
        DrawPuffs(dt);
        DrawShards(dt);
        DrawSparks();
        DrawWords();
        layer.End();
        top.End();
    }

    private void RunActs()
    {
        // An act's ending may start others: those are drawn from the next frame on.
        int count = acts.Count;
        for (int i = 0; i < count; i++)
        {
            Act a = acts[i];
            float age = Now - a.at;
            if (a.stopped || age < 0f) continue;
            if (age >= a.life)
            {
                a.stopped = true;
                a.done?.Invoke();
                if (acts.Count < count) return;            // the run was started over
                continue;
            }
            foreach (Picture p in a.pictures) p.placed = false;
            a.draw?.Invoke(layer, age);
            foreach (Picture p in a.pictures) if (p.image != null) p.image.enabled = p.placed;
        }
        for (int i = acts.Count - 1; i >= 0; i--)
            if (acts[i].stopped)
            {
                Drop(acts[i]);
                acts.RemoveAt(i);
            }
    }

    private static void Drop(Act act)
    {
        act.stopped = true;
        foreach (Picture p in act.pictures) if (p.image != null) Destroy(p.image.gameObject);
        act.pictures.Clear();
    }

    private void DrawRings()
    {
        rings.RemoveAll(r => Now - r.at >= r.life);
        foreach (Wave r in rings)
        {
            float t = (Now - r.at) / r.life, radius = 3f + r.radius * BlockArmadaPixelArt.EaseOut(t);
            int n = Mathf.Max(16, BlockArmadaPixelArt.Round(radius * 1.6f)), z = t < .5f ? r.width : 1;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                layer.Fill(BlockArmadaPixelArt.Round(r.p.x + Mathf.Cos(a) * radius - z / 2f), BlockArmadaPixelArt.Round(r.p.y + Mathf.Sin(a) * radius - z / 2f), z, z, r.color);
            }
        }
    }

    private void DrawPuffs(float dt)
    {
        float drag = Mathf.Pow(.985f, dt / 16.7f), rise = Mathf.Pow(.99f, dt / 16.7f);
        for (int i = puffs.Count - 1; i >= 0; i--)
        {
            Puff p = puffs[i];
            float age = Now - p.at, t = age / p.life;
            if (age < 0f) continue;
            if (t >= 1f) { puffs.RemoveAt(i); continue; }
            p.p += p.v * dt;
            p.v = new Vector2(p.v.x * drag, p.v.y * rise);
            puffs[i] = p;
            int color = p.grey ? (t < .3f ? 0x8c98b0 : 0x5a6a82) : t < .15f ? 0xffb05a : t < .4f ? 0x6a7a92 : 0x4a5a72;
            BlockArmadaFxArt.Disc(layer, p.p.x, p.p.y, p.radius + 5f * BlockArmadaPixelArt.EaseOut(t), BlockArmadaPixelArt.Hex(color), 1.2f,
                p.seed + Mathf.FloorToInt(age / 90f), t > .55f);
        }
    }

    private void DrawShards(float dt)
    {
        float drag = Mathf.Pow(.994f, dt / 16.7f);
        for (int i = shards.Count - 1; i >= 0; i--)
        {
            Shard s = shards[i];
            s.life -= dt;
            if (s.life <= 0f) { shards.RemoveAt(i); continue; }
            s.p += s.v * dt;
            s.v = new Vector2(s.v.x * drag, s.v.y + s.gravity * dt);
            shards[i] = s;
            int z = s.life > 200f ? s.size : 1;
            layer.Fill(BlockArmadaPixelArt.Round(s.p.x), BlockArmadaPixelArt.Round(s.p.y), z, z, s.color);
        }
    }

    private void DrawSparks()
    {
        sparks.RemoveAll(s => Now - s.at >= s.life);
        foreach (Spark s in sparks)
            if (Now >= s.at) BlockArmadaPixelArt.Twinkle(layer, s.p.x, s.p.y, Now - s.at, s.life);
    }

    private void DrawWords()
    {
        words.RemoveAll(w => Now - w.at >= w.life);
        foreach (Word w in words)
        {
            float age = Now - w.at, t = age / w.life;
            if (age < 0f || (t > .82f && Mathf.FloorToInt(age / 45f) % 2 != 0)) continue;       // blinks out
            int k = w.size > 1 && age < 70f ? w.size + 1 : w.size;
            float half = BlockArmadaPixelFont.Width(w.text, k) / 2f + 2f, y = w.p.y - BlockArmadaPixelArt.EaseOut(t * 2.2f) * w.rise - (k - w.size) * 3f;
            // Never off the sides of the screen, which is 195 px wide with the board 10 px in.
            BlockArmadaPixelArt.Text(top, w.text, Mathf.Clamp(w.p.x, half - 10f, 185f - half), y, k, w.color, w.outline);
        }
    }
}
