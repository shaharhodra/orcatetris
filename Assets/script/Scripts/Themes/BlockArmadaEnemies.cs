using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

// The shark in Pirate mode, which bites a heart off our ship. The pirates fire at the ship itself: see
// BlockArmadaBattleRun. Built by BlockArmadaHud. See BlockArmadaEnemyRules.
public class BlockArmadaEnemies : MonoBehaviour
{
    private GridBoard board;
    private GridPlacer placer;

    private float nextShark;

    // Editor-only test aid (Tools > Block Armada > Features > Test: Enemies Early): the shark from 8 s.
    public const string TestEarlyPref = "ba_test_enemies_early";
#if UNITY_EDITOR
    private static bool TestEarly => PlayerPrefs.GetInt(TestEarlyPref, 0) == 1;
#else
    private const bool TestEarly = false;
#endif

    private static BlockArmadaStage Stage => BlockArmadaStage.Current;
    private static BlockArmadaBattleRun Run => BlockArmadaBattleRun.Current;

    private void Start()
    {
        board = FindFirstObjectByType<GridBoard>();
        placer = FindFirstObjectByType<GridPlacer>();
        if (placer != null) placer.OnShapePlaced += HandleShapePlaced;
        if (board != null) board.OnChainBroken += HandleChainBroken;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent += HandleRestart;
        ResetRun();
    }

    private void OnDestroy()
    {
        if (placer != null) placer.OnShapePlaced -= HandleShapePlaced;
        if (board != null) board.OnChainBroken -= HandleChainBroken;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent -= HandleRestart;
    }

    private void HandleRestart(LevelData _) => ResetRun();

    private void ResetRun() => nextShark = TestEarly ? 8f : BlockArmadaEnemyRules.FirstSharkAt;

    // ---- a game left in the middle (SavedGameKeeper) ----

    public void Save(SavedPirateGame game) => game.nextShark = nextShark;
    public void Restore(SavedPirateGame game) => nextShark = game.nextShark;

    // ---- time ----

    private void Update()
    {
        if (board == null || Run == null || !Run.Running || Run.Battle.Played < nextShark) return;
        bool came = SharkTurn();
        nextShark = Run.Battle.Played + (came ? BlockArmadaEnemyRules.SharkGap(Random.value, Run.Battle.Wave) : BlockArmadaEnemyRules.SharkRetry);
    }

    // ---- chains ----

    private List<Vector2Int> PlainGems()
    {
        var list = new List<Vector2Int>();
        for (int x = 0; x < board.Columns; x++)
            for (int y = 0; y < board.Rows; y++)
            {
                var cell = new Vector2Int(x, y);
                GameObject b = board.GetPlacedBlock(cell);
                if (b != null && board.IsOccupied(cell) &&
                    BlockArmadaSpecialBlock.Of(b) == BlockArmadaSpecial.None && !BlockArmadaChain.IsChained(b))
                    list.Add(cell);
            }
        return list;
    }

    private static bool MayCome(string enemy) => TestEarly || BlockArmadaTutorial.MayCome(enemy);

    // The chain snaps when the shot along its line gets there, and the padlock pops off.
    private void HandleChainBroken(Vector2Int cell)
    {
        if (Stage == null) return;
        float wait = BlockArmadaClearFx.Current != null ? BlockArmadaClearFx.Current.DelayFor(cell) * 1000f : 0f;
        Stage.After(wait, () =>
        {
            Vector2 at = Stage.Middle(cell);
            BlockArmadaSound.Play("chainBreak");
            Stage.Shake(1.75f);
            Stage.Burst(at, 16, new[] { 0xd6deec, 0x8c98b0, 0x3a4258 }, .05f, .13f, 1, 2, 600f, .08f);
            Stage.Ring(at, 18f, 0xe2e8f4, 220f, 1);
            Stage.Say("UNLOCKED", cell, 0xe2e8f4, 0x26324a);

            float drift = (Random.value - .5f) * .05f;
            BlockArmadaStage.Picture padlock = null;
            BlockArmadaStage.Act act = Stage.Play(650f, (g, age) =>
            {
                if (age > 455f && Mathf.FloorToInt(age / 50f) % 2 != 0) return;
                padlock.Place(at + new Vector2(drift * age, -.12f * age + .00028f * age * age), 10f, 10f);
            });
            padlock = act.Show(Padlock());
        });
    }

    // The padlock out of the middle of the chain's picture: 5 of its 19 px, 7 px in.
    private static Sprite padlockSprite;
    private static Sprite Padlock()
    {
        if (padlockSprite != null) return padlockSprite;
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        if (decor == null || decor.chainOverlay == null) return null;
        Rect r = decor.chainOverlay.textureRect;
        float px = r.width / 19f;
        return padlockSprite = Sprite.Create(decor.chainOverlay.texture, new Rect(r.x + 7f * px, r.yMax - 12f * px, 5f * px, 5f * px), new Vector2(.5f, .5f));
    }

    // ---- the shark ----

    private bool SharkTurn()
    {
        List<Vector2Int> gems = PlainGems();
        if (gems.Count < BlockArmadaEnemyRules.SharkMinGems || !MayCome(BlockArmadaTutorialRules.Shark)) return false;
        BlockArmadaTutorial.Came(BlockArmadaTutorialRules.Shark);   // nothing else new while the fin circles
        Vector2Int cell = gems[Random.Range(0, gems.Count)];
        GameObject block = board.GetPlacedBlock(cell);
        BlockArmadaSound.Play("sharkArrive");
        if (Stage == null)
        {
            BecomeShark(block, cell);
            return true;
        }

        // A fin circles the gem once, then the gem turns into the shark, if it is still there.
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        Vector2 gem = Stage.Middle(cell);
        BlockArmadaStage.Picture fin = null;
        BlockArmadaStage.Act act = Stage.Play(620f, (g, age) =>
        {
            Vector2 at = BlockArmadaFxArt.FinAt(gem, age, out bool towards);
            fin.Place(at + new Vector2(5.5f, 4.5f), 11f, 9f);
            BlockArmadaFxArt.FinWake(Stage.Over, at, towards);
        }, () => BecomeShark(block, cell));
        fin = act.Show(decor != null ? decor.orcaFin : null);
        return true;
    }

    private void BecomeShark(GameObject block, Vector2Int cell)
    {
        if (block == null || board.GetPlacedBlock(cell) != block ||
            BlockArmadaSpecialBlock.Of(block) != BlockArmadaSpecial.None || BlockArmadaChain.IsChained(block)) return;
        BlockArmadaSpecialBlock shark = BlockArmadaSpecialBlock.Make(block, BlockArmadaSpecial.Shark);
        shark.SetCount(BlockArmadaEnemyRules.SharkCount(Run != null ? Run.Battle.Wave : 0));
        block.transform.DOPunchScale(Vector3.one * 0.35f, 0.3f, 6, 0.5f);
        BlockArmadaSound.Play("sharkHere");
        BlockArmadaTutorial.Teach(BlockArmadaTutorialRules.Shark);
        if (Stage == null) return;
        Vector2 at = Stage.Middle(cell);
        Stage.Shake(3f);
        Stage.Burst(at, 14, new[] { 0xffffff, 0xbfeeff, 0x3fe0f5 }, .04f, .11f, 1, 2, 500f, .09f);
        Stage.Ring(at, 20f, 0xff6a6a, 260f);
        Stage.Say("SHARK BITE!", cell, 0xff6a6a, 0x4a0a16);
    }

    // Every piece placed brings each shark one step closer to biting.
    private void HandleShapePlaced(Shape _)
    {
        if (board == null || Run == null || Run.Over) return;
        for (int x = 0; x < board.Columns; x++)
            for (int y = 0; y < board.Rows; y++)
            {
                var cell = new Vector2Int(x, y);
                GameObject b = board.GetPlacedBlock(cell);
                if (BlockArmadaSpecialBlock.Of(b) != BlockArmadaSpecial.Shark) continue;
                var shark = b.GetComponent<BlockArmadaSpecialBlock>();
                int n = shark.Count - 1;
                shark.SetCount(Mathf.Max(0, n));
                if (n <= 0) Bite(cell);
            }
    }

    // The cell is free at once; the jaws snap shut on the shark's tile, and then a heart goes.
    private void Bite(Vector2Int cell)
    {
        GameObject block = board.GetPlacedBlock(cell);
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        Sprite[] frames = decor != null ? decor.SpecialFrames(BlockArmadaSpecial.Shark) : null;
        board.RemoveBlock(cell);
        if (Stage == null)
        {
            Chomp(cell);
            return;
        }
        if (block != null) block.SetActive(false);
        BlockArmadaSound.Play("jaws");
        Vector2 at = Stage.Middle(cell);
        BlockArmadaStage.Picture tile = null;
        BlockArmadaStage.Act act = Stage.Play(BlockArmadaFxArt.JawsLife, (g, age) =>
        {
            if (age < BlockArmadaFxArt.JawsShut) tile.Place(at, 19f, 19f);
            BlockArmadaFxArt.Jaws(Stage.Over, at, age);
        });
        tile = act.Show(frames != null && frames.Length > 0 ? frames[0] : null);
        Stage.After(BlockArmadaFxArt.JawsShut, () => Chomp(cell));
    }

    private void Chomp(Vector2Int cell)
    {
        BlockArmadaSound.Play("sharkBite");
        if (Run != null) Run.LoseHeart();
        if (Stage == null) return;
        Stage.Shake(6f);
        Stage.Burst(Stage.Middle(cell), 18, new[] { 0xffffff, 0xbfeeff, 0xff6a6a, 0x44566f }, .05f, .14f, 1, 2, 600f, .07f);
        Stage.Say("CHOMP!", cell, 0xff6a6a, 0x4a0a16, 2);
        Stage.Text("-1 HEART", BlockArmadaHullBars.OursOnBoard - new Vector2(0f, 30f), 8f, 0xff6a6a, 0x4a0a16, 2, 1200f, 150f);
    }
}
