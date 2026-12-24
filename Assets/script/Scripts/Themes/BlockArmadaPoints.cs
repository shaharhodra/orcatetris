using System.Collections.Generic;
using UnityEngine;

// The points over the board in Pirate mode, as in the HTML game: a +1 on every gem just placed,
// which then flies to the score, and what a clear earned, rising from the cleared lines, with the
// seconds it gave back. The plain Classic shows only what a clear earned, smaller. Only the look: the score itself is already counted. Built by BlockArmadaHud.
// Runs after BlockArmadaBigWords, so the points are drawn over the words' star.
[DefaultExecutionOrder(10)]
public class BlockArmadaPoints : MonoBehaviour
{
    private struct Plus { public Vector2 at; public float start; }
    private struct Popup { public string text; public Vector2 at; public float rise, start, life; public int size; public Color32 color, outline; }

    private const float PlusLife = 640f, PlaceMs = 80f;

    private readonly List<Plus> pluses = new List<Plus>();
    private readonly List<Popup> popups = new List<Popup>();
    private RectTransform root, score;
    private GridBoard board;
    private GridPlacer placer;
    private BlockArmadaPixelLayer layer;
    private float now;                                    // ms

    public void Init(RectTransform canvasRoot, RectTransform scoreText)
    {
        root = canvasRoot;
        score = scoreText;
    }

    private void Start()
    {
        board = FindFirstObjectByType<GridBoard>();
        placer = FindFirstObjectByType<GridPlacer>();
        if (root != null) layer = BlockArmadaPixelLayer.Create(root, "BA_Points", new Vector2(176f, 176f));
        if (placer != null)
        {
            placer.OnBlocksPlacedBeforeClear += HandlePlaced;
            placer.OnLinesCleared += HandleLinesCleared;
        }
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent += HandleRestart;
    }

    private void OnDestroy()
    {
        if (placer != null)
        {
            placer.OnBlocksPlacedBeforeClear -= HandlePlaced;
            placer.OnLinesCleared -= HandleLinesCleared;
        }
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent -= HandleRestart;
        if (layer != null) Destroy(layer.gameObject);
    }

    private void HandleRestart(LevelData _)
    {
        pluses.Clear();
        popups.Clear();
        if (layer != null) layer.Wipe();
    }

    private void HandlePlaced(List<Vector2Int> cells)
    {
        if (board == null || !BlockArmadaFeatures.InPirate) return;
        for (int i = 0; i < cells.Count; i++)
            pluses.Add(new Plus
            {
                at = new Vector2((cells[i].x + 0.5f) * BlockArmadaPixelLayer.Cell, (board.Rows - 1 - cells[i].y) * BlockArmadaPixelLayer.Cell + 3f),
                start = now + PlaceMs + i * 22f
            });
    }

    private void HandleLinesCleared(LineClearResult result)
    {
        if (result.LinesCleared <= 0) return;
        float first = now + BlockArmadaClearRules.FirstPopMs;
        int points = ScoreManager.instance != null ? ScoreManager.instance.BlockArmadaRules.LastClearPoints : 0;
        Vector2 centre = BlockArmadaClearFx.Current != null ? BlockArmadaClearFx.Current.Centre : new Vector2(88f, 88f);
        if (!BlockArmadaFeatures.InPirate)
        {
            int earned = ScoreManager.instance != null ? ScoreManager.instance.ClassicClearPoints : 0;
            if (earned > 0)
                popups.Add(new Popup
                {
                    text = "+" + earned, at = centre + new Vector2(0f, -4f), rise = 16f, start = first + 100f, life = 800f, size = 1,
                    color = BlockArmadaPixelArt.Hex(0xffe98f), outline = BlockArmadaPixelArt.Hex(0x4a2a08)
                });
            return;
        }
        // The points rise from the lines; when a big word comes there, they go right under it instead.
        int streak = ScoreManager.instance != null ? ScoreManager.instance.BlockArmadaRules.Streak : 1;
        BlockArmadaWordRules.ForMove(result.LinesCleared, streak, out string word, out _);
        bool underWord = word != null;
        if (points > 0)
            popups.Add(new Popup
            {
                text = "+" + points, rise = underWord ? 4f : 16f,
                at = underWord ? new Vector2(88f, BlockArmadaBigWords.WordY(centre.y) + 32f) : centre + new Vector2(0f, -7f),
                start = first + 100f, life = 1000f, size = 2,
                color = BlockArmadaPixelArt.Hex(0xffe98f), outline = BlockArmadaPixelArt.Hex(0x4a2a08)
            });
        int seconds = Mathf.RoundToInt(BlockArmadaClock.BonusFor(result.LinesCleared, false, 0));
        if (seconds > 0)
            popups.Add(new Popup
            {
                text = "+" + seconds + "s", at = new Vector2(138f, -33f), rise = 5f, start = first + 120f, life = 900f, size = 1,
                color = BlockArmadaPixelArt.Hex(0x8dffb0), outline = BlockArmadaPixelArt.Hex(0x0b4a2c)
            });
    }

    private void Update()
    {
        now += Mathf.Min(Time.deltaTime, 0.05f) * 1000f;
        if (layer == null) return;
        pluses.RemoveAll(p => now - p.start >= PlusLife);
        popups.RemoveAll(p => now - p.start >= p.life);
        bool covered = BlockArmadaFx.PopupShowing() || BlockArmadaEndScreen.Showing || BlockArmadaTutorial.Showing;
        if (covered || pluses.Count + popups.Count == 0)
        {
            layer.Wipe();
            return;
        }

        layer.transform.SetAsLastSibling();
        layer.LieOverBoard(board);
        layer.Begin();

        Vector2 target = score != null ? layer.ToGame(score.TransformPoint(score.rect.center)) - new Vector2(0f, 4f) : new Vector2(30f, -152f);
        foreach (Plus p in pluses)
        {
            float age = now - p.start;
            if (age < 0f) continue;
            Vector2 at = p.at - new Vector2(0f, 7f * BlockArmadaPixelArt.EaseOut(age / 240f));
            if (age > 300f)
            {
                float u = Mathf.Min(1f, (age - 300f) / 340f);
                at = Vector2.Lerp(at, target, u * u);
            }
            BlockArmadaPixelArt.Text(layer, "+1", at.x, at.y, 1, BlockArmadaPixelArt.White, BlockArmadaPixelArt.Hex(0x06142a));
        }

        foreach (Popup p in popups)
        {
            float age = now - p.start, t = age / p.life;
            if (age < 0f || (t > 0.82f && Mathf.FloorToInt(age / 45f) % 2 != 0)) continue;    // blinks out
            int k = p.size > 1 && age < 70f ? p.size + 1 : p.size;
            float y = p.at.y - BlockArmadaPixelArt.EaseOut(t * 2.2f) * p.rise - (k - p.size) * 3f;
            BlockArmadaPixelArt.Text(layer, p.text, p.at.x, y, k, p.color, p.outline);
        }
        layer.End();
    }
}
