using System.Collections.Generic;
using UnityEngine;

// The same sheet of coloured pixels as BlockArmadaPixelLayer, but among the game's sprites instead
// of on the HUD, for what has to lie under or between the blocks. (0, 0) is the board's top left
// cell corner and a cell is 22 game pixels; it may be painted on outside the board too.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class BlockArmadaWorldLayer : MonoBehaviour, IBlockArmadaCanvas
{
    private const int MaxRects = 16000;      // 64000 vertices, what a 16-bit mesh holds

    private static Material shared;

    private readonly List<Vector3> corners = new List<Vector3>(1024);
    private readonly List<Color32> colors = new List<Color32>(1024);
    private readonly List<int> triangles = new List<int>(1536);
    private GridBoard board;
    private Mesh mesh;

    /// <summary>A layer over the board, drawn at this sprite sorting order.</summary>
    public static BlockArmadaWorldLayer Create(GridBoard board, string name, int sortingOrder)
    {
        var layer = new GameObject(name).AddComponent<BlockArmadaWorldLayer>();
        layer.board = board;
        layer.mesh = new Mesh { name = name };
        layer.mesh.MarkDynamic();
        layer.GetComponent<MeshFilter>().sharedMesh = layer.mesh;
        if (shared == null) shared = new Material(Shader.Find("Sprites/Default"));
        var show = layer.GetComponent<MeshRenderer>();
        show.sharedMaterial = shared;
        show.sortingOrder = sortingOrder;
        show.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        show.receiveShadows = false;
        return layer;
    }

    private void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
    }

    public void Begin()
    {
        corners.Clear();
        colors.Clear();
        triangles.Clear();
        if (board == null) return;
        float px = board.cellSize / BlockArmadaPixelLayer.Cell;
        transform.position = board.GridToWorld(new Vector2Int(0, board.Rows - 1)) + new Vector3(-board.cellSize, board.cellSize, 0f) * 0.5f;
        transform.localScale = new Vector3(px, px, 1f);
    }

    public void Fill(float x, float y, float w, float h, Color32 color)
    {
        int v = corners.Count;
        if (w <= 0f || h <= 0f || color.a == 0 || v >= MaxRects * 4) return;
        corners.Add(new Vector3(x, -y - h));
        corners.Add(new Vector3(x, -y));
        corners.Add(new Vector3(x + w, -y));
        corners.Add(new Vector3(x + w, -y - h));
        for (int i = 0; i < 4; i++) colors.Add(color);
        triangles.Add(v); triangles.Add(v + 1); triangles.Add(v + 2);
        triangles.Add(v + 2); triangles.Add(v + 3); triangles.Add(v);
    }

    public void End()
    {
        mesh.Clear();
        if (corners.Count == 0) return;
        mesh.SetVertices(corners);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);     // works out the bounds too
    }

    /// <summary>Wipes the layer, if anything is on it.</summary>
    public void Wipe()
    {
        if (corners.Count == 0) return;
        Begin();
        End();
    }
}
