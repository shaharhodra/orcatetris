using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

// A cleared line in Classic, plain or in Pirate mode, as in the HTML game: our ship fires, a cannon ball flies along
// the line leaving a beam of light, and each gem flashes, shrinks and bursts as the ball passes.
// GridBoard hands over the blocks it clears (Begin, then Take for each); the board itself is
// already free by then, so play goes on underneath. Built by BlockArmadaHud.
public class BlockArmadaClearFx : MonoBehaviour
{
    public static BlockArmadaClearFx Current { get; private set; }

    private class Pop
    {
        public GameObject block;
        public Vector3 scale, place;
        public float at, charge;
        public BlockArmadaSpecial special;
        public int col, row;
        public bool alongRow, alongColumn, burst, charging;
        public Color32[] ramp;
    }
    private struct Shot { public bool row; public int index, cells; public float at; }
    private struct Shard { public Vector2 p, v; public float life; public int size; public Color32 color; }
    private struct Riser { public Vector2 p; public float v, life, phase; public int size; }
    private struct Spark { public Vector2 p; public float at, life; }

    private readonly List<Pop> pops = new List<Pop>();
    private readonly List<Shot> shots = new List<Shot>();
    private readonly List<Shard> shards = new List<Shard>();
    private readonly List<Riser> risers = new List<Riser>();
    private readonly List<Spark> sparks = new List<Spark>();

    private RectTransform root;
    private GridBoard board;
    private BlockArmadaPixelLayer layer;
    private float now;                                    // ms, this component's own clock

    // The clear being handed over: when each cell goes, -1 where nothing is waiting.
    private float[,] plan;
    private bool[] planRows, planColumns;
    private float planStart;
    private BlockArmadaSpecial[,] planSpecials;
    private Vector2Int? strike;                           // the orca's blow about to come: its first column and row from the top

    public void Init(RectTransform canvasRoot) => root = canvasRoot;

    private void Awake() => Current = this;

    private void Start()
    {
        board = FindFirstObjectByType<GridBoard>();
        if (root != null)
        {
            layer = BlockArmadaPixelLayer.Create(root, "BA_ClearFx", new Vector2(176f, 176f));
            layer.transform.SetAsFirstSibling();          // under the HUD
        }
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent += HandleRestart;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent -= HandleRestart;
        DropAll();
        if (layer != null) Destroy(layer.gameObject);
    }

    private void HandleRestart(LevelData _) => DropAll();

    private void DropAll()
    {
        foreach (Pop p in pops) if (p.block != null) Destroy(p.block);
        pops.Clear();
        shots.Clear();
        shards.Clear();
        risers.Clear();
        sparks.Clear();
        plan = null;
        strike = null;
        if (layer != null) layer.Wipe();
    }

    // ---- taking over a clear from the board ----

    public struct ClearedGem { public int column, row; public float popsIn; }

    /// <summary>The gems of the last clear and when each pops, in ms from the clear; row 0 is the top.</summary>
    public IReadOnlyList<ClearedGem> LastGems => lastGems;
    private readonly List<ClearedGem> lastGems = new List<ClearedGem>();

    /// <summary>The middle of the last clear's lines, in game pixels from the board's top left.</summary>
    public Vector2 Centre { get; private set; } = new Vector2(88f, 88f);

    // The middle of the full lines in one direction; the board's own middle when there is none.
    private static float Middle(bool[] full)
    {
        int count = 0, sum = 0;
        for (int i = 0; i < full.Length; i++) if (full[i]) { count++; sum += i; }
        return (count > 0 ? (float)sum / count + 0.5f : full.Length / 2f) * BlockArmadaPixelLayer.Cell;
    }

    /// <summary>The next clear is the orca's blow, on two columns and two rows (from the top) starting here.</summary>
    public void StrikeNext(int column, int row) => strike = new Vector2Int(column, row);

    /// <summary>
    /// A clear is about to happen: cells to clear as [x, y] and the full rows and columns, all in
    /// the board's terms (y up). Fires the ship's guns and sends the balls.
    /// </summary>
    public void Begin(bool[,] cells, bool[] fullRows, bool[] fullColumns)
    {
        int w = cells.GetLength(0), h = cells.GetLength(1);
        var cleared = new bool[w, h];
        planSpecials = new BlockArmadaSpecial[w, h];
        planRows = new bool[h];
        planColumns = new bool[w];
        for (int x = 0; x < w; x++)
        {
            planColumns[x] = fullColumns != null && fullColumns[x];
            for (int y = 0; y < h; y++)
            {
                cleared[x, h - 1 - y] = cells[x, y];
                if (board != null) planSpecials[x, h - 1 - y] = BlockArmadaSpecialBlock.Of(board.GetPlacedBlock(new Vector2Int(x, y)));
            }
        }
        for (int y = 0; y < h; y++) planRows[h - 1 - y] = fullRows != null && fullRows[y];
        bool struck = strike.HasValue;
        if (struck)
        {
            Vector2Int at = strike.Value;
            strike = null;
            for (int i = 0; i < 2; i++)
            {
                if (at.y + i < h) planRows[at.y + i] = true;
                if (at.x + i < w) planColumns[at.x + i] = true;
            }
            plan = BlockArmadaClearRules.StrikeTimes(at.x, at.y, cleared, planSpecials);
        }
        else plan = BlockArmadaClearRules.PopTimes(planRows, planColumns, cleared, planSpecials);
        planStart = now;
        lastGems.Clear();
        for (int x = 0; x < w; x++)
            for (int y = 0; y < h; y++)
                if (plan[x, y] >= 0f) lastGems.Add(new ClearedGem { column = x, row = y, popsIn = plan[x, y] });

        Centre = new Vector2(Middle(planColumns), Middle(planRows));

        if (struck) return;                               // no guns: it is her doing
        int line = 0;
        for (int y = 0; y < h; y++) if (planRows[y]) Fire(true, y, w, line++);
        for (int x = 0; x < w; x++) if (planColumns[x]) Fire(false, x, h, line++);
        if (line > 0 && PirateAudio.Clip("cannon_1") == null) BlockArmadaSound.Play("cannon");
    }

    private void Fire(bool row, int index, int cells, int line)
    {
        shots.Add(new Shot { row = row, index = index, cells = cells, at = planStart + BlockArmadaClearRules.LineStart(line) - BlockArmadaClearRules.ShotLeadMs });
        // In Pirate mode the guns go off a moment later, at the pirates (BlockArmadaBattleRun).
        if (BlockArmadaShips.Current != null && BlockArmadaBattleRun.Current == null) BlockArmadaShips.Current.Fire(line, line * BlockArmadaClearRules.LineGapMs / 1000f);
    }

    /// <summary>Seconds until the cell (board terms) goes in the clear under way; 0 if it is not in it.</summary>
    public float DelayFor(Vector2Int cell)
    {
        if (plan == null || cell.x < 0 || cell.x >= plan.GetLength(0)) return 0f;
        int row = plan.GetLength(1) - 1 - cell.y;
        if (row < 0 || row >= plan.GetLength(1) || plan[cell.x, row] < 0f) return 0f;
        return Mathf.Max(0f, planStart + plan[cell.x, row] - now) / 1000f;
    }

    /// <summary>Takes a cleared block to burst it when its turn comes. False if it is not part of the clear under way.</summary>
    public bool Take(GameObject block, Vector2Int cell)
    {
        if (block == null || plan == null || layer == null) return false;
        int row = plan.GetLength(1) - 1 - cell.y;
        if (cell.x < 0 || cell.x >= plan.GetLength(0) || row < 0 || row >= plan.GetLength(1)) return false;
        float at = plan[cell.x, row];
        if (at < 0f) return false;
        plan[cell.x, row] = -1f;

        block.transform.DOKill(true);
        block.transform.position = board != null ? board.GridToWorld(cell) : block.transform.position;
        block.transform.SetParent(null, true);
        // It keeps the colour it was cleared in, even if the clear brings a new sea.
        var themed = block.GetComponent<ThemeBlock>();
        if (themed != null) themed.enabled = false;
        foreach (Collider2D c in block.GetComponentsInChildren<Collider2D>()) c.enabled = false;

        var sr = block.GetComponent<SpriteRenderer>();
        pops.Add(new Pop
        {
            block = block, scale = block.transform.localScale, place = block.transform.position,
            special = planSpecials[cell.x, row], charge = BlockArmadaClearRules.ChargeMs(planSpecials[cell.x, row]), at = planStart + at, col = cell.x, row = row,
            alongRow = planRows[row], alongColumn = planColumns[cell.x],
            ramp = BlockArmadaGemShine.RampOf(sr != null ? sr.sprite : null)
        });
        return true;
    }

    /// <summary>The board has handed over everything.</summary>
    public void End() => plan = null;

    // ---- the show ----

    private void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f) * 1000f * ShapeDragHandler.ClearSpeed;
        now += dt;
        if (layer == null) return;
        if (pops.Count + shots.Count + shards.Count + risers.Count + sparks.Count == 0)
        {
            layer.Wipe();
            return;
        }

        layer.LieOverBoard(board);
        layer.Begin();

        for (int i = pops.Count - 1; i >= 0; i--)
        {
            Pop p = pops[i];
            float age = now - p.at;
            float size = BlockArmadaPixelArt.GemSize(age);
            if (p.block != null)
            {
                if (age < 0f) { if (age >= -p.charge) ChargeUp(p, 1f + age / p.charge); }   // before that it waits its turn, free to finish landing
                else if (size > 0f)
                {
                    if (p.charge > 0f) p.block.transform.position = p.place;
                    p.block.transform.localScale = p.scale * (size / 19f);
                }
                else
                {
                    p.block.transform.DOKill();
                    Destroy(p.block);
                }
            }
            if (age >= 70f && !p.burst)
            {
                p.burst = true;
                Burst(p);
            }
            BlockArmadaPixelArt.GemPop(layer, p.col, p.row, p.alongRow, p.alongColumn, age, p.ramp[0]);
            if (age >= BlockArmadaClearRules.PopMs) pops.RemoveAt(i);
        }

        for (int i = shots.Count - 1; i >= 0; i--)
        {
            Shot s = shots[i];
            float age = now - s.at;
            BlockArmadaPixelArt.Shot(layer, s.row, s.index, s.cells, age);
            if (age > BlockArmadaPixelArt.ShotLife(s.cells)) shots.RemoveAt(i);
        }

        for (int i = risers.Count - 1; i >= 0; i--)
        {
            Riser r = risers[i];
            r.life -= dt;
            r.p.y -= r.v * dt;
            risers[i] = r;
            if (r.life <= 0f || r.p.y < 0f) { risers.RemoveAt(i); continue; }
            if (r.life < 300f && Mathf.FloorToInt(r.life / 50f) % 2 != 0) continue;
            BlockArmadaPixelArt.Ring(layer, BlockArmadaPixelArt.Round(r.p.x + Mathf.Sin(now / 260f + r.phase) * 2f),
                BlockArmadaPixelArt.Round(r.p.y), r.size, BlockArmadaPixelArt.Bubble);
        }

        float drag = Mathf.Pow(0.994f, dt / 16.7f);
        for (int i = shards.Count - 1; i >= 0; i--)
        {
            Shard s = shards[i];
            s.life -= dt;
            if (s.life <= 0f) { shards.RemoveAt(i); continue; }
            s.p += s.v * dt;
            s.v.y += 0.00032f * dt;
            s.v.x *= drag;
            shards[i] = s;
            int z = s.life > 200f ? s.size : 1;
            layer.Fill(BlockArmadaPixelArt.Round(s.p.x), BlockArmadaPixelArt.Round(s.p.y), z, z, s.color);
        }

        for (int i = sparks.Count - 1; i >= 0; i--)
        {
            Spark s = sparks[i];
            if (now - s.at > s.life) { sparks.RemoveAt(i); continue; }
            BlockArmadaPixelArt.Twinkle(layer, s.p.x, s.p.y, now - s.at, s.life);
        }

        layer.End();
    }

    // A special charges up in its own way before it goes off.
    private void ChargeUp(Pop p, float t)
    {
        if (!p.charging)
        {
            p.charging = true;
            p.block.transform.DOKill(true);                // it has landed
            p.block.transform.localScale = p.scale;
        }
        float scale = BlockArmadaFxArt.WindUpPose(p.special, p.col, p.row, t, now, out Vector2 offset);
        float px = board != null ? board.cellSize / BlockArmadaPixelLayer.Cell : 0f;
        p.block.transform.localScale = p.scale * scale;
        p.block.transform.position = p.place + new Vector3(offset.x, -offset.y, 0f) * px;
        BlockArmadaFxArt.WindUp(layer, p.special, p.col, p.row, t, now);
    }

    // Shards of the gem's own colours, sometimes a bubble and a twinkle.
    private void Burst(Pop p)
    {
        var c = new Vector2((p.col + 0.5f) * BlockArmadaPixelLayer.Cell - 0.5f, (p.row + 0.5f) * BlockArmadaPixelLayer.Cell - 0.5f);
        for (int i = 0; i < 7; i++)
        {
            float a = Random.value * Mathf.PI * 2f, v = 0.035f + Random.value * 0.08f;
            shards.Add(new Shard
            {
                p = c, v = new Vector2(Mathf.Cos(a) * v, Mathf.Sin(a) * v - 0.07f), color = p.ramp[i % 3],
                size = 1 + i % 2, life = 380f + Random.value * 320f
            });
        }
        if (Random.value < 0.7f)
            risers.Add(new Riser
            {
                p = c + new Vector2((Random.value - 0.5f) * 10f, 0f), v = 0.018f + Random.value * 0.02f,
                size = 1 + Random.Range(0, 3), phase = Random.value * 6f, life = 1600f
            });
        if (Random.value < 0.5f)
            sparks.Add(new Spark
            {
                p = c + new Vector2(Random.value - 0.5f, Random.value - 0.5f) * 16f, at = now + 60f + Random.value * 120f, life = 260f
            });
    }
}
