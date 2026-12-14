using System.Collections.Generic;
using UnityEngine;

// Marks one block of a piece as a Block Armada special tile and draws it: an animated
// special sprite on top of the gem, moving with the block from the tray to the board.
// Only ever added in Classic with the special tiles switch on (see Deal).
public class BlockArmadaSpecialBlock : MonoBehaviour
{
    public BlockArmadaSpecial Type { get; private set; }

    private SpriteRenderer overlay;
    private SpriteRenderer block;
    private Sprite[] frames;
    private float frameTime = 0.11f;

    // Trays dealt in this Classic run, counting from 1; reset when a run starts over.
    private static int traysDealt;

    public static void ResetRun() => traysDealt = 0;

    // Editor-only test aid (Tools > Block Armada > Features > Specials On Every Tray).
    public const string TestEveryTrayPref = "ba_test_specials_every_tray";
#if UNITY_EDITOR
    private static bool TestEveryTray => PlayerPrefs.GetInt(TestEveryTrayPref, 0) == 1;
#else
    private const bool TestEveryTray = false;
#endif

    /// <summary>Called once per fresh Classic tray: maybe makes one block of one piece special.</summary>
    public static void Deal(IList<Shape> tray)
    {
        if (!BlockArmadaFeatures.SpecialTiles || tray == null || tray.Count == 0) return;
        traysDealt++;
        if (!BlockArmadaSpecialRules.ShouldDeal(traysDealt, Random.value) && !TestEveryTray) return;

        Shape shape = tray[Random.Range(0, tray.Count)];
        if (shape == null) return;
        var blocks = new List<Transform>();
        foreach (Transform child in shape.transform)
            if (child.GetComponent<Collider2D>() != null && child.GetComponent<SpriteRenderer>() != null)
                blocks.Add(child);
        if (blocks.Count == 0) return;

        Make(blocks[Random.Range(0, blocks.Count)].gameObject, BlockArmadaSpecialRules.Pick(Random.value, BlockArmadaFeatures.Timer));
    }

    public static BlockArmadaSpecialBlock Make(GameObject blockObject, BlockArmadaSpecial type)
    {
        var special = blockObject.GetComponent<BlockArmadaSpecialBlock>();
        if (special == null) special = blockObject.AddComponent<BlockArmadaSpecialBlock>();
        special.Set(type);
        return special;
    }

    /// <summary>The special a board block carries, or None.</summary>
    public static BlockArmadaSpecial Of(GameObject blockObject)
    {
        if (blockObject == null) return BlockArmadaSpecial.None;
        var special = blockObject.GetComponent<BlockArmadaSpecialBlock>();
        return special != null ? special.Type : BlockArmadaSpecial.None;
    }

    private void Set(BlockArmadaSpecial type)
    {
        Type = type;
        block = GetComponent<SpriteRenderer>();
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        frames = decor != null ? decor.SpecialFrames(type) : null;
        if (decor != null) frameTime = decor.frameTime;
        if (frames == null || frames.Length == 0 || block == null) return;

        if (overlay == null)
        {
            var go = new GameObject("BA_Special");
            go.transform.SetParent(transform, false);
            overlay = go.AddComponent<SpriteRenderer>();
        }
        overlay.sprite = frames[0];
        FitToBlock();
        LateUpdate();
    }

    // The special covers the gem exactly, whatever size the block sprite was imported at.
    private void FitToBlock()
    {
        if (overlay == null || block == null || block.sprite == null || overlay.sprite == null) return;
        Vector2 want = block.sprite.bounds.size, have = overlay.sprite.bounds.size;
        overlay.transform.localPosition = (Vector3)(Vector2)block.sprite.bounds.center - (Vector3)(Vector2)overlay.sprite.bounds.center;
        overlay.transform.localScale = new Vector3(want.x / have.x, want.y / have.y, 1f);
    }

    private void LateUpdate()
    {
        if (overlay == null || block == null || frames == null) return;
        // Keep above the gem: the block's sorting order changes between tray, drag and board.
        overlay.sortingLayerID = block.sortingLayerID;
        overlay.sortingOrder = block.sortingOrder + 1;
        overlay.color = block.color;
        overlay.enabled = block.enabled;
        overlay.sprite = frames[(int)(Time.time / frameTime) % frames.Length];
    }
}
