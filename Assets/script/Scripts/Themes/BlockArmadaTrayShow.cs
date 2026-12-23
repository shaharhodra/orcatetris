using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

// The tray in Pirate mode, as in the HTML game: each piece pops in, sways a pixel over its shadow
// with a soft light behind it, and one that fits nowhere on the board goes dim. Over the piece of
// the hint an arrow bounces. Built by BlockArmadaHud.
public class BlockArmadaTrayShow : MonoBehaviour
{
    private const int SortingOrder = 19;                   // right under the tray's pieces
    private const float FitEveryMs = 150f, PopInMs = 320f, DimAlpha = .4f;

    private class Piece
    {
        public Shape shape;
        public ShapeDragHandler handler;
        public ThemeBlock[] tiles;
        public Vector3 scale;
        public float born;
        public int slot;
        public bool fits = true, dim, moved;
    }

    private readonly List<Piece> pieces = new List<Piece>();
    private readonly List<Vector2> corners = new List<Vector2>();
    private GridBoard board;
    private ShapeTrayManager tray;
    private BlockArmadaWorldLayer layer;
    private float now, fitAt = float.NegativeInfinity;     // ms

    private void Start()
    {
        board = FindFirstObjectByType<GridBoard>();
        tray = FindFirstObjectByType<ShapeTrayManager>();
        if (board != null) layer = BlockArmadaWorldLayer.Create(board, "BA_TrayShow", SortingOrder);
    }

    private void OnDestroy()
    {
        if (layer != null) Destroy(layer.gameObject);
    }

    // After the pieces have been moved and coloured for this frame.
    private void LateUpdate()
    {
        now += Mathf.Min(Time.deltaTime, 0.05f) * 1000f;
        if (layer == null || tray == null) return;
        Meet();

        bool lookAgain = now - fitAt >= FitEveryMs;
        if (lookAgain) fitAt = now;
        Shape hinted = BlockArmadaBoardShow.Current != null ? BlockArmadaBoardShow.Current.HintPiece : null;
        bool anyHeld = pieces.Exists(p => p.handler.IsHeld);

        layer.Begin();
        foreach (Piece p in pieces)
        {
            if (lookAgain) p.fits = tray.HasPlace(p.shape);
            Dim(p);
            if (!Still(p)) continue;

            float age = now - p.born;
            Sway(p, age);
            if (age < PopInMs) continue;
            if (p.fits) DrawLight(p);
            if (p.shape == hinted && !anyHeld) DrawArrow(p);
        }
        layer.End();
    }

    // Keeps the list to the pieces now in the tray.
    private void Meet()
    {
        pieces.RemoveAll(p => p.shape == null || p.handler == null);
        int slot = 0;
        foreach (Shape shape in tray.GetAvailableShapes())
        {
            slot++;
            if (pieces.Exists(p => p.shape == shape) || !shape.TryGetComponent(out ShapeDragHandler handler)) continue;
            var piece = new Piece
            {
                shape = shape, handler = handler, slot = slot, born = now, scale = shape.transform.localScale,
                tiles = shape.GetComponentsInChildren<ThemeBlock>()
            };
            pieces.Add(piece);
            if (handler.IsResting) KeepOnScreen(piece);
        }
    }

    // A long piece in an outer slot moves in, so that none of it hangs off the screen.
    private void KeepOnScreen(Piece p)
    {
        Camera cam = Camera.main;
        float size = Tiles(p);
        if (cam == null || corners.Count == 0) return;
        const float margin = 3f;
        float depth = Mathf.Abs(cam.transform.position.z - board.transform.position.z);
        float min = BlockArmadaLayout.WorldToBoard(board, cam.ViewportToWorldPoint(new Vector3(0f, .5f, depth))).x + margin;
        float max = BlockArmadaLayout.WorldToBoard(board, cam.ViewportToWorldPoint(new Vector3(1f, .5f, depth))).x - margin;
        float left = float.MaxValue, right = float.MinValue;
        foreach (Vector2 c in corners)
        {
            left = Mathf.Min(left, c.x);
            right = Mathf.Max(right, c.x + size);
        }
        float shift = left < min ? min - left : right > max ? max - right : 0f;
        if (shift != 0f) p.handler.ShiftHome(shift * board.cellSize / BlockArmadaPixelLayer.Cell);
    }

    // In its slot, and nothing else is moving it (a piece in the save box is left alone).
    private static bool Still(Piece p) =>
        p.handler.IsResting && !DOTween.IsTweening(p.shape.transform) &&
        !(BlockArmadaHold.Current != null && BlockArmadaHold.Current.Held == p.shape);

    private void Sway(Piece p, float age)
    {
        if (age < PopInMs || !p.moved)
        {
            p.moved = age >= PopInMs;
            p.shape.transform.localScale = p.scale * (p.moved ? 1f : PopIn(age / PopInMs));
        }
        float px = board.cellSize / BlockArmadaPixelLayer.Cell;
        p.shape.transform.position = p.handler.Home + Vector3.down * (Mathf.Round(Mathf.Sin(now / 620f + p.slot * 2.1f)) * px);
    }

    // Grows a little too large and settles.
    private static float PopIn(float t)
    {
        const float back = 1.70158f;
        t = Mathf.Clamp01(t) - 1f;
        return 1f + (back + 1f) * t * t * t + back * t * t;
    }

    private static void Dim(Piece p)
    {
        bool dim = !p.fits && !p.handler.IsHeld;
        if (!dim && !p.dim) return;
        p.dim = dim;
        float alpha = dim ? DimAlpha : 1f;
        foreach (SpriteRenderer sr in p.shape.GetComponentsInChildren<SpriteRenderer>())
        {
            Color c = sr.color;
            if (Mathf.Approximately(c.a, alpha)) continue;
            c.a = alpha;
            sr.color = c;
        }
    }

    // The top left corners of the piece's tiles, in game px, and how large a tile is.
    private float Tiles(Piece p)
    {
        corners.Clear();
        float cell = BlockArmadaPixelLayer.Cell * Mathf.Abs(p.shape.transform.lossyScale.x), size = cell - 1f;
        foreach (ThemeBlock tile in p.tiles)
        {
            if (tile == null) continue;
            Vector2 c = BlockArmadaLayout.WorldToBoard(board, tile.transform.position);
            corners.Add(new Vector2(c.x - size * .5f, c.y - size * .5f));
        }
        return size;
    }

    private void DrawLight(Piece p)
    {
        float size = Tiles(p), pulse = .5f + .5f * Mathf.Sin(now / 380f + p.slot * 2f);
        foreach (Vector2 c in corners) BlockArmadaBoardArt.TrayShadow(layer, c.x, c.y, size);
        for (int ring = 0; ring < 3; ring++)
            foreach (Vector2 c in corners) BlockArmadaBoardArt.TrayHalo(layer, c.x, c.y, size, ring, pulse);
    }

    private void DrawArrow(Piece p)
    {
        float size = Tiles(p);
        if (corners.Count == 0) return;
        float left = float.MaxValue, right = float.MinValue, top = float.MaxValue;
        foreach (Vector2 c in corners)
        {
            left = Mathf.Min(left, c.x);
            right = Mathf.Max(right, c.x + size);
            top = Mathf.Min(top, c.y);
        }
        BlockArmadaBoardArt.HintArrow(layer, Mathf.Round((left + right) * .5f), Mathf.Round(top) - 9f + Mathf.FloorToInt(now / 200f) % 2);
    }
}
