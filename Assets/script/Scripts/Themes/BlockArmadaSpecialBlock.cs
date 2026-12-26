using DG.Tweening;
using System.Collections.Generic;
using UnityEngine;

// Marks one block of a piece as a Block Armada special tile and draws it: an animated
// special sprite on top of the gem, moving with the block from the tray to the board.
// Only ever added in Classic (see Deal).
public class BlockArmadaSpecialBlock : MonoBehaviour
{
    public BlockArmadaSpecial Type { get; private set; }

    private SpriteRenderer overlay;
    private SpriteRenderer block;
    private Sprite[] frames;
    private float frameTime = 0.11f;

    // Trays dealt in this Classic run, counting from 1; reset when a run starts over.
    private static int traysDealt;

    public static void ResetRun()
    {
        traysDealt = 0;
        chestDealt = false;
        letterDealt = false;
    }

    // ---- a game left in the middle (SavedGameKeeper) ----

    public static void SaveRun(SavedPirateGame game)
    {
        game.traysDealt = traysDealt;
        game.chestDealt = chestDealt;
        game.letterDealt = letterDealt;
    }

    public static void RestoreRun(SavedPirateGame game)
    {
        traysDealt = game.traysDealt;
        chestDealt = game.chestDealt;
        letterDealt = game.letterDealt;
    }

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
        bool specials = BlockArmadaFeatures.SpecialTiles, chests = BlockArmadaFeatures.ChestHold, orca = BlockArmadaFeatures.Orca;
        if (!specials && !chests && !orca || tray == null || tray.Count == 0) return;
        traysDealt++;

        BlockArmadaSpecial type = BlockArmadaSpecial.None;
        bool chestAllowed = chests && BlockArmadaHold.Current != null && !BlockArmadaHold.Current.IsOpen && !ChestInPlay(tray);
        if (!TestEveryTray) chestAllowed &= BlockArmadaTutorial.MayDealChest();   // new things come a few at a time
        int chestTray = TestEveryTray ? 1 : BlockArmadaHoldRules.ForceChestTray;

        // The ORCA letters come first, unless this tray must bring the first chest.
        BlockArmadaOrca caller = BlockArmadaOrca.Current;
        if (orca && caller != null && (TestEveryTray || BlockArmadaTutorial.MayDealLetter(caller.Collected)))
        {
            bool chestForced = chestAllowed && !chestDealt && traysDealt >= chestTray;
            if (BlockArmadaOrcaRules.DealLetter(traysDealt, TestEveryTray ? 0.0 : Random.value, caller.Used, caller.Ready,
                    caller.Collected, LettersInPlay(tray), letterDealt, chestForced,
                    TestEveryTray ? 1 : BlockArmadaOrcaRules.FirstLetterTray))
            {
                type = BlockArmadaOrcaRules.Letter(caller.Collected);
                letterDealt = true;
            }
        }

        if (type == BlockArmadaSpecial.None && chests)
        {
            type = BlockArmadaHoldRules.Deal(traysDealt, TestEveryTray ? 0.0 : Random.value, Random.value,
                specials, BlockArmadaFeatures.Battle, chestAllowed, chestDealt, chestTray);
            if (!TestEveryTray && specials) type = BlockArmadaTutorial.Settle(type, chestAllowed);
            if (type == BlockArmadaSpecial.Chest) chestDealt = true;
        }
        else if (type == BlockArmadaSpecial.None && specials)
        {
            if (!BlockArmadaSpecialRules.ShouldDeal(traysDealt, Random.value) && !TestEveryTray) return;
            type = BlockArmadaSpecialRules.Pick(Random.value, BlockArmadaFeatures.Battle);
        }
        if (type == BlockArmadaSpecial.None) return;

        Shape shape = tray[Random.Range(0, tray.Count)];
        if (shape == null) return;
        var blocks = new List<Transform>();
        foreach (Transform child in shape.transform)
            if (child.GetComponent<Collider2D>() != null && child.GetComponent<SpriteRenderer>() != null)
                blocks.Add(child);
        if (blocks.Count == 0) return;

        Make(blocks[Random.Range(0, blocks.Count)].gameObject, type);
        BlockArmadaTutorial.Teach(type);
    }

    // Whether a chest has been dealt in this run: the first one is sure to come by the 7th tray.
    private static bool chestDealt;

    // Whether an ORCA letter has been dealt in this run: the first one is sure to come by the 10th tray.
    private static bool letterDealt;

    // ORCA letters still in the tray or on the board: only one at a time.
    private static int LettersInPlay(IList<Shape> tray)
    {
        int n = 0;
        foreach (Shape s in tray)
            if (s != null)
                foreach (BlockArmadaSpecialBlock b in s.GetComponentsInChildren<BlockArmadaSpecialBlock>())
                    if (BlockArmadaOrcaRules.IsLetter(b.Type)) n++;
        GridBoard board = FindFirstObjectByType<GridBoard>();
        if (board != null)
            for (int x = 0; x < board.Columns; x++)
                for (int y = 0; y < board.Rows; y++)
                    if (BlockArmadaOrcaRules.IsLetter(Of(board.GetPlacedBlock(new Vector2Int(x, y))))) n++;
        return n;
    }

    // A chest still in the tray or on the board: only one at a time.
    private static bool ChestInPlay(IList<Shape> tray)
    {
        foreach (Shape s in tray)
            if (s != null)
                foreach (BlockArmadaSpecialBlock b in s.GetComponentsInChildren<BlockArmadaSpecialBlock>())
                    if (b.Type == BlockArmadaSpecial.Chest) return true;
        GridBoard board = FindFirstObjectByType<GridBoard>();
        if (board != null)
            for (int x = 0; x < board.Columns; x++)
                for (int y = 0; y < board.Rows; y++)
                    if (Of(board.GetPlacedBlock(new Vector2Int(x, y))) == BlockArmadaSpecial.Chest) return true;
        return false;
    }

    public static BlockArmadaSpecialBlock Make(GameObject blockObject, BlockArmadaSpecial type)
    {
        var special = blockObject.GetComponent<BlockArmadaSpecialBlock>();
        if (special == null) special = blockObject.AddComponent<BlockArmadaSpecialBlock>();
        special.Set(type);
        return special;
    }

    /// <summary>A special on the board went off (its line was cleared, or a blast reached it): the effects play.</summary>
    public static event System.Action<BlockArmadaSpecial, Vector2Int, Vector3> Fired;

    public static void RaiseFired(BlockArmadaSpecial type, Vector2Int cell, Vector3 world) => Fired?.Invoke(type, cell, world);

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

    // ---- the shark's count ----
    private TMPro.TextMeshPro countText;
    private SpriteRenderer countBadge, countRim;

    // A white disc, 1 world unit across.
    private static Sprite disc;
    private static Sprite Disc
    {
        get
        {
            if (disc != null) return disc;
            const int size = 64;
            const float c = (size - 1) * 0.5f, r = size * 0.5f;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    px[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(r - Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c))));
            tex.SetPixels32(px);
            tex.Apply();
            return disc = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }

    /// <summary>Pieces left before a shark bites.</summary>
    public int Count { get; private set; }

    public void SetCount(int count)
    {
        Count = count;
        if (countText == null && block != null && block.sprite != null)
        {
            var go = new GameObject("BA_Count", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            countText = go.AddComponent<TMPro.TextMeshPro>();
            BlockArmadaPixelFont.Use(countText);
            Vector2 size = block.sprite.bounds.size;
            // A round red badge in the corner, with the count big on it, so it reads at a glance.
            Vector3 corner = (Vector3)(Vector2)block.sprite.bounds.center + new Vector3(size.x * 0.25f, -size.y * 0.25f, 0f);
            var badgeGo = new GameObject("BA_CountBadge");
            badgeGo.transform.SetParent(transform, false);
            badgeGo.transform.localPosition = corner;
            badgeGo.transform.localScale = Vector3.one * size.x * 0.6f;
            countBadge = badgeGo.AddComponent<SpriteRenderer>();
            countBadge.sprite = Disc;
            var rimGo = new GameObject("BA_CountRim");
            rimGo.transform.SetParent(transform, false);
            rimGo.transform.localPosition = corner;
            rimGo.transform.localScale = Vector3.one * size.x * 0.7f;
            countRim = rimGo.AddComponent<SpriteRenderer>();
            countRim.sprite = Disc;
            countRim.color = new Color32(74, 10, 22, 255);
            countText.rectTransform.sizeDelta = size * 0.46f;
            go.transform.localPosition = corner;
            countText.alignment = TMPro.TextAlignmentOptions.Center;
            countText.enableAutoSizing = true;
            countText.fontSizeMin = 0.1f;
            countText.fontSizeMax = 50f;
            countText.fontStyle = TMPro.FontStyles.Bold;
            countText.outlineWidth = 0.3f;
            countText.outlineColor = new Color32(74, 10, 22, 255);
        }
        if (countText == null) return;
        countText.text = count.ToString();
        countText.color = count <= 2 ? new Color(1f, 0.93f, 0.4f) : Color.white;
        if (countBadge != null) countBadge.color = count <= 2 ? new Color32(224, 54, 74, 255) : new Color32(158, 26, 50, 255);
        countText.transform.DOKill(true);
        countText.transform.DOPunchScale(Vector3.one * 0.4f, 0.25f, 5, 0.5f);
    }

    private void LateUpdate()
    {
        if (countText != null && block != null)
        {
            countText.sortingLayerID = block.sortingLayerID;
            countText.sortingOrder = block.sortingOrder + 2;
            if (countRim != null) { countRim.sortingLayerID = block.sortingLayerID; countRim.sortingOrder = block.sortingOrder + 2; }
            if (countBadge != null) { countBadge.sortingLayerID = block.sortingLayerID; countBadge.sortingOrder = block.sortingOrder + 3; }
            countText.sortingOrder = block.sortingOrder + 4;
        }
        if (overlay == null || block == null || frames == null) return;
        // Keep above the gem: the block's sorting order changes between tray, drag and board.
        overlay.sortingLayerID = block.sortingLayerID;
        overlay.sortingOrder = block.sortingOrder + 1;
        overlay.color = block.color;
        overlay.enabled = block.enabled;
        overlay.sprite = frames[(int)(Time.time / frameTime) % frames.Length];
    }
}
