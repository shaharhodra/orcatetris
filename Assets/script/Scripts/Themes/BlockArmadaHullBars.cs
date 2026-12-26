using UnityEngine;
using UnityEngine.UI;

// What is left of the two ships in Pirate mode, on the board's top edge: our hearts and our ship's
// level on the left, the pirates' strength on the right with their hat in its porthole. Shows
// BlockArmadaBattleRun's battle. Built by BlockArmadaHud.
public class BlockArmadaHullBars : MonoBehaviour
{
    public static BlockArmadaHullBars Current { get; private set; }

    // The pair's top left, in game px from the board's top left cell corner.
    private const float X = -2f, Y = -24f;
    private const float TickMs = 90f;

    /// <summary>The middle of the porthole, in game px from the board's top left cell corner.</summary>
    public static Vector2 PortholeOnBoard => new Vector2(X, Y) + BlockArmadaBarArt.Porthole;

    /// <summary>The middle of our bar, likewise.</summary>
    public static Vector2 OursOnBoard => new Vector2(X + BlockArmadaBarArt.Side * .5f, Y + BlockArmadaBarArt.Height * .5f);

    private RectTransform root;
    private GridBoard board;
    private BlockArmadaPixelLayer layer;
    private Image hat;
    private Sprite plainHat, litHat;
    private float now, shown = 1f;                        // now in ms
    private float oursAt = float.NegativeInfinity, theirsAt = float.NegativeInfinity, kickAt = float.NegativeInfinity;
    private Color32 oursColor, theirsColor;

    public void Init(RectTransform canvasRoot, Sprite plainHat, Sprite litHat)
    {
        root = canvasRoot;
        this.plainHat = plainHat;
        this.litHat = litHat;
    }

    private void Awake() => Current = this;

    private void Start()
    {
        board = FindFirstObjectByType<GridBoard>();
        if (root == null) return;
        layer = BlockArmadaPixelLayer.Create(root, "BA_HullBars", new Vector2(176f, 176f)).OnItsOwn();
        layer.transform.SetAsFirstSibling();               // under the HUD and the effects
        if (plainHat != null)
        {
            hat = new GameObject("Hat", typeof(RectTransform)).AddComponent<Image>();
            hat.rectTransform.SetParent(layer.transform, false);
            hat.raycastTarget = false;
        }
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (layer != null) Destroy(layer.gameObject);
    }

    /// <summary>A heart came or went: our bar lights up in this colour, after a delay in ms.</summary>
    public void FlashOurs(Color32 color, float delay = 0f)
    {
        oursColor = color;
        oursAt = now + delay;
    }

    /// <summary>The pirates were hit.</summary>
    public void FlashTheirs(Color32 color)
    {
        theirsColor = color;
        theirsAt = now;
    }

    /// <summary>The hat is knocked about (the orca came).</summary>
    public void KickHat() => kickAt = now;

    private void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f) * 1000f;
        now += dt;
        BlockArmadaBattleRun run = BlockArmadaBattleRun.Current;
        if (layer == null || run == null) return;

        bool show = !BlockArmadaFx.PopupShowing();
        if (layer.gameObject.activeSelf != show) layer.gameObject.SetActive(show);
        if (!show) return;

        BlockArmadaBattle battle = run.Battle;
        shown += ((float)battle.FoeLeft / battle.FoeMost - shown) * Mathf.Min(1f, dt / 90f);
        int tick = Mathf.FloorToInt(now / TickMs);
        bool blink = tick % 4 < 2;

        layer.LieOverBoard(board);
        layer.Begin();
        BlockArmadaBarArt.Ours(layer, X, Y, battle.Hearts, battle.MostHearts, blink);
        BlockArmadaBarArt.Theirs(layer, X, Y, shown, battle.FoeLeft, run.Aiming, now);
        BlockArmadaBarArt.Tag(layer, X, Y, "LEVEL " + (battle.Level + 1));
        BlockArmadaBarArt.Flash(layer, X, Y, BlockArmadaBarArt.Side - 4f, oursColor, now - oursAt);
        BlockArmadaBarArt.Flash(layer, X + BlockArmadaBarArt.TheirsAt, Y, BlockArmadaBarArt.Side - 24f, theirsColor, now - theirsAt);
        if (run.InDanger && Mathf.FloorToInt(now / 160f) % 2 != 0) BlockArmadaBarArt.DangerLines(layer, X, Y);
        layer.End();
        PlaceHat(run.Aiming, blink, tick);
    }

    // The hat bobs in the porthole; while they aim it shakes and its eyes blink red.
    private void PlaceHat(bool aiming, bool blink, int tick)
    {
        if (hat == null) return;
        hat.sprite = aiming && blink && litHat != null ? litHat : plainHat;
        float x = X + BlockArmadaBarArt.Porthole.x - 9.5f, y = Y + BlockArmadaBarArt.Porthole.y - 6.5f;
        if (tick % 8 >= 4) y += .5f;
        if (aiming && tick % 2 != 0) x += .5f;
        float kick = now - kickAt;
        if (kick < 500f) x += Mathf.Round(10f * Mathf.Exp(-kick / 120f) * Mathf.Cos(kick / 50f)) * .5f;

        // The picture is two of its pixels to a game pixel.
        Vector2 size = layer.GameSize, sprite = plainHat.rect.size * .5f;
        RectTransform rt = hat.rectTransform;
        rt.anchorMin = new Vector2(x / size.x, 1f - (y + sprite.y) / size.y);
        rt.anchorMax = new Vector2((x + sprite.x) / size.x, 1f - y / size.y);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }
}
