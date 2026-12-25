using UnityEngine;

[System.Serializable]
public class ShapeOffset
{
    public Vector2Int[] cells;
}

public class Shape : MonoBehaviour
{
    public ShapeOffset shapeData;

    // Set at runtime by ShapeTrayManager when this instance was dealt as part of a
    // gift combo, so GridPlacer can give it the "impressive placement" feedback
    // unconditionally instead of relying on the tight-fit heuristic. Never set on
    // the prefab asset itself, so every fresh instance starts false.
    [System.NonSerialized] public bool IsGiftShape;

    // Dealt by a level's fixed tray (ShapeWaves), whose prefabs are found another way.
    [System.NonSerialized] public bool FromWave;

    // Which of a theme's blockSpriteVariants this shape's blocks use (one colour per piece).
    // Picked once per instance, the first time a block asks.
    [System.NonSerialized] private int colorVariant = -1;
    public int ColorVariant
    {
        get
        {
            if (colorVariant < 0)
                colorVariant = Random.Range(0, 1000);
            return colorVariant;
        }
    }

    private void Reset()
    {
        EnsureRigidbody2D();
    }

    private void Awake()
    {
        EnsureRigidbody2D();
    }

    private void OnValidate()
    {
        EnsureRigidbody2D();
    }

    private void EnsureRigidbody2D()
    {
        var rb = GetComponent<Rigidbody2D>();
        if (rb == null)
            rb = gameObject.AddComponent<Rigidbody2D>();

        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
    }

    public Vector2Int[] GetCells(float cellSize)
    {
        // קודם כל ננסה להשתמש בנתונים הידניים מה-inspector אם הוגדרו.
        if (shapeData != null && shapeData.cells != null && shapeData.cells.Length > 0)
        {
            return shapeData.cells;
        }

        int childCount = transform.childCount;
        if (childCount > 0)
        {
            var result = new System.Collections.Generic.List<Vector2Int>(childCount);
            for (int i = 0; i < childCount; i++)
            {
                var child = transform.GetChild(i);
                if (child.GetComponent<Collider2D>() == null)
                    continue;

                Vector3 lp = child.localPosition;
                int x = Mathf.RoundToInt(lp.x / cellSize);
                int y = Mathf.RoundToInt(lp.y / cellSize);
                var cell = new Vector2Int(x, y);
                if (!result.Contains(cell))
                    result.Add(cell);
            }

            if (result.Count > 0)
                return result.ToArray();
        }

        // אם אין ילדים רלוונטיים וגם אין נתוני shapeData – מחזירים מערך ריק.
        return System.Array.Empty<Vector2Int>();
    }

    [Header("Gizmo Settings")]
    [SerializeField] private Color gizmoColor = Color.yellow;
    [SerializeField] private float gizmoCellSize = 1f;

    private void OnDrawGizmosSelected()
    {
        var cells = GetCells(gizmoCellSize);
        if (cells == null || cells.Length == 0)
            return;

        Gizmos.color = gizmoColor;

        // מצייר ריבוע קטן לכל תא של הצורה, ביחס לפיבוט של האובייקט
        Gizmos.matrix = transform.localToWorldMatrix;

        foreach (var cell in cells)
        {
            Vector3 center = new Vector3(
                (cell.x + 0.5f) * gizmoCellSize,
                (cell.y + 0.5f) * gizmoCellSize,
                0f
            );

            Gizmos.DrawWireCube(center, Vector3.one * gizmoCellSize * 0.9f);
        }
    }
}
