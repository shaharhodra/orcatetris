using System.Collections.Generic;
using UnityEngine;

// Pirate mode's pixel words, each on a ragged star: GREAT!, AMAZING!, COMBO n, CLEAN SWEEP! (with
// confetti), WAVE n and NEW BEST!. One at a time (BlockArmadaWordQueue), and on the water between the
// ships, not over the board as in the HTML game: there they were in a fast player's way.
// They take the place of the COMBO and AMAZING pictures (ComboUIBridge). Built by BlockArmadaHud.
public class BlockArmadaBigWords : MonoBehaviour
{
    public static BlockArmadaBigWords Current { get; private set; }

    private class Word : BlockArmadaWordQueue.Slot
    {
        public string text, sub;
        public Color32[] letters = BlockArmadaPixelArt.Gold;
        public Color32 shadow = BlockArmadaPixelArt.Hex(0x7a0c1e), star = BlockArmadaPixelArt.Hex(0xffd84a), subColor = BlockArmadaPixelArt.White;
        public bool said;
    }
    private struct Paper { public Vector2 p, v; public float life, phase; public Color32 color; }

    private const float MaxWidth = 186f, WordDelay = 160f;

    private readonly BlockArmadaWordQueue words = new BlockArmadaWordQueue();
    private readonly List<Paper> confetti = new List<Paper>();
    private RectTransform root;
    private GridBoard board;
    private GridPlacer placer;
    private BlockArmadaPixelLayer layer;
    private float now;                                    // ms
    private int bestBefore;
    private bool bestBeaten;

    public void Init(RectTransform canvasRoot) => root = canvasRoot;

    private void Awake() => Current = this;

    private void Start()
    {
        board = FindFirstObjectByType<GridBoard>();
        placer = FindFirstObjectByType<GridPlacer>();
        if (root != null) layer = BlockArmadaPixelLayer.Create(root, "BA_BigWords", new Vector2(176f, 176f));
        if (placer != null) placer.OnLinesCleared += HandleLinesCleared;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent += HandleRestart;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (placer != null) placer.OnLinesCleared -= HandleLinesCleared;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent -= HandleRestart;
        if (layer != null) Destroy(layer.gameObject);
    }

    private void HandleRestart(LevelData _)
    {
        words.Clear();
        confetti.Clear();
        bestBeaten = false;
        if (layer != null) layer.Wipe();
    }

    // ---- what is said ----

    /// <summary>The middle of the words, in game px from the top of the screen: right above the ships' bars, with room for the small line under them.</summary>
    public static float ScreenY => Mathf.Max(BlockArmadaLayout.BarTop - 26f, 45f);

    // The same place in the board's own pixels: its cells start 4 px under the top of its frame.
    private static float WordY => ScreenY - BlockArmadaLayout.BoardTop - 4f;

    private void HandleLinesCleared(LineClearResult result)
    {
        float first = BlockArmadaClearRules.FirstPopMs;
        if (board != null && board.IsBoardEmpty())
        {
            Say(new Word
            {
                text = "CLEAN SWEEP!", news = true, at = now + first + 250f, duration = 1700f, star = BlockArmadaPixelArt.Hex(0x7cf0a2),
                sub = "+" + BlockArmadaScoreRules.BoardClearBonus + "  +1 HEART",
                subColor = BlockArmadaPixelArt.Hex(0xffe98f)
            });
            Confetti();
        }

        if (result.LinesCleared <= 0) return;             // the orca's strike has its own words
        int streak = ScoreManager.instance != null ? ScoreManager.instance.BlockArmadaRules.Streak : 1;
        BlockArmadaWordRules.ForMove(result.LinesCleared, streak, out string text, out string sub);
        BlockArmadaSound.Play(ComboLadder.StepSound(streak));
        if (text == null) return;
        var word = new Word { text = text, sub = sub, at = now + first + WordDelay };
        if (streak >= 2)
        {
            word.duration = 1100f;
            word.shadow = BlockArmadaPixelArt.Hex(0x4a1596);
            int tier = ComboLadder.Tier(streak);
            word.letters = BlockArmadaPixelArt.ComboLetters[tier];
            word.star = BlockArmadaPixelArt.ComboStar[tier];
            string rank = ComboLadder.RankFor(streak);
            if (rank != null)
            {
                word.sub = rank;
                if (tier >= 2) Confetti();
            }
        }
        else
        {
            word.duration = 1000f;
            if (result.LinesCleared == 2) MakeGreen(word);
        }
        Say(word);
    }

    /// <summary>WAVE n, with the name of its sea under it.</summary>
    public void Wave(int number, string sea) => Say(new Word
    {
        text = "WAVE " + number, sub = string.IsNullOrEmpty(sea) ? null : sea.ToUpperInvariant(), news = true, at = now + 120f, duration = 1600f,
        subColor = BlockArmadaPixelArt.Hex(0xbfe9ff)
    });

    /// <summary>News of the battle, with a line under it.</summary>
    public void Tell(string text, string sub, float duration) => Say(new Word
    {
        text = text, sub = sub, news = true, at = now + 120f, duration = duration, subColor = BlockArmadaPixelArt.Hex(0xffe98f)
    });

    private static void MakeGreen(Word word)
    {
        word.letters = BlockArmadaPixelArt.Green;
        word.shadow = BlockArmadaPixelArt.Hex(0x062a18);
        word.star = BlockArmadaPixelArt.Hex(0x8dffb0);
    }

    private void Say(Word word) => words.Add(word, now);

    /// <summary>Goes on with a game left in the middle: NEW BEST! comes once a game.</summary>
    public void Restore(SavedGame game)
    {
        bestBefore = game.bestToBeat;
        bestBeaten = game.score > bestBefore;
    }

    private void WatchBest()
    {
        ScoreManager score = ScoreManager.instance;
        if (score == null) return;
        if (score.Score <= 0)                              // a run is starting: this is the score to beat
        {
            bestBefore = score.MaxScore;
            bestBeaten = false;
            return;
        }
        if (bestBeaten || bestBefore <= 0 || score.Score <= bestBefore) return;
        bestBeaten = true;
        var word = new Word { text = "NEW BEST!", news = true, at = now + 450f, duration = 1200f };
        MakeGreen(word);
        Say(word);
    }

    private static readonly int[] PaperColors = { 0xffd84a, 0xff6a6a, 0x3fe0f5, 0x7cf0a2, 0xb25bff, 0xffffff };

    private void Confetti()
    {
        for (int i = 0; i < 80; i++)
            confetti.Add(new Paper
            {
                p = new Vector2(Random.value * 176f, -4f - Random.value * 24f),
                v = new Vector2((Random.value - 0.5f) * 0.14f, -0.06f - Random.value * 0.14f),
                color = BlockArmadaPixelArt.Hex(PaperColors[i % PaperColors.Length]),
                phase = Random.value * 6f, life = 1400f + Random.value * 900f
            });
    }

    // ---- the show ----

    private void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 0.05f) * 1000f;
        now += dt;
        WatchBest();
        foreach (Word w in words.Slots)
        {
            if (w.said || now < w.at) continue;
            w.said = true;
            SoundManager.instance?.SayWord(w.text);
        }
        if (layer == null) return;

        words.Tidy(now);
        // Out of sight while a popup, the pause or end screen or a tutorial card is up.
        bool covered = BlockArmadaFx.PopupShowing() || BlockArmadaEndScreen.Showing || BlockArmadaTutorial.Showing;
        if (covered || words.Slots.Count + confetti.Count == 0)
        {
            layer.Wipe();
            return;
        }

        layer.transform.SetAsLastSibling();
        layer.LieOverBoard(board);
        layer.Begin();
        for (int i = confetti.Count - 1; i >= 0; i--)
        {
            Paper c = confetti[i];
            c.life -= dt;
            if (c.life <= 0f) { confetti.RemoveAt(i); continue; }
            c.p += new Vector2(c.v.x + Mathf.Sin(now / 200f + c.phase) * 0.02f, c.v.y) * dt;
            c.v.y = Mathf.Min(0.05f, c.v.y + 0.0004f * dt);
            c.v.x *= Mathf.Pow(0.99f, dt / 16.7f);
            confetti[i] = c;
            if (c.life < 300f && Mathf.FloorToInt(c.life / 60f) % 2 != 0) continue;
            bool flat = Mathf.Sin(now / 90f + c.phase) > 0f;
            layer.Fill(BlockArmadaPixelArt.Round(c.p.x), BlockArmadaPixelArt.Round(c.p.y), flat ? 2 : 1, flat ? 1 : 2, c.color);
        }
        if (!BlockArmadaAlerts.OverWords)
            foreach (Word w in words.Slots)
                BlockArmadaPixelArt.BigWord(layer, w.text, w.sub, 88f, WordY, MaxWidth, w.letters, w.shadow, w.star, w.subColor, now - w.at, w.duration);
        layer.End();
    }
}
