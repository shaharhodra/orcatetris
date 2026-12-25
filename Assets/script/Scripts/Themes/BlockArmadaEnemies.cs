using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

// Block Armada's enemies in Classic: the pirates
// fire cannonballs and chains at the board, and the shark (with the timer on) bites
// time off the clock. Built by BlockArmadaHud. See BlockArmadaEnemyRules.
public class BlockArmadaEnemies : MonoBehaviour
{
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
        public bool fired;
        public BlockArmadaStage.Act act;      // its aim and its flight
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

    private static BlockArmadaStage Stage => BlockArmadaStage.Current;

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
        DropShots();
        played = 0f;
        gameOver = false;
        nextPirate = TestEarly ? 3f : BlockArmadaEnemyRules.FirstPirateAt;
        nextShark = TestEarly ? 8f : BlockArmadaEnemyRules.FirstSharkAt;
    }

    // ---- a game left in the middle (SavedGameKeeper); shots still in the air are let go ----

    public void Save(SavedPirateGame game)
    {
        game.nextPirate = nextPirate;
        game.nextShark = nextShark;
    }

    public void Restore(SavedPirateGame game)
    {
        DropShots();
        nextPirate = game.nextPirate;
        nextShark = game.nextShark;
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
            bool came = PirateTurn();
            nextPirate = Now + (TestEarly ? 6f : came ? BlockArmadaEnemyRules.PirateGap(Random.value, Wave) : BlockArmadaEnemyRules.SharkRetry);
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
            if (!s.fired && age >= BlockArmadaEnemyRules.ShotFiresAfter)
            {
                s.fired = true;
                BlockArmadaSound.Play("shotFire");
            }
            if (age < BlockArmadaEnemyRules.ShotLandsAfter) continue;
            shots.RemoveAt(i);
            s.act?.Stop();
            Impact(s);
        }
    }

    /// <summary>The orca sends the pirates away: their aimed shots go, and the next comes later.</summary>
    public void ScareAway()
    {
        DropShots();
        nextPirate = Now + BlockArmadaEnemyRules.PirateGap(Random.value, Wave);
    }

    private void DropShots()
    {
        foreach (Shot s in shots) s.act?.Stop();
        shots.Clear();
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

    // Whether they fired. An enemy the player has not met waits its turn (see BlockArmadaPace).
    private bool PirateTurn()
    {
        List<Vector2Int> gems = PlainGems();
        bool chain = BlockArmadaEnemyRules.ShotIsChain(gems.Count, Random.value);
        if (!MayCome(chain ? BlockArmadaTutorialRules.Chain : BlockArmadaTutorialRules.Skull))
        {
            chain = !chain;
            if (chain && gems.Count < BlockArmadaEnemyRules.ChainMinGems) return false;
            if (!MayCome(chain ? BlockArmadaTutorialRules.Chain : BlockArmadaTutorialRules.Skull)) return false;
        }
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
        if (pool.Count == 0) return true;

        var shot = new Shot { cell = pool[Random.Range(0, pool.Count)], chain = chain, at = Now };
        if (Stage != null) shot.act = Stage.Play(float.PositiveInfinity, (g, _) => DrawShot(g, shot));
        shots.Add(shot);
        BlockArmadaTutorial.Teach(chain ? BlockArmadaTutorialRules.Chain : BlockArmadaTutorialRules.Skull);
        BlockArmadaSound.Play("aim");
        return true;
    }

    private static bool MayCome(string enemy) => TestEarly || BlockArmadaTutorial.MayCome(enemy);

    // The aim on the cell, and the shot flying there from the pirates' gun.
    private void DrawShot(IBlockArmadaCanvas g, Shot s)
    {
        float age = Now - s.at, fires = BlockArmadaEnemyRules.ShotFiresAfter;
        BlockArmadaFxArt.Aim(g, s.cell.x, board.Rows - 1 - s.cell.y, !s.chain, !board.IsOccupied(s.cell), age * 1000f);
        if (age < fires) return;
        Vector2 gun = BlockArmadaShips.Current != null ? Stage.FromScreen(BlockArmadaShips.Current.PirateGun) : new Vector2(160f, -60f);
        float flight = Mathf.Max(0.01f, BlockArmadaEnemyRules.ShotLandsAfter - fires);
        BlockArmadaFxArt.Ball(g, gun, Stage.Middle(s.cell), !s.chain, Mathf.Clamp01((age - fires) / flight), (age - fires) * 1000f);
    }

    private void Impact(Shot s)
    {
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
                ShowLanding(s.cell);
                BlockArmadaSound.Play("shotLand");
                GameManager.instance?.CheckGameOver();   // the board may be stuck now
            }
            else
            {
                // The player covered the cell in time: the ball bounces off.
                ShowBlocked(s.cell);
                BlockArmadaSound.Play("blocked");
                BlockArmadaEndScreen.ShotBlocked();
                ScoreManager.instance?.AddScore(BlockArmadaEnemyRules.BlockedPoints);
            }
        }
        else if (block != null && filled && BlockArmadaSpecialBlock.Of(block) == BlockArmadaSpecial.None && !BlockArmadaChain.IsChained(block))
        {
            BlockArmadaChain.Lock(block);
            BlockArmadaSound.Play("chainLock");
            if (Stage == null) return;
            Vector2 at = Stage.Middle(s.cell);
            Stage.Shake(3f);
            Stage.After(180f, () => Stage.Burst(at, 10, new[] { 0xffcf33, 0xffffff, 0x8c98b0 }, .04f, .09f, 1, 1, 400f, .05f));
            Stage.Say("LOCKED!", s.cell, 0xe2e8f4, 0x26324a);
        }
    }

    private static void ShowLanding(Vector2Int cell)
    {
        if (Stage == null) return;
        Vector2 at = Stage.Middle(cell);
        Stage.Shake(5f);
        Flash(0xffffff, .3f, 140f);
        Stage.Ring(at, 28f, 0xffffff, 260f);
        Stage.Burst(at, 18, new[] { 0x1b2233, 0x44566f, 0x8c98b0, 0xbfeeff }, .05f, .15f, 1, 3, 600f, .07f);
        for (int i = 0; i < 6; i++)
        {
            float a = i / 6f * 6.28f, v = .01f + Random.value * .02f;
            Stage.Smoke(at + new Vector2(Mathf.Cos(a) * 6f, Mathf.Sin(a) * 4f), new Vector2(Mathf.Cos(a) * v, Mathf.Sin(a) * v - .012f),
                2f + Random.value * 2f, 650f + Random.value * 300f, i, grey: true);
        }
    }

    private static void ShowBlocked(Vector2Int cell)
    {
        if (Stage == null) return;
        Vector2 at = Stage.Middle(cell);
        Stage.Ring(at, 18f, 0x8dffb0, 240f, 1);
        Stage.Burst(at - new Vector2(0f, 8f), 10, new[] { 0x1b2233, 0x8c98b0, 0xffffff }, .04f, .1f, 1, 2, 450f, .1f);
        for (int i = 0; i < 4; i++)
            Stage.Twinkle(at + new Vector2((Random.value - .5f) * 18f, (Random.value - .5f) * 10f - 6f), 240f, i * 30f);
        Stage.Say("BLOCKED!", cell, 0x8dffb0, 0x0b4a2c);
    }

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

    private static void Flash(int color, float alpha, float life)
    {
        if (BlockArmadaScreenShow.Current != null) BlockArmadaScreenShow.Current.Flash(BlockArmadaPixelArt.Hex(color), alpha, life);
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
        if (gameOver || block == null || board.GetPlacedBlock(cell) != block ||
            BlockArmadaSpecialBlock.Of(block) != BlockArmadaSpecial.None || BlockArmadaChain.IsChained(block)) return;
        BlockArmadaSpecialBlock shark = BlockArmadaSpecialBlock.Make(block, BlockArmadaSpecial.Shark);
        shark.SetCount(BlockArmadaEnemyRules.SharkCount(Wave));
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

    // The cell is free at once; the jaws snap shut on the shark's tile, and then the time goes.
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
        Timer?.TakeTime(BlockArmadaEnemyRules.BiteSeconds);
        if (Stage == null) return;
        Stage.Shake(6f);
        Stage.Burst(Stage.Middle(cell), 18, new[] { 0xffffff, 0xbfeeff, 0xff6a6a, 0x44566f }, .05f, .14f, 1, 2, 600f, .07f);
        Stage.Say("CHOMP!", cell, 0xff6a6a, 0x4a0a16, 2);
        Stage.Text("-" + Mathf.RoundToInt(BlockArmadaEnemyRules.BiteSeconds) + "s", new Vector2(100f, -54f), 8f, 0xff6a6a, 0x4a0a16, 2, 1200f, 150f);
    }
}
