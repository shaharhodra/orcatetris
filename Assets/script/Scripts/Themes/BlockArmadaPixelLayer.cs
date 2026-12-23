using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Something Block Armada's code-drawn effects can paint on, in game pixels, y down.</summary>
public interface IBlockArmadaCanvas
{
    void Fill(float x, float y, float w, float h, Color32 color);
}

// A sheet of coloured pixels drawn as one UI mesh. The HTML game draws its foam, beams, bursts
// and big words with small rectangles on a canvas; this takes the same rectangles, in the same
// game pixels (y down from the top left), so those effects can be drawn the same way.
// Between Begin and End, Fill adds rectangles; the picture stays until the next Begin.
[RequireComponent(typeof(CanvasRenderer))]
public class BlockArmadaPixelLayer : MaskableGraphic, IBlockArmadaCanvas
{
    // A UI mesh holds up to 65000 vertices, four to a rectangle.
    private const int MaxRects = 16000;

    private struct Block { public float x, y, w, h; public Color32 color; }
    private readonly List<Block> blocks = new List<Block>(1024);
    private Vector2 gameSize = new Vector2(195f, 422f);

    /// <summary>A layer under the given parent that fills it, gameSize game pixels across.</summary>
    public static BlockArmadaPixelLayer Create(Transform parent, string name, Vector2 gameSize)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var layer = go.AddComponent<BlockArmadaPixelLayer>();
        layer.raycastTarget = false;
        layer.gameSize = gameSize;
        RectTransform rt = layer.rectTransform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return layer;
    }

    /// <summary>Redraws apart from the rest of its canvas, for a layer that changes all the time.</summary>
    public BlockArmadaPixelLayer OnItsOwn()
    {
        gameObject.AddComponent<Canvas>();
        return this;
    }

    /// <summary>How many game pixels the layer is across.</summary>
    public Vector2 GameSize { get => gameSize; set => gameSize = value; }

    public void Begin() => blocks.Clear();

    public void Fill(float x, float y, float w, float h, Color32 color)
    {
        if (w <= 0f || h <= 0f || color.a == 0 || blocks.Count >= MaxRects) return;
        blocks.Add(new Block { x = x, y = y, w = w, h = h, color = color });
    }

    public void End() => SetVerticesDirty();

    /// <summary>Wipes the layer, if anything is on it.</summary>
    public void Wipe()
    {
        if (blocks.Count == 0) return;
        blocks.Clear();
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        float ux = r.width / gameSize.x, uy = r.height / gameSize.y;
        var uv = new Vector4(0.5f, 0.5f, 0f, 0f);
        int v = 0;
        foreach (Block b in blocks)
        {
            float x0 = r.xMin + b.x * ux, x1 = x0 + b.w * ux;
            float y1 = r.yMax - b.y * uy, y0 = y1 - b.h * uy;
            Color32 c = b.color;
            vh.AddVert(new Vector3(x0, y0), c, uv);
            vh.AddVert(new Vector3(x0, y1), c, uv);
            vh.AddVert(new Vector3(x1, y1), c, uv);
            vh.AddVert(new Vector3(x1, y0), c, uv);
            vh.AddTriangle(v, v + 1, v + 2);
            vh.AddTriangle(v + 2, v + 3, v);
            v += 4;
        }
    }

    /// <summary>A place on the same canvas, in this layer's game pixels.</summary>
    public Vector2 ToGame(Vector3 world)
    {
        Rect r = rectTransform.rect;
        Vector3 p = rectTransform.InverseTransformPoint(world);
        return r.width <= 0f || r.height <= 0f ? Vector2.zero
            : new Vector2((p.x - r.xMin) / r.width * gameSize.x, (r.yMax - p.y) / r.height * gameSize.y);
    }

    // ---- lying over the board ----

    /// <summary>Game pixels per board cell.</summary>
    public const float Cell = 22f;

    /// <summary>
    /// Lays the layer exactly over the board, whatever canvas it is on: (0, 0) is the board's top
    /// left corner and a cell is 22 game pixels. The layer's parent is the canvas root.
    /// </summary>
    public void LieOverBoard(GridBoard board)
    {
        var root = rectTransform.parent as RectTransform;
        Canvas on = canvas != null ? canvas.rootCanvas : null;
        Camera cam = Camera.main;
        if (board == null || root == null || on == null || cam == null) return;
        Camera uiCam = on.renderMode == RenderMode.ScreenSpaceOverlay ? null : on.worldCamera;

        Vector3 a = board.GridToWorld(new Vector2Int(0, board.Rows - 1));
        Vector3 b = board.GridToWorld(new Vector2Int(board.Columns - 1, 0));
        Vector3 half = new Vector3(board.cellSize, -board.cellSize, 0f) * 0.5f;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, cam.WorldToScreenPoint(a - half), uiCam, out Vector2 topLeft) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(root, cam.WorldToScreenPoint(b + half), uiCam, out Vector2 bottomRight))
            return;

        gameSize = new Vector2(board.Columns * Cell, board.Rows * Cell);
        RectTransform rt = rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = topLeft - root.rect.center;
        rt.sizeDelta = new Vector2(bottomRight.x - topLeft.x, topLeft.y - bottomRight.y);
    }
}
