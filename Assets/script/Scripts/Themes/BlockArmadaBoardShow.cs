using System.Collections.Generic;
using UnityEngine;

// The light on the board itself in Pirate mode, as in the HTML game: the gold bulbs round it after a
// combo, the white front of a new wave's colours crossing it, and, when our ship is in danger, a good move
// marked with marching dashes. Built by BlockArmadaHud.
public class BlockArmadaBoardShow : MonoBehaviour
{
    public static BlockArmadaBoardShow Current { get; private set; }

    private const int SortingOrder = 8;                    // over the placed blocks, under the tray's
    private const float HintEveryMs = 400f, SparkMs = 260f;

    private struct Spark { public Vector2 p; public float at; }

    private readonly List<Spark> sparks = new List<Spark>();
    private GridBoard board;
    private GridPlacer placer;
    private ShapeTrayManager tray;
    private BlockArmadaWorldLayer layer;
    private float now, lightsAt = float.NegativeInfinity, hintAt = float.NegativeInfinity, sparkAt;   // ms
    private int strength;

    // The suggested move.
    private Vector2Int[] hintCells;
    private Vector2Int hintAtCell;

    /// <summary>The piece the hint is about; null when there is no hint.</summary>
    public Shape HintPiece { get; private set; }

    private void Awake() => Current = this;

    private void Start()
    {
        board = FindFirstObjectByType<GridBoard>();
        placer = FindFirstObjectByType<GridPlacer>();
        tray = FindFirstObjectByType<ShapeTrayManager>();
        if (board != null) layer = BlockArmadaWorldLayer.Create(board, "BA_BoardShow", SortingOrder);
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
        lightsAt = float.NegativeInfinity;
        HintPiece = null;
        sparks.Clear();
    }

    private void HandleLinesCleared(LineClearResult result)
    {
        int streak = ScoreManager.instance != null ? ScoreManager.instance.BlockArmadaRules.Streak : 1;
        if (result.LinesCleared <= 0 || (result.LinesCleared < 2 && streak < 2)) return;
        lightsAt = now + BlockArmadaClearRules.FirstPopMs;
        strength = Mathf.Min(3, result.LinesCleared + streak - 2);
    }

    private void Update()
    {
        now += Mathf.Min(Time.deltaTime, 0.05f) * 1000f;
        if (layer == null) return;
        ThinkOfAMove();

        float lights = now - lightsAt, front = ThemeManager.instance != null ? ThemeManager.instance.SweepFront : -1f;
        bool lit = lights >= 0f && lights <= BlockArmadaBoardArt.LightsLife(strength);
        if (front >= 0f) AddSparks(front);
        sparks.RemoveAll(s => now - s.at >= SparkMs);
        if (!lit && front < 0f && HintPiece == null && sparks.Count == 0)
        {
            layer.Wipe();
            return;
        }

        layer.Begin();
        if (lit) BlockArmadaBoardArt.Lights(layer, board.Columns, board.Rows, strength, lights);
        if (front >= 0f) DrawFront(front);
        if (HintPiece != null && !HeldOverAPlace()) DrawHint();
        foreach (Spark s in sparks) BlockArmadaPixelArt.Twinkle(layer, s.p.x, s.p.y, now - s.at, SparkMs);
        layer.End();
    }

    // ---- the front of the sweep ----

    private void DrawFront(float front)
    {
        for (int row = 0; row < board.Rows; row++)
            for (int col = 0; col < board.Columns; col++)
            {
                float behind = front - (row + col);
                if (behind < 0f || behind > 1.2f || !board.IsOccupied(new Vector2Int(col, board.Rows - 1 - row))) continue;
                layer.Fill(col * BlockArmadaPixelLayer.Cell + 1f, row * BlockArmadaPixelLayer.Cell + 1f, 19f, 19f,
                    BlockArmadaPixelArt.Fade(BlockArmadaPixelArt.White, .8f * (1f - behind / 1.2f)));
            }
    }

    private void AddSparks(float front)
    {
        if (now - sparkAt < 60f) return;
        sparkAt = now;
        for (int i = 0; i < 2; i++)
        {
            int row = Random.Range(0, board.Rows), col = Mathf.Clamp(Mathf.RoundToInt(front) - row, 0, board.Columns - 1);
            sparks.Add(new Spark
            {
                p = new Vector2(col * BlockArmadaPixelLayer.Cell + 4f + Random.value * 12f, row * BlockArmadaPixelLayer.Cell + 4f + Random.value * 12f),
                at = now
            });
        }
    }

    // ---- the hint ----

    private bool HeldOverAPlace()
    {
        foreach (Shape shape in tray.GetAvailableShapes())
            if (shape.TryGetComponent(out ShapeDragHandler handler) && handler.IsOverPlace) return true;
        return false;
    }

    // While the pirates aim at us, or on our last heart: the best place for any of the tray's pieces, looked for a few times a second.
    private void ThinkOfAMove()
    {
        BlockArmadaBattleRun run = BlockArmadaBattleRun.Current;
        bool low = run != null && !run.Over && (run.InDanger || run.Aiming);
        if (!low || tray == null || placer == null)
        {
            HintPiece = null;
            return;
        }
        if (now - hintAt < HintEveryMs) return;
        hintAt = now;
        HintPiece = null;

        int w = board.Columns, h = board.Rows, best = -1;
        var taken = new bool[w, h];
        var piece = new bool[w, h];
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++) taken[x, y] = board.IsOccupied(new Vector2Int(x, y));

        foreach (Shape shape in tray.GetAvailableShapes())
        {
            Vector2Int[] cells = shape.GetCells(board.cellSize);
            if (cells == null || cells.Length == 0) continue;
            for (int x = 0; x < w; x++)
                for (int y = 0; y < h; y++)
                {
                    var at = new Vector2Int(x, y);
                    if (!placer.CanPlaceShape(shape, at)) continue;
                    System.Array.Clear(piece, 0, piece.Length);
                    foreach (Vector2Int c in cells) piece[x + c.x, y + c.y] = true;
                    int value = BlockArmadaHintRules.Value(taken, piece);
                    if (value <= best) continue;
                    best = value;
                    HintPiece = shape;
                    hintCells = cells;
                    hintAtCell = at;
                }
        }
    }

    private void DrawHint()
    {
        foreach (Vector2Int c in hintCells)
        {
            Vector2Int at = hintAtCell + c;
            BlockArmadaBoardArt.Hint(layer, at.x, board.Rows - 1 - at.y, InHint(c + Vector2Int.up), InHint(c + Vector2Int.down),
                InHint(c + Vector2Int.left), InHint(c + Vector2Int.right), now);
        }
    }

    private bool InHint(Vector2Int cell) => System.Array.IndexOf(hintCells, cell) >= 0;
}
