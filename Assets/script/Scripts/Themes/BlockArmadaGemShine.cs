using System.Collections.Generic;
using UnityEngine;

// The shine that rolls across the gems on the board as a diagonal wave, as in the HTML game:
// 16 frames of 90 ms, then the gem rests until 44 frames have passed. The frames come with the
// art pack (board/gems); the first is the gem as the themes use it, so only the picture on
// placed blocks changes, never their theme or colour. Built by BlockArmadaHud.
public class BlockArmadaGemShine : MonoBehaviour
{
    private const int Frames = 16, Cycle = 44;
    private const float FrameTime = 0.09f, PxPerFrame = 16f;

    private GridBoard board;
    private int shownTick = -1;

    // Every frame of every gem, to the gem it belongs to (its place in BlockArmadaDecor.gemShine).
    private static Dictionary<Sprite, int> gemOf;

    private static bool Ready()
    {
        if (gemOf != null) return gemOf.Count > 0;
        gemOf = new Dictionary<Sprite, int>();
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        if (decor == null || decor.gemShine == null) return false;
        for (int i = 0; i < decor.gemShine.Length; i++)
            if (decor.gemShine[i] != null) gemOf[decor.gemShine[i]] = i / Frames;
        return gemOf.Count > 0;
    }

    // Light, middle and dark of each gem, in the order of BlockArmadaDecor.gemShine.
    private static readonly Color32[][] Ramps =
    {
        Ramp(0xffd6d9, 0xff5b6b, 0xc41c34),   // red
        Ramp(0xd8fbff, 0x3fe0f5, 0x0e8fb0),   // cyan
        Ramp(0xfff4c2, 0xffcf33, 0xd98a00),   // yellow
        Ramp(0xf0dcff, 0xb25bff, 0x6b1fc4),   // purple
        Ramp(0xdbffe3, 0x3fe36a, 0x139140),   // green
        Ramp(0xf6eed5, 0xf6ce5b, 0x7f240f),   // Golden Sea
        Ramp(0xefc7c8, 0xea5975, 0x741650),   // Coral Reef
        Ramp(0xc1ecc1, 0x56e576, 0x187058),   // Emerald Bay
        Ramp(0xeec9e8, 0xce5ee5, 0x4a1971),   // Amethyst Deep
        Ramp(0xedf7f4, 0x85dbdd, 0x25506e),   // Ice Waters
    };

    private static Color32[] Ramp(int light, int middle, int dark) =>
        new[] { BlockArmadaPixelArt.Hex(light), BlockArmadaPixelArt.Hex(middle), BlockArmadaPixelArt.Hex(dark) };

    /// <summary>The three colours of a gem picture (cyan for anything else), for the shards it bursts into.</summary>
    public static Color32[] RampOf(Sprite sprite) =>
        sprite != null && Ready() && gemOf.TryGetValue(sprite, out int gem) && gem < Ramps.Length ? Ramps[gem] : Ramps[1];

    private void Start() => board = FindFirstObjectByType<GridBoard>();

    private void LateUpdate()
    {
        int tick = Mathf.FloorToInt(Time.time / FrameTime);
        if (tick == shownTick || board == null || !Ready()) return;
        shownTick = tick;

        Sprite[] frames = BlockArmadaDecor.Load().gemShine;
        for (int x = 0; x < board.Columns; x++)
            for (int y = 0; y < board.Rows; y++)
            {
                GameObject block = board.GetPlacedBlock(new Vector2Int(x, y));
                if (block == null || !block.TryGetComponent(out SpriteRenderer sr) || sr.sprite == null) continue;
                if (!gemOf.TryGetValue(sr.sprite, out int gem)) continue;
                float along = (x + board.Rows - 1 - y) * BlockArmadaPixelLayer.Cell / PxPerFrame;
                int f = (int)Mathf.Repeat(Mathf.Floor(tick - along), Cycle);
                Sprite want = frames[gem * Frames + Mathf.Min(f, Frames - 1)];
                if (want != null && sr.sprite != want) sr.sprite = want;
            }
    }
}
