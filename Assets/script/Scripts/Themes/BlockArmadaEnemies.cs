using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

// Block Armada's enemies in Classic (only with the enemies switch on): the pirates
// fire cannonballs and chains at the board, and the shark (with the timer on) bites
// time off the clock. Built by BlockArmadaHud. See BlockArmadaEnemyRules.
public class BlockArmadaEnemies : MonoBehaviour
{
    private RectTransform canvasRoot;
    private TMP_FontAsset font;
    private GridBoard board;
    private GridPlacer placer;

    private float played;            // seconds of play, when there is no timer
    private float nextPirate, nextShark;
    private bool gameOver;

    private class Shot
    {
        public Vector2Int cell;
        public bool chain;
        public float at;
        public SpriteRenderer marker;
    }
    private readonly List<Shot> shots = new List<Shot>();

    // Editor-only test aid (Tools > Block Armada > Features > Test: Enemies Early): pirates from 3 s,
    // every 6 s, and the shark from 8 s.
    public const string TestEarlyPref = "ba_test_enemies_early";
#if UNITY_EDITOR
    private static bool TestEarly => PlayerPrefs.GetInt(TestEarlyPref, 0) == 1;
#else
    private const bool TestEarly = false;
#endif

    private static readonly Color Grey = new Color(0.89f, 0.91f, 0.96f);
    private static readonly Color Mint = new Color(0.55f, 1f, 0.69f);
    private static readonly Color Red = new Color(1f, 0.42f, 0.42f);

    public void Init(RectTransform canvasRoot, TMP_FontAsset font)
    {
        this.canvasRoot = canvasRoot;
        this.font = font;
    }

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

    private void ResetRun()
    {
        foreach (Shot s in shots)
            if (s.marker != null) Destroy(s.marker.gameObject);
        shots.Clear();
        played = 0f;
        gameOver = false;
        nextPirate = TestEarly ? 3f : BlockArmadaEnemyRules.FirstPirateAt;
        nextShark = TestEarly ? 8f : BlockArmadaEnemyRules.FirstSharkAt;
    }

    // ---- time ----

    private BlockArmadaTimer Timer => BlockArmadaTimer.Current;
    private float Now => Timer != null ? Timer.Clock.Played : played;
    private int Wave => Timer != null ? Timer.Clock.Wave : 0;

    private bool Running()
    {
        if (gameOver || board == null) return false;
        if (Timer != null) return Timer.Running;
        return !BlockArmadaFx.PopupShowing() && !ShapeDragHandler.InputBlocked && !BlockArmadaOrca.Busy && !BlockArmadaTutorial.Showing && !BlockArmadaEndScreen.Showing;
    }

    private void Update()
    {
        if (Timer != null && Timer.Clock.IsOut) gameOver = true;
        if (!Running()) return;
        if (Timer == null) played += Time.deltaTime;

        if (Now >= nextPirate)
        {
            PirateTurn();
            nextPirate = Now + (TestEarly ? 6f : BlockArmadaEnemyRules.PirateGap(Random.value, Wave));
        }
        if (Timer != null && Now >= nextShark)
        {
            bool came = SharkTurn();
            nextShark = Now + (came ? BlockArmadaEnemyRules.SharkGap(Random.value, Wave) : BlockArmadaEnemyRules.SharkRetry);
        }

        for (int i = shots.Count - 1; i >= 0; i--)
        {
            Shot s = shots[i];
            float age = Now - s.at;
            if (s.marker != null)
            {
                // The aim blinks, faster once the shot is fired.
                float rate = age >= BlockArmadaEnemyRules.ShotFiresAfter ? 16f : 6f;
                s.marker.enabled = Mathf.FloorToInt(age * rate) % 2 == 0;
            }
            if (age < BlockArmadaEnemyRules.ShotLandsAfter) continue;
            shots.RemoveAt(i);
            if (s.marker != null) Destroy(s.marker.gameObject);
            Impact(s);
        }
    }

    /// <summary>The orca sends the pirates away: their aimed shots go, and the next comes later.</summary>
    public void ScareAway()
    {
        foreach (Shot s in shots)
            if (s.marker != null) Destroy(s.marker.gameObject);
        shots.Clear();
        nextPirate = Now + BlockArmadaEnemyRules.PirateGap(Random.value, Wave);
    }

    // ---- the pirates ----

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

    private bool Aimed(Vector2Int cell)
    {
        foreach (Shot s in shots) if (s.cell == cell) return true;
        return false;
    }

    private void PirateTurn()
    {
        List<Vector2Int> gems = PlainGems();
        bool chain = BlockArmadaEnemyRules.ShotIsChain(gems.Count, Random.value);
        var pool = new List<Vector2Int>();
        if (chain)
        {
            foreach (Vector2Int c in gems) if (!Aimed(c)) pool.Add(c);
        }
        else
        {
            for (int x = 0; x < board.Columns; x++)
                for (int y = 0; y < board.Rows; y++)
                {
                    var c = new Vector2Int(x, y);
                    if (!board.IsOccupied(c) && !Aimed(c)) pool.Add(c);
                }
        }
        if (pool.Count == 0) return;

        var shot = new Shot { cell = pool[Random.Range(0, pool.Count)], chain = chain, at = Now };
        shot.marker = MakeMarker(shot.cell, chain);
        shots.Add(shot);
        BlockArmadaTutorial.Teach(chain ? BlockArmadaTutorialRules.Chain : BlockArmadaTutorialRules.Skull);
        BlockArmadaSound.Play("aim");
    }

    // Where a shot is aimed: the skull ball, or the chain, blinking over the cell.
    private SpriteRenderer MakeMarker(Vector2Int cell, bool chain)
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        Sprite sprite = decor == null ? null : chain ? decor.chainOverlay
                      : decor.specialCannonShot != null && decor.specialCannonShot.Length > 0 ? decor.specialCannonShot[0] : null;
        if (sprite == null) return null;
        var go = new GameObject("BA_Aim");
        go.transform.position = board.GridToWorld(cell);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        float size = board.cellSize / Mathf.Max(0.0001f, Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
        go.transform.localScale = Vector3.one * size * 0.9f;
        sr.color = new Color(1f, 1f, 1f, 0.75f);
        sr.sortingOrder = 15;
        return sr;
    }

    private void Impact(Shot s)
    {
        Vector3 at = board.GridToWorld(s.cell);
        GameObject block = board.GetPlacedBlock(s.cell);
        bool filled = board.IsOccupied(s.cell);

        if (!s.chain)
        {
            if (!filled)
            {
                GameObject landed = board.PlaceEnemyBlock(s.cell);
                if (landed != null)
                {
                    BlockArmadaSpecialBlock.Make(landed, BlockArmadaSpecial.Skull);
                    landed.transform.DOPunchScale(Vector3.one * 0.35f, 0.3f, 6, 0.5f);
                }
                board.transform.DOKill(true);
                board.transform.DOShakePosition(0.25f, 0.12f, 20);
                BlockArmadaSound.Play("shotLand");
                GameManager.instance?.CheckGameOver();   // the board may be stuck now
            }
            else
            {
                // The player covered the cell in time: the ball bounces off.
                BlockArmadaFx.Say(canvasRoot, font, "BLOCKED!", Mint, at);
                BlockArmadaSound.Play("blocked");
                BlockArmadaEndScreen.ShotBlocked();
                ScoreManager.instance?.AddScore(BlockArmadaEnemyRules.BlockedPoints);
            }
        }
        else if (block != null && filled && BlockArmadaSpecialBlock.Of(block) == BlockArmadaSpecial.None && !BlockArmadaChain.IsChained(block))
        {
            BlockArmadaChain.Lock(block);
            BlockArmadaFx.Say(canvasRoot, font, "LOCKED!", Grey, at);
            BlockArmadaSound.Play("chainLock");
        }
    }

    private void HandleChainBroken(Vector2Int cell)
    {
        BlockArmadaFx.Say(canvasRoot, font, "UNLOCKED", Grey, board.GridToWorld(cell));
        BlockArmadaSound.Play("chainBreak");
    }

    // ---- the shark ----

    private bool SharkTurn()
    {
        List<Vector2Int> gems = PlainGems();
        if (gems.Count < BlockArmadaEnemyRules.SharkMinGems) return false;
        Vector2Int cell = gems[Random.Range(0, gems.Count)];
        GameObject block = board.GetPlacedBlock(cell);
        BlockArmadaSpecialBlock shark = BlockArmadaSpecialBlock.Make(block, BlockArmadaSpecial.Shark);
        shark.SetCount(BlockArmadaEnemyRules.SharkCount(Wave));
        block.transform.DOPunchScale(Vector3.one * 0.35f, 0.3f, 6, 0.5f);
        BlockArmadaFx.Say(canvasRoot, font, "SHARK BITE!", Red, board.GridToWorld(cell));
        BlockArmadaSound.Play("sharkArrive");
        BlockArmadaTutorial.Teach(BlockArmadaTutorialRules.Shark);
        return true;
    }

    // Every piece placed brings each shark one step closer to biting.
    private void HandleShapePlaced(Shape _)
    {
        if (board == null || gameOver) return;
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

    private void Bite(Vector2Int cell)
    {
        Vector3 at = board.GridToWorld(cell);
        board.RemoveBlock(cell);
        BlockArmadaFx.Say(canvasRoot, font, "CHOMP!", Red, at);
        BlockArmadaSound.Play("sharkBite");
        board.transform.DOKill(true);
        board.transform.DOShakePosition(0.35f, 0.2f, 24);
        Timer?.TakeTime(BlockArmadaEnemyRules.BiteSeconds);
    }
}
