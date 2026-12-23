using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// What a Block Armada special tile looks and sounds like when it goes off, as in the HTML game
// (Classic):
//   powder keg - white flash, fireball, shock rings, debris, embers and smoke, BOOM!
//   anchor     - drops down its column and lands with a splash, ANCHOR!
//   tide       - four wave fronts race out along its row and its column, TIDE!
//   hourglass  - flips and flies into the clock
//   starfish   - leaps to the middle, spins its light, then dives into the score
//   treasure   - a burst of gold, TREASURE!
//   ORCA A     - a burst of red and white as it is collected
// The README of the art says these effects were drawn by code, not images, so they are built
// here from three generated shapes (a disc, a ring and a square). Built by BlockArmadaHud.
public class BlockArmadaSpecialFx : MonoBehaviour
{
    private const int Order = 30;   // above the board, the gems and the specials

    private RectTransform root;
    private TMP_FontAsset font;
    private RectTransform scoreTarget;
    private GridBoard board;
    private float cell = 1f;

    private class Bit
    {
        public SpriteRenderer sr;
        public Vector3 v;
        public float gravity, drag, age, life, delay, size0, size1;
        public Color color;
    }
    private readonly List<Bit> bits = new List<Bit>();
    private readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();

    public void Init(RectTransform root, TMP_FontAsset font, RectTransform scoreTarget)
    {
        this.root = root;
        this.font = font;
        this.scoreTarget = scoreTarget;
    }

    private void Start()
    {
        board = FindFirstObjectByType<GridBoard>();
        if (board != null)
            cell = Vector3.Distance(board.GridToWorld(new Vector2Int(0, 0)), board.GridToWorld(new Vector2Int(1, 0)));
        BlockArmadaSpecialBlock.Fired += HandleFired;
    }

    private void OnDestroy()
    {
        BlockArmadaSpecialBlock.Fired -= HandleFired;
    }

    // A special goes off when the cannon ball reaches it.
    private void HandleFired(BlockArmadaSpecial type, Vector2Int at, Vector3 world)
    {
        float wait = BlockArmadaClearFx.Current != null ? BlockArmadaClearFx.Current.DelayFor(at) : 0f;
        if (wait <= 0f) Play(type, at, world);
        else DOVirtual.DelayedCall(wait, () => { if (this != null) Play(type, at, world); }, ignoreTimeScale: false).SetLink(gameObject);
    }

    private void Play(BlockArmadaSpecial type, Vector2Int at, Vector3 world)
    {
        if (board == null) return;
        world.z = board.transform.position.z;
        switch (type)
        {
            case BlockArmadaSpecial.Bomb: Bomb(world); break;
            case BlockArmadaSpecial.Anchor: Anchor(at, world); break;
            case BlockArmadaSpecial.Tide: Tide(at, world); break;
            case BlockArmadaSpecial.Hourglass: Hourglass(world); break;
            case BlockArmadaSpecial.Star: Star(world); break;
            case BlockArmadaSpecial.Chest: Chest(world); break;
            case BlockArmadaSpecial.OrcaA1:
            case BlockArmadaSpecial.OrcaA2:
            case BlockArmadaSpecial.OrcaA3: Letter(type, world); break;
        }
    }

    // ---- the effects ----

    private static readonly Color Gold = new Color32(255, 233, 143, 255);
    private static readonly Color Foam = new Color32(191, 238, 255, 255);

    private void Bomb(Vector3 p)
    {
        Flash(Color.white, 0.6f, 0.18f);
        Shake(0.3f, 0.28f);
        Disc(p, new Color32(255, 122, 40, 255), 0.4f, 3.2f, 0.36f);                 // fireball
        Disc(p, new Color32(255, 246, 196, 255), 0.2f, 1.9f, 0.22f);                // its white heart
        Ring(p, Gold, 2.6f, 0.4f);
        Ring(p, Color.white, 1.7f, 0.26f);
        Burst(p, 22, new Color[] { new Color32(90, 52, 0, 255), new Color32(138, 90, 42, 255), new Color32(27, 34, 51, 255), new Color32(58, 36, 16, 255) },
            2.5f, 6.5f, 0.16f, 0.26f, 0.65f, -9f);                                  // debris
        Burst(p, 16, new Color[] { new Color32(255, 216, 74, 255), new Color32(255, 122, 40, 255), Color.white },
            1f, 3.2f, 0.07f, 0.1f, 0.9f, 1.2f);                                     // embers rising
        for (int i = 0; i < 10; i++)                                                // smoke
        {
            float a = i / 10f * Mathf.PI * 2f + Random.value * 0.4f, v = 0.4f + Random.value * 0.7f;
            var dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
            Add(Form.Disc, p + dir * cell * 0.3f, dir * v * cell + Vector3.up * 0.5f * cell, 0f, 1.5f,
                0.8f + Random.value * 0.5f, 0.14f, 0.3f, 0.9f, new Color(0.27f, 0.3f, 0.36f, 0.55f));
        }
        Say("BOOM!", p, new Color32(255, 176, 90, 255));
        BlockArmadaSound.Play("bomb");
    }

    private void Anchor(Vector2Int at, Vector3 p)
    {
        Vector3 a = board.GridToWorld(new Vector2Int(at.x, 0)), b = board.GridToWorld(new Vector2Int(at.x, board.Rows - 1));
        Vector3 bottom = a.y < b.y ? a : b;
        bottom.z = p.z;
        float fall = Mathf.Clamp(Mathf.Abs(p.y - bottom.y) / cell * 0.045f, 0.12f, 0.3f);
        Say("ANCHOR!", p, new Color32(226, 232, 244, 255));
        BlockArmadaSound.Play("anchorDrop");

        SpriteRenderer anchor = Picture(BlockArmadaSpecial.Anchor, p, 1.1f);
        if (anchor != null)
        {
            anchor.transform.DOMove(bottom, fall).SetEase(Ease.InQuad).SetLink(anchor.gameObject);
            // speed lines behind it
            for (int i = 0; i < 3; i++)
            {
                SpriteRenderer line = Get(Form.Square);
                line.color = new Color(1f, 1f, 1f, 0.7f);
                line.transform.position = p + new Vector3((i - 1) * cell * 0.28f, cell * 0.6f, 0f);
                line.transform.localScale = new Vector3(cell * 0.05f, cell * 0.8f, 1f);
                line.transform.DOMove(bottom + new Vector3((i - 1) * cell * 0.28f, cell * 0.9f, 0f), fall).SetEase(Ease.InQuad);
                line.DOFade(0f, fall + 0.1f).OnComplete(() => Put(line));
            }
        }
        DOVirtual.DelayedCall(fall, () =>
        {
            if (this == null) return;
            Shake(0.3f, 0.28f);
            Flash(new Color32(191, 233, 255, 255), 0.35f, 0.16f);
            Ring(bottom, Color.white, 2f, 0.3f);
            Burst(bottom, 24, new Color[] { Color.white, Foam, new Color32(63, 224, 245, 255), new Color32(159, 224, 255, 255) },
                2f, 5.5f, 0.08f, 0.14f, 0.65f, -11f, upward: true);
            BlockArmadaSound.Play("anchorLand");
            if (anchor != null)
            {
                anchor.DOFade(0f, 0.25f).SetLink(anchor.gameObject);
                anchor.transform.DOScale(anchor.transform.localScale * 1.3f, 0.25f).SetLink(anchor.gameObject)
                    .OnComplete(() => { if (anchor != null) Destroy(anchor.gameObject); });
            }
        }).SetLink(gameObject);
    }

    private void Tide(Vector2Int at, Vector3 p)
    {
        Flash(new Color32(159, 224, 255, 255), 0.3f, 0.24f);
        Shake(0.2f, 0.14f);
        Ring(p, new Color32(216, 251, 255, 255), 1.3f, 0.26f);
        Say("TIDE!", p, new Color32(216, 251, 255, 255));
        BlockArmadaSound.Play("tide");

        Vector2Int[] ends = { new Vector2Int(0, at.y), new Vector2Int(board.Columns - 1, at.y), new Vector2Int(at.x, 0), new Vector2Int(at.x, board.Rows - 1) };
        foreach (Vector2Int e in ends)
        {
            Vector3 to = board.GridToWorld(e);
            to.z = p.z;
            Vector3 dir = (to - p).sqrMagnitude > 1e-6f ? (to - p).normalized : Vector3.zero;
            to += dir * cell * 0.5f;
            float dur = 0.06f + Vector3.Distance(p, to) / cell * 0.05f;
            SpriteRenderer front = Get(Form.Disc);
            front.color = new Color(0.85f, 0.98f, 1f, 0.9f);
            front.transform.position = p;
            bool across = Mathf.Abs(dir.x) > 0.5f;
            front.transform.localScale = across ? new Vector3(cell * 0.45f, cell * 0.95f, 1f) : new Vector3(cell * 0.95f, cell * 0.45f, 1f);
            front.transform.DOMove(to, dur).SetEase(Ease.OutQuad).OnUpdate(() =>
            {
                if (Random.value < 0.6f)
                    Add(Form.Square, front.transform.position + (Vector3)(Random.insideUnitCircle * cell * 0.3f),
                        (Vector3)(Random.insideUnitCircle * cell) - dir * cell * 0.8f, -3f, 0f, 0.4f, 0f, 0.08f, 0.03f,
                        Random.value < 0.5f ? Color.white : Foam);
            }).OnComplete(() => front.DOFade(0f, 0.12f).OnComplete(() => Put(front)));
        }
    }

    // The hourglass and the starfish fly up to the top bar, which the HUD canvas covers, so their
    // flights are drawn in the UI, over everything.
    private void Hourglass(Vector3 p)
    {
        Ring(p, Gold, 1.1f, 0.26f);
        Burst(p, 10, new Color[] { Gold, new Color32(255, 216, 74, 255), Color.white }, 1f, 2.8f, 0.07f, 0.1f, 0.5f, 0.5f);
        BlockArmadaSound.Play("hourglass");
        RectTransform clock = BlockArmadaTimer.Current != null ? BlockArmadaTimer.Current.ClockTarget : null;
        RectTransform glass = UiPicture(BlockArmadaSpecial.Hourglass, p, out float size);
        if (glass == null) return;
        if (clock == null)
        {
            glass.GetComponent<Image>().DOFade(0f, 0.4f).SetLink(glass.gameObject).OnComplete(() => Destroy(glass.gameObject));
            return;
        }
        Vector2 from = glass.anchoredPosition, to = UiPoint(clock);
        DOVirtual.Float(0f, 1f, 0.62f, t =>
        {
            float e = t * t * (3f - 2f * t);
            glass.anchoredPosition = Vector2.Lerp(from, to, e) + Vector2.up * Mathf.Sin(t * Mathf.PI) * size * 1.5f;
            glass.localEulerAngles = new Vector3(0f, 0f, 180f * e);
            glass.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, e);
        }).SetEase(Ease.Linear).SetLink(glass.gameObject).OnComplete(() =>
        {
            clock.DOKill(true);
            clock.DOPunchScale(Vector3.one * 0.25f, 0.25f, 5, 0.5f);
            Destroy(glass.gameObject);
        });
    }

    private void Star(Vector3 p)
    {
        Flash(Gold, 0.25f, 0.2f);
        BlockArmadaSound.Play("star");
        RectTransform star = UiPicture(BlockArmadaSpecial.Star, p, out float size);
        if (star == null) return;
        Vector3 mid = board.transform.position;
        mid.z = p.z;
        Vector2 middle = UiPointOf(mid);
        var seq = DOTween.Sequence().SetLink(star.gameObject);
        seq.Append(star.DOAnchorPos(middle, 0.4f).SetEase(Ease.OutBack));
        seq.Join(star.DOScale(2.2f, 0.4f).SetEase(Ease.OutBack));
        seq.Append(star.DOLocalRotate(new Vector3(0f, 0f, 360f), 0.45f, RotateMode.FastBeyond360).SetEase(Ease.InOutQuad));
        seq.InsertCallback(0.45f, () => { Ring(mid, Gold, 2.4f, 0.4f); Burst(mid, 14, new Color[] { Gold, Color.white, new Color32(255, 138, 216, 255) }, 1.5f, 3.5f, 0.07f, 0.1f, 0.6f, 0f); });
        if (scoreTarget != null)
        {
            seq.Append(star.DOAnchorPos(UiPoint(scoreTarget), 0.4f).SetEase(Ease.InQuad));
            seq.Join(star.DOScale(0.6f, 0.4f).SetEase(Ease.InQuad));
        }
        else seq.Append(star.GetComponent<Image>().DOFade(0f, 0.3f));
        seq.OnComplete(() =>
        {
            if (scoreTarget != null)
            {
                BlockArmadaSound.Play("starLand");
                scoreTarget.DOKill(true);
                scoreTarget.DOPunchScale(Vector3.one * 0.25f, 0.25f, 5, 0.5f);
            }
            if (star != null) Destroy(star.gameObject);
        });
    }

    // The tile as a UI picture over the board cell at world position p; size is a cell in UI units.
    private RectTransform UiPicture(BlockArmadaSpecial type, Vector3 p, out float size)
    {
        size = 0f;
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        Sprite[] frames = decor != null ? decor.SpecialFrames(type) : null;
        if (root == null || frames == null || frames.Length == 0 || frames[0] == null) return null;
        Vector2 at = UiPointOf(p);
        size = Vector2.Distance(at, UiPointOf(p + Vector3.right * cell));
        var go = new GameObject("BA_FxTileUi", typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(root, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.one * size;
        rt.anchoredPosition = at;
        var img = go.AddComponent<Image>();
        img.sprite = frames[0];
        img.preserveAspect = true;
        img.raycastTarget = false;
        return rt;
    }

    // A board point, as a centre-anchored position under the canvas root (as BlockArmadaFx.Say does).
    private Vector2 UiPointOf(Vector3 world)
    {
        Camera cam = Camera.main;
        Canvas canvas = root != null ? root.GetComponent<Canvas>() : null;
        if (cam == null || canvas == null) return Vector2.zero;
        Camera uiCam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root, cam.WorldToScreenPoint(world), uiCam, out Vector2 local);
        return local - root.rect.center;
    }

    // Where a UI element's centre is, in the same terms.
    private Vector2 UiPoint(RectTransform rt) =>
        (Vector2)root.InverseTransformPoint(rt.TransformPoint(rt.rect.center)) - root.rect.center;

    private void Chest(Vector3 p)
    {
        Flash(Gold, 0.3f, 0.22f);
        Burst(p, 18, new Color[] { new Color32(255, 207, 51, 255), new Color32(255, 244, 194, 255), Color.white }, 1.5f, 4.5f, 0.07f, 0.13f, 0.7f, 2f);
        Ring(p, Gold, 1.5f, 0.3f);
        Say("TREASURE!", p, Gold);
        BlockArmadaSound.Play("chest");
    }

    private void Letter(BlockArmadaSpecial type, Vector3 p)
    {
        Burst(p, 14, new Color[] { Color.white, new Color32(255, 90, 100, 255), Gold }, 1.5f, 3.8f, 0.07f, 0.12f, 0.5f, 0f);
        Ring(p, Color.white, 1.2f, 0.26f);
        SpriteRenderer a = Picture(type, p, 1f);
        if (a == null) return;
        a.transform.DOMove(p + Vector3.up * cell * 1.2f, 0.5f).SetEase(Ease.OutQuad).SetLink(a.gameObject);
        a.DOFade(0f, 0.5f).SetEase(Ease.InQuad).SetLink(a.gameObject).OnComplete(() => { if (a != null) Destroy(a.gameObject); });
    }

    // ---- building blocks ----

    private enum Form { Disc, Ring, Square }

    private static Sprite disc, ring, square;

    /// <summary>A soft white disc, 1 world unit across (also used by the time bar's porthole).</summary>
    public static Sprite DiscSprite => FormSprite(Form.Disc);

    private static Sprite FormSprite(Form s)
    {
        switch (s)
        {
            case Form.Disc: return disc != null ? disc : disc = MakeSprite(64, (d, r) => Mathf.Clamp01(r - d));
            case Form.Ring: return ring != null ? ring : ring = MakeSprite(64, (d, r) => Mathf.Clamp01(1f - Mathf.Abs(d - (r - 4f)) / 3f));
            default: return square != null ? square : square = MakeSprite(4, (d, r) => 1f);
        }
    }

    // A white shape, 1 world unit across.
    private static Sprite MakeSprite(int size, System.Func<float, float, float> alpha)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        float c = (size - 1) * 0.5f, r = size * 0.5f;
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                px[y * size + x] = new Color(1f, 1f, 1f, alpha(d, r));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return UnityEngine.Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private SpriteRenderer Get(Form s)
    {
        SpriteRenderer sr = pool.Count > 0 ? pool.Pop() : null;
        if (sr == null)
        {
            var go = new GameObject("BA_Fx");
            go.transform.SetParent(transform, false);
            sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = Order;
        }
        sr.gameObject.SetActive(true);
        sr.sprite = FormSprite(s);
        sr.transform.rotation = Quaternion.identity;
        return sr;
    }

    private void Put(SpriteRenderer sr)
    {
        if (sr == null) return;
        sr.DOKill();
        sr.transform.DOKill();
        sr.gameObject.SetActive(false);
        pool.Push(sr);
    }

    // A moving bit: sizes in cells, speeds in cells a second.
    private void Add(Form s, Vector3 at, Vector3 velocity, float gravity, float drag, float life, float delay,
        float size0, float size1, Color color)
    {
        SpriteRenderer sr = Get(s);
        sr.transform.position = at;
        sr.transform.localScale = Vector3.one * size0 * cell;
        sr.color = delay > 0f ? Color.clear : color;
        bits.Add(new Bit { sr = sr, v = velocity, gravity = gravity * cell, drag = drag, life = life, delay = delay, size0 = size0, size1 = size1, color = color });
    }

    private void Burst(Vector3 at, int n, Color[] colors, float v0, float v1, float s0, float s1, float life, float gravity, bool upward = false)
    {
        for (int i = 0; i < n; i++)
        {
            float a = upward ? Mathf.Lerp(0.2f, Mathf.PI - 0.2f, Random.value) : Random.value * Mathf.PI * 2f;
            float v = Mathf.Lerp(v0, v1, Random.value) * cell;
            float size = Mathf.Lerp(s0, s1, Random.value);
            Add(Form.Square, at, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * v, gravity, 1.5f,
                life * Mathf.Lerp(0.7f, 1.2f, Random.value), 0f, size, size * 0.6f, colors[Random.Range(0, colors.Length)]);
        }
    }

    private void Disc(Vector3 at, Color color, float from, float to, float dur)
    {
        SpriteRenderer sr = Get(Form.Disc);
        sr.transform.position = at;
        sr.transform.localScale = Vector3.one * from * cell;
        sr.color = color;
        sr.transform.DOScale(to * cell, dur).SetEase(Ease.OutQuad);
        sr.DOFade(0f, dur).SetEase(Ease.InQuad).OnComplete(() => Put(sr));
    }

    private void Ring(Vector3 at, Color color, float radius, float dur)
    {
        SpriteRenderer sr = Get(Form.Ring);
        sr.transform.position = at;
        sr.transform.localScale = Vector3.one * 0.2f * cell;
        sr.color = color;
        sr.transform.DOScale(radius * 2f * cell, dur).SetEase(Ease.OutQuad);
        sr.DOFade(0f, dur).SetEase(Ease.InQuad).OnComplete(() => Put(sr));
    }

    // The tile itself, lifted off the board for its own flight.
    private SpriteRenderer Picture(BlockArmadaSpecial type, Vector3 at, float size)
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        Sprite[] frames = decor != null ? decor.SpecialFrames(type) : null;
        if (frames == null || frames.Length == 0 || frames[0] == null) return null;
        var go = new GameObject("BA_FxTile");
        go.transform.SetParent(transform, false);
        go.transform.position = at;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.sortingOrder = Order + 1;
        float s = cell * size / Mathf.Max(0.0001f, Mathf.Max(sr.sprite.bounds.size.x, sr.sprite.bounds.size.y));
        go.transform.localScale = Vector3.one * s;
        return sr;
    }

    private void Flash(Color color, float alpha, float dur)
    {
        if (root == null) return;
        var go = new GameObject("BA_Flash", typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(root, false);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.raycastTarget = false;
        img.color = new Color(color.r, color.g, color.b, alpha);
        img.DOFade(0f, dur).SetEase(Ease.OutQuad).SetUpdate(true).OnComplete(() => Destroy(go));
    }

    private void Shake(float dur, float strength)
    {
        if (board == null) return;
        board.transform.DOKill(true);
        board.transform.DOShakePosition(dur, strength, 22);
    }

    private void Say(string text, Vector3 at, Color color) => BlockArmadaFx.Say(root, font, text, color, at);

    private void Update()
    {
        float dt = Time.deltaTime;
        for (int i = bits.Count - 1; i >= 0; i--)
        {
            Bit b = bits[i];
            if (b.sr == null) { bits.RemoveAt(i); continue; }
            if (b.delay > 0f)
            {
                b.delay -= dt;
                if (b.delay > 0f) continue;
                b.sr.color = b.color;
            }
            b.age += dt;
            float k = b.age / b.life;
            if (k >= 1f)
            {
                Put(b.sr);
                bits.RemoveAt(i);
                continue;
            }
            b.v.y += b.gravity * dt;
            b.v *= Mathf.Max(0f, 1f - b.drag * dt);
            b.sr.transform.position += b.v * dt;
            b.sr.transform.localScale = Vector3.one * Mathf.Lerp(b.size0, b.size1, k) * cell;
            Color c = b.color;
            c.a *= k < 0.6f ? 1f : 1f - (k - 0.6f) / 0.4f;
            b.sr.color = c;
        }
    }
}
