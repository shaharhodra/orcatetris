using DG.Tweening;
using UnityEngine;

// Pirate mode's battle: lines fire our guns at the pirates' ship, they aim back at ours, and the run
// ends when ours has no hearts left (after the revive offer). BlockArmadaShips draws the two ships,
// BlockArmadaHullBars what is left of each, and BlockArmadaStage the shots. Built by BlockArmadaHud.
// See BlockArmadaBattle for the rules.
public class BlockArmadaBattleRun : MonoBehaviour
{
    private const float VolleyAfterMs = 460f, ShotGapMs = 110f, FlightMs = 480f, TheirFlightMs = 450f;
    private const float SinksMs = 1700f, ArrivesMs = 1100f, OfferAfter = 1.2f, SmokeEvery = 0.35f;

    private readonly BlockArmadaBattle battle = new BlockArmadaBattle();
    private GridPlacer placer;
    private GridBoard board;
    private ReviveManager revive;
    private PopUpService[] popups;
    private SettingsMenuController[] settings;

    private bool over;
    private bool foeHere = true;                   // not sinking and not still sailing in
    private int kept;                              // shots waiting for the next ship
    private int inTheAir;                          // damage of the shots under way
    private float nextShot, aimedAt = -1f;         // in seconds of play; under 0: not aiming
    private int ticked;
    private float smokeIn;
    private BlockArmadaStage.Act aim;

    /// <summary>The battle of the game being played, in Pirate mode.</summary>
    public static BlockArmadaBattleRun Current { get; private set; }
    public BlockArmadaBattle Battle => battle;
    /// <summary>The battle goes on: our ship is afloat and no popup is up.</summary>
    public bool Running => !over && !Paused();
    /// <summary>Our ship sank.</summary>
    public bool Over => over;
    public bool Aiming => aimedAt >= 0f;
    public bool InDanger => !over && battle.InDanger;

    private static BlockArmadaStage Stage => BlockArmadaStage.Current;
    private static BlockArmadaShips Ships => BlockArmadaShips.Current;
    private static BlockArmadaHullBars Bars => BlockArmadaHullBars.Current;

    private static readonly Color32 Gold = new Color32(255, 233, 143, 255), Red = new Color32(255, 90, 90, 255);
    private static readonly int[] Splinters = { 0xffe98f, 0xff8a1f, 0x7a4a22, 0xc98a45 };

    // ---- a game left in the middle (SavedGameKeeper) ----

    public void Save(SavedPirateGame game)
    {
        battle.Save(game, foeHere ? inTheAir : 0);
        game.nextShot = nextShot;
        game.sinking = !foeHere && battle.FoeIsSunk;
    }

    public void Restore(SavedPirateGame game)
    {
        battle.Restore(game);
        StopAiming();
        nextShot = game.nextShot;
        foeHere = true;
        kept = inTheAir = 0;
        if (battle.IsLost) Lost();                 // the offer to go on comes again
        else if (battle.FoeIsSunk) FoeSinks(scored: game.sinking);
    }

    private void Awake()
    {
        Current = this;
        nextShot = BlockArmadaBattle.FirstShotAt;
    }

    private void Start()
    {
        placer = FindFirstObjectByType<GridPlacer>();
        board = FindFirstObjectByType<GridBoard>();
        revive = FindFirstObjectByType<ReviveManager>();
        popups = FindObjectsByType<PopUpService>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        settings = FindObjectsByType<SettingsMenuController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (placer != null) placer.OnLinesCleared += HandleLinesCleared;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent += HandleRestart;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (placer != null) placer.OnLinesCleared -= HandleLinesCleared;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent -= HandleRestart;
    }

    private void HandleRestart(LevelData _)
    {
        DOTween.Kill(this);
        StopAiming();
        battle.Reset();
        over = false;
        foeHere = true;
        kept = inTheAir = 0;
        nextShot = BlockArmadaBattle.FirstShotAt;
        if (Ships != null)
        {
            Ships.PiratesAreHere();
            Ships.Sink(false);
        }
        if (ThemeManager.instance != null) ThemeManager.instance.ResetToDefault();   // a new game starts at wave 1's sea
        ShapeDragHandler.InputBlocked = false;
    }

    // Everything waits while a popup is up (revive, game over, settings).
    private bool Paused()
    {
        if (BlockArmadaOrca.Busy) return true;   // aiming the orca
        if (BlockArmadaTutorial.Showing) return true;   // a tutorial card is up
        if (BlockArmadaEndScreen.Showing) return true;   // paused, or the run is over
        if (revive != null && revive.IsPopupOpen) return true;
        return PopupShowing();
    }

    private bool PopupShowing()
    {
        if (popups != null)
            foreach (PopUpService p in popups)
                if (p != null && p.gameObject.activeInHierarchy) return true;
        if (settings != null)
            foreach (SettingsMenuController s in settings)
                if (s != null && s.IsOpen) return true;
        return false;
    }

    private void Update()
    {
        if (over || Paused()) return;
        battle.Tick(Time.deltaTime);
        if (battle.Played < 2f) BlockArmadaTutorial.Tell(BlockArmadaTutorialRules.Battle);
        SmokeOverTheWounded();
        if (!foeHere) return;

        if (!Aiming)
        {
            if (battle.Played >= nextShot) TakeAim();
            return;
        }
        float left = BlockArmadaBattle.AimSeconds - (battle.Played - aimedAt);
        int second = Mathf.CeilToInt(left);
        if (second != ticked && second > 0 && second <= 3) BlockArmadaSound.Play(second == 1 ? "tickLast" : "tick");
        ticked = second;
        if (left <= 0f) TheyFire();
    }

    // ---- our guns ----

    private void HandleLinesCleared(LineClearResult result)
    {
        if (over) return;
        int hearts = result.HourglassesFired + (board != null && board.IsBoardEmpty() ? 1 : 0);
        if (hearts > 0) Heal(hearts);
        if (result.LinesCleared <= 0) return;

        int streak = ScoreManager.instance != null ? ScoreManager.instance.BlockArmadaRules.Streak : 1;
        int shots = battle.ShotsFor(result.LinesCleared, streak);
        float after = VolleyAfterMs + (result.LinesCleared - 1) * BlockArmadaClearRules.LineGapMs;
        if (Aiming)
        {
            Block();
            shots--;                               // the one that met theirs
            after = Mathf.Max(after, FlightMs);
        }
        if (foeHere) Volley(shots, after);
        else kept += shots;
    }

    private void Volley(int shots, float after)
    {
        int damage = BlockArmadaBattle.DamageAt(battle.Level);
        inTheAir += shots * damage;
        for (int i = 0; i < shots; i++)
        {
            int n = i;
            if (Stage == null || Ships == null) Land(damage, Vector2.zero);
            else Stage.After(after + i * ShotGapMs, () => FireOne(n, damage));
        }
    }

    private void FireOne(int n, int damage)
    {
        Ships.Fire(n, 0f);
        BlockArmadaSound.Play("gun" + n % 3);
        Vector2 from = Stage.FromScreen(Ships.OurGun(n)), to = Stage.FromScreen(Ships.OnPirates(Random.Range(.3f, .75f), Random.Range(.45f, .85f)));
        bool fire = damage > 1;
        Stage.Play(FlightMs, (g, age) => BlockArmadaFxArt.Shell(g, from, to, 30f, age / FlightMs, age, fire), () => Land(damage, to));
    }

    private void Land(int damage, Vector2 at)
    {
        inTheAir = Mathf.Max(0, inTheAir - damage);
        if (over) return;
        if (!foeHere)                              // they are going down already
        {
            if (Stage != null) Stage.Burst(at, 6, new[] { 0xffffff, 0xbfeeff }, .03f, .08f, 1, 1, 400f, .06f);
            return;
        }
        bool sank = battle.Hit(damage);
        if (Stage != null)
        {
            Stage.Burst(at, 12, Splinters, .04f, .11f, 1, 2, 500f, .06f);
            Stage.Ring(at, 10f, 0xffe98f, 180f, 1);
            Stage.Text("-" + damage, at - new Vector2(0f, 8f), 10f, 0xffffff, 0x4a0a16, damage > 1 ? 2 : 1, 700f);
        }
        if (Ships != null) Ships.PiratesHit();
        if (Bars != null) Bars.FlashTheirs(Color.white);
        if (sank) FoeSinks(scored: false);
    }

    // ---- a ship goes down and the next one comes ----

    private void FoeSinks(bool scored)
    {
        foeHere = false;
        StopAiming();
        if (!scored) ScoreManager.instance?.AddScore(BlockArmadaBattle.SunkPoints * (battle.Wave + 1));
        if (BlockArmadaBigWords.Current != null)
            BlockArmadaBigWords.Current.Tell("SHIP SUNK!", "+" + BlockArmadaBattle.SunkPoints * (battle.Wave + 1), 1300f);
        BlockArmadaSound.Play("bomb");
        if (Ships != null) Ships.PiratesSink();
        if (Stage == null)
        {
            NextFoe();
            return;
        }
        for (int i = 0; i < 6; i++)
            Stage.After(i * 140f, () =>
            {
                Vector2 at = Stage.FromScreen(Ships.OnPirates(Random.Range(.2f, .8f), Random.Range(.3f, .9f)));
                Stage.Burst(at, 14, Splinters, .05f, .14f, 1, 3, 600f, .07f);
                Stage.Smoke(at, new Vector2(0f, -.015f), 3f, 800f, Random.Range(0, 99), grey: false);
            });
        Stage.After(700f, () => BlockArmadaSound.Play("tide"));
        Stage.After(SinksMs, NextFoe);
    }

    private void NextFoe()
    {
        int before = battle.Level;
        battle.NextFoe();
        if (ThemeManager.instance != null)
            ThemeManager.instance.AdvanceTheme();   // a new wave, a new sea
        ThemeData sea = ThemeManager.instance != null ? ThemeManager.instance.CurrentTheme : null;
        if (BlockArmadaScreenShow.Current != null) BlockArmadaScreenShow.Current.Flash(Color.white, 0.3f, 220f);
        BlockArmadaSound.Play("wave");
        if (Ships != null) Ships.PiratesCome(ArrivesMs / 1000f);
        if (battle.Level > before) ShipGrows();
        else if (BlockArmadaBigWords.Current != null) BlockArmadaBigWords.Current.Wave(battle.Sunk + 1, sea != null ? sea.themeName : null);
        if (Bars != null) Bars.FlashOurs(Gold);

        if (Stage == null) Arrived();
        else Stage.After(ArrivesMs, Arrived);
    }

    private void ShipGrows()
    {
        if (BlockArmadaBigWords.Current != null)
            BlockArmadaBigWords.Current.Tell("SHIP LEVEL " + (battle.Level + 1), Gift(battle.Level), 1600f);
        BlockArmadaSound.Play("shipGrows");
        if (Stage == null || Ships == null) return;
        for (int i = 0; i < 22; i++)
            Stage.Twinkle(Stage.FromScreen(Ships.OnOurs(Random.value, Random.value)), 300f, i * 45f);
    }

    private static string Gift(int level) => level < 3 ? "+1 CANNON" : level == 3 ? "FIRE SHOT X2" : "GOLD SHIP X3";

    private void Arrived()
    {
        foeHere = true;
        nextShot = battle.Played + battle.ShotGap(Random.value);
        if (kept > 0) Volley(kept, 0f);
        kept = 0;
    }

    // ---- the pirates' guns ----

    private void TakeAim()
    {
        aimedAt = battle.Played;
        ticked = -1;
        BlockArmadaSound.Play("aim");
        BlockArmadaTutorial.Tell(BlockArmadaTutorialRules.Shot);
        if (Stage == null || Ships == null) return;
        aim = Stage.Play(float.PositiveInfinity, (g, age) =>
            BlockArmadaFxArt.AimAtShip(Stage.Over, Stage.FromScreen(Ships.OnOurs(.5f, .62f)), Mathf.Clamp01((battle.Played - aimedAt) / BlockArmadaBattle.AimSeconds),
                Mathf.CeilToInt(BlockArmadaBattle.AimSeconds - (battle.Played - aimedAt)), age));
    }

    private void StopAiming()
    {
        aimedAt = -1f;
        aim?.Stop();
        aim = null;
    }

    private void TheyFire()
    {
        StopAiming();
        nextShot = battle.Played + battle.ShotGap(Random.value);
        BlockArmadaSound.Play("shotFire");
        if (Stage == null || Ships == null)
        {
            HitUs(Vector2.zero);
            return;
        }
        Vector2 from = Stage.FromScreen(Ships.PirateGun), to = Stage.FromScreen(Ships.OnOurs(.5f, .7f));
        Stage.Play(TheirFlightMs, (g, age) => BlockArmadaFxArt.Shell(g, from, to, 30f, age / TheirFlightMs, age, false), () => HitUs(to));
    }

    // Our ball meets theirs halfway.
    private void Block()
    {
        StopAiming();
        nextShot = battle.Played + battle.ShotGap(Random.value);
        BlockArmadaEndScreen.ShotBlocked();
        ScoreManager.instance?.AddScore(BlockArmadaEnemyRules.BlockedPoints);
        if (battle.InDanger) BlockArmadaAlerts.Raise(BlockArmadaAlertRules.Kind.Close);
        if (Stage == null || Ships == null) return;
        Ships.Fire(0, 0f);
        BlockArmadaSound.Play("shotFire");
        Vector2 ours = Stage.FromScreen(Ships.OurGun(0)), theirs = Stage.FromScreen(Ships.PirateGun);
        Vector2 middle = (ours + theirs) * .5f - new Vector2(0f, 24f);
        const float meet = 260f;
        Stage.Play(meet, (g, age) =>
        {
            BlockArmadaFxArt.Shell(g, ours, middle, 6f, age / meet, age, false);
            BlockArmadaFxArt.Shell(g, theirs, middle, 6f, age / meet, age, false);
        }, () =>
        {
            BlockArmadaSound.Play("blocked");
            Stage.Ring(middle, 18f, 0x8dffb0, 240f, 1);
            Stage.Burst(middle, 22, new[] { 0xffffff, 0xffe98f, 0xff8a1f, 0x8c98b0 }, .05f, .14f, 1, 2, 500f, .04f);
            Stage.Text("BLOCKED!", middle - new Vector2(0f, 10f), 10f, 0x8dffb0, 0x0b4a2c, 2, 1000f);
        });
    }

    private void HitUs(Vector2 at)
    {
        if (over) return;
        BlockArmadaSound.Play("shotLand");
        if (Ships != null) Ships.OursHit();
        if (Stage != null)
        {
            Stage.Shake(5f);
            Stage.Burst(at, 22, Splinters, .05f, .14f, 1, 3, 600f, .07f);
            Stage.Ring(at, 24f, 0xffffff, 260f);
            Stage.Text("-1", at - new Vector2(0f, 14f), 12f, 0xff6a6a, 0x4a0a16, 2, 1000f);
        }
        LoseHeart();
    }

    // ---- hearts ----

    /// <summary>A hit on our ship, or a shark's bite.</summary>
    public void LoseHeart()
    {
        if (over) return;
        battle.Lose(1);
        if (Bars != null) Bars.FlashOurs(Red);
        if (BlockArmadaScreenShow.Current != null) BlockArmadaScreenShow.Current.Flash(new Color32(255, 42, 58, 255), 0.35f, 260f);
        if (battle.IsLost) Lost();
    }

    private void Heal(int hearts)
    {
        battle.Heal(hearts);
        if (Bars != null) Bars.FlashOurs(Gold, BlockArmadaClearRules.FirstPopMs + 120f);
    }

    /// <summary>The orca mends our ship whole and spoils the pirates' aim.</summary>
    public void OrcaHelps()
    {
        if (over) return;
        battle.Heal(battle.MostHearts);
        StopAiming();
        nextShot = battle.Played + battle.ShotGap(Random.value);
        if (Bars != null)
        {
            Bars.FlashOurs(Gold);
            Bars.KickHat();
        }
        BlockArmadaSound.Play("fullTime");
    }

    private void Lost()
    {
        over = true;
        StopAiming();
        ShapeDragHandler.InputBlocked = true;
        BlockArmadaSound.Play("over");
        BlockArmadaEndScreen.MarkSunk(true);
        if (Ships != null) Ships.Sink(true);
        DOVirtual.DelayedCall(OfferAfter, () => { if (revive != null) revive.RequestShipRevive(); }).SetId(this).SetLink(gameObject);
    }

    /// <summary>The player took the revive: our ship is afloat again.</summary>
    public void Refloat()
    {
        if (!over) return;
        over = false;
        battle.Heal(BlockArmadaBattle.ReviveHearts);
        nextShot = battle.Played + battle.ShotGap(Random.value);
        ShapeDragHandler.InputBlocked = false;
        BlockArmadaEndScreen.MarkSunk(false);
        if (Ships != null) Ships.Sink(false);
        if (Bars != null) Bars.FlashOurs(Gold);
        BlockArmadaSound.Play("fullTime");
    }

    // A ship that is badly hit smokes.
    private void SmokeOverTheWounded()
    {
        smokeIn -= Time.deltaTime;
        if (smokeIn > 0f || Stage == null || Ships == null) return;
        smokeIn = SmokeEvery;
        if (foeHere && battle.FoeLeft * 2 < battle.FoeMost) Puff(Ships.OnPirates(Random.Range(.4f, .65f), .6f));
        if (battle.Hearts <= 2) Puff(Ships.OnOurs(Random.Range(.4f, .65f), .6f));
    }

    private static void Puff(Vector2 screen) =>
        Stage.Smoke(Stage.FromScreen(screen), new Vector2(Random.Range(-.006f, .006f), -.018f), 2f, 1000f, Random.Range(0, 99), grey: true);
}
