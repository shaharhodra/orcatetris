using System.Collections.Generic;
using UnityEngine;

// The gems turning to stone when a Pirate mode run ends, row by row from the lowest up, each with
// a white flash, as in the HTML game. They lie over the board's blocks until Clear.
public class BlockArmadaStones : MonoBehaviour
{
    private const int Above = 15;                          // over a block's own signs, under the save box
    private const float FirstMs = 250f, RowMs = 70f, ColumnMs = 16f, FlashMs = 90f, FlashAlpha = .8f;

    private struct Stone { public SpriteRenderer stone, flash; public float at; }

    private readonly List<Stone> stones = new List<Stone>();
    private float played;                                  // ms

    public static BlockArmadaStones Turn(GridBoard board, Sprite sprite)
    {
        if (board == null || sprite == null) return null;
        var all = new GameObject("BA_Stones").AddComponent<BlockArmadaStones>();
        all.transform.SetParent(board.transform, false);
        for (int x = 0; x < board.Columns; x++)
            for (int y = 0; y < board.Rows; y++)
            {
                var cell = new Vector2Int(x, y);
                GameObject block = board.IsOccupied(cell) ? board.GetPlacedBlock(cell) : null;
                SpriteRenderer look = block != null ? block.GetComponentInChildren<SpriteRenderer>() : null;
                if (look == null || look.sprite == null) continue;
                all.stones.Add(new Stone
                {
                    stone = all.Cover(board, cell, look, sprite, Above),
                    flash = all.Cover(board, cell, look, BlockArmadaStage.Silhouette(sprite), Above + 1),
                    at = FirstMs + y * RowMs + x * ColumnMs
                });
            }
        return all;
    }

    private SpriteRenderer Cover(GridBoard board, Vector2Int cell, SpriteRenderer look, Sprite sprite, int above)
    {
        var cover = new GameObject("Stone").AddComponent<SpriteRenderer>();
        cover.sprite = sprite;
        cover.sortingLayerID = look.sortingLayerID;
        cover.sortingOrder = look.sortingOrder + above;
        // A gem is 19 px in a cell of 22.
        float size = board.cellSize * 19f / BlockArmadaPixelLayer.Cell / Mathf.Max(.0001f, sprite.bounds.size.x);
        Vector3 at = board.GridToWorld(cell);
        cover.transform.position = new Vector3(at.x, at.y, look.transform.position.z);
        cover.transform.localScale = new Vector3(size, size, 1f);
        cover.transform.SetParent(transform, true);
        cover.enabled = false;
        return cover;
    }

    private void Update()
    {
        played += Mathf.Min(Time.unscaledDeltaTime, .05f) * 1000f;
        foreach (Stone s in stones)
        {
            float age = played - s.at;
            s.stone.enabled = age >= 0f;
            s.flash.enabled = age >= 0f && age < FlashMs;
            if (s.flash.enabled) s.flash.color = new Color(1f, 1f, 1f, FlashAlpha * (1f - age / FlashMs));
        }
    }

    public void Clear() => Destroy(gameObject);
}
