using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

// The score in Pirate mode, as in the HTML game: stars fly from the cleared gems to the score, each
// carrying its share of the points, and the number runs up as they arrive. Only the look: the score
// itself is already counted. Built by BlockArmadaHud.
[DefaultExecutionOrder(10)]
public class BlockArmadaScoreStars : MonoBehaviour
{
    public static BlockArmadaScoreStars Current { get; private set; }

    private struct Mote { public Vector2 from, over; public float at, life, points; }

    private static readonly CultureInfo Digits = CultureInfo.InvariantCulture;

    private readonly List<Mote> motes = new List<Mote>();
    private RectTransform root, star;
    private TextMeshProUGUI text;
    private GridBoard board;
    private GridPlacer placer;
    private BlockArmadaPixelLayer layer;
    private Color textColor;
    private float now, shown = -1f, bumpAt = float.NegativeInfinity;     // ms; shown is the number on screen
    private int written = -1;
    private string says = "0";

    public void Init(RectTransform canvasRoot, TextMeshProUGUI scoreText, RectTransform starIcon)
    {
        root = canvasRoot;
        text = scoreText;
        star = starIcon;
        textColor = scoreText.color;
    }

    private void Awake() => Current = this;

    private void Start()
    {
        board = FindFirstObjectByType<GridBoard>();
        placer = FindFirstObjectByType<GridPlacer>();
        if (root != null) layer = BlockArmadaPixelLayer.Create(root, "BA_ScoreStars", new Vector2(176f, 176f));
        if (placer != null) placer.OnLinesCleared += HandleLinesCleared;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent += HandleRestart;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (placer != null) placer.OnLinesCleared -= HandleLinesCleared;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent -= HandleRestart;
        if (layer != null) Destroy(layer.gameObject);
    }

    private void HandleRestart(LevelData _)
    {
        motes.Clear();
        shown = -1f;
    }

    /// <summary>The star beside the score, where the stars fly to.</summary>
    public RectTransform Star => star;

    /// <summary>The orca's blow: its points fly from what she struck.</summary>
    public void Strike(int points, int cells)
    {
        if (BlockArmadaClearFx.Current != null) Fly(points, Mathf.Min(16, 4 + cells));
    }

    private void HandleLinesCleared(LineClearResult result)
    {
        if (result.LinesCleared <= 0 || ScoreManager.instance == null || BlockArmadaClearFx.Current == null) return;
        int points = ScoreManager.instance.BlockArmadaRules.LastClearPoints;
        Fly(points, Mathf.Min(14, 4 + result.LinesCleared * 3 + (result.StarsFired > 0 ? 4 : 0)));
    }

    // From random gems of the clear under way, one after the other.
    private void Fly(int points, int count)
    {
        IReadOnlyList<BlockArmadaClearFx.ClearedGem> gems = BlockArmadaClearFx.Current.LastGems;
        if (points <= 0 || gems.Count == 0) return;
        for (int i = 0; i < count; i++)
        {
            BlockArmadaClearFx.ClearedGem gem = gems[Random.Range(0, gems.Count)];
            Vector2 from = new Vector2(gem.column * BlockArmadaPixelLayer.Cell + 10f, gem.row * BlockArmadaPixelLayer.Cell + 9f);
            motes.Add(new Mote
            {
                from = from, over = from + new Vector2((Random.value - 0.5f) * 70f, -30f - Random.value * 40f),
                at = now + gem.popsIn + 90f + i * 35f, life = 480f + Random.value * 160f, points = (float)points / count
            });
        }
    }

    // After the score text has been written the plain way.
    private void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f) * 1000f;
        now += dt;
        Arrive();
        RunNumber(dt);
        DrawStars();
    }

    private void Arrive()
    {
        if (motes.RemoveAll(m => now - m.at >= m.life) == 0) return;
        bumpAt = now;
        BlockArmadaSound.Play("coin");
    }

    private void RunNumber(float dt)
    {
        ScoreManager score = ScoreManager.instance;
        if (score == null || text == null) return;
        float target = score.FinalScore;
        foreach (Mote m in motes) target -= m.points;      // still on their way
        if (shown < 0f || target < shown - 0.5f && motes.Count == 0) shown = target;
        else if (target > shown) shown += (target - shown) * Mathf.Min(1f, dt / 70f);
        if (Mathf.Abs(target - shown) < 0.5f) shown = target;

        int number = Mathf.RoundToInt(shown);
        if (number != written)
        {
            written = number;
            says = number.ToString("N0", Digits);
        }
        if (text.text != says) text.text = says;

        // It jumps a pixel and lights up when a star lands.
        float age = now - bumpAt, px = root != null ? root.rect.width / 195f : 1f;
        text.color = age < 130f ? (Color)BlockArmadaPixelArt.Hex(0xffe98f) : textColor;
        var up = new Vector2(0f, age < 80f ? px : 0f);
        text.rectTransform.anchoredPosition = up;
        if (star != null) star.anchoredPosition = up;
    }

    private void DrawStars()
    {
        if (layer == null) return;
        bool covered = BlockArmadaFx.PopupShowing() || BlockArmadaEndScreen.Showing || BlockArmadaTutorial.Showing;
        if (covered || motes.Count == 0)
        {
            layer.Wipe();
            return;
        }
        layer.transform.SetAsLastSibling();
        layer.LieOverBoard(board);
        layer.Begin();
        Vector2 to = star != null ? layer.ToGame(star.TransformPoint(star.rect.center)) : new Vector2(5f, -151f);
        foreach (Mote m in motes)
        {
            float t = (now - m.at) / m.life;
            if (t < 0f) continue;
            Dot(Along(m, to, t - .14f), 1f, BlockArmadaPixelArt.Hex(0xf5a90c));
            Dot(Along(m, to, t - .07f), 2f, BlockArmadaPixelArt.Hex(0xffd84a));
            Vector2 p = Along(m, to, t);
            float x = BlockArmadaPixelArt.Round(p.x), y = BlockArmadaPixelArt.Round(p.y);
            layer.Fill(x - 1f, y, 3f, 1f, BlockArmadaPixelArt.Hex(0xffd84a));
            layer.Fill(x, y - 1f, 1f, 3f, BlockArmadaPixelArt.Hex(0xffd84a));
            layer.Fill(x, y, 1f, 1f, BlockArmadaPixelArt.White);
        }
        layer.End();
    }

    private void Dot(Vector2 p, float size, Color32 color) =>
        layer.Fill(BlockArmadaPixelArt.Round(p.x), BlockArmadaPixelArt.Round(p.y), size, size, color);

    // Up over the board and down to the score, gathering speed.
    private static Vector2 Along(Mote m, Vector2 to, float t)
    {
        t = Mathf.Max(0f, t);
        t *= t;
        float v = 1f - t;
        return v * v * m.from + 2f * v * t * m.over + t * t * to;
    }
}
