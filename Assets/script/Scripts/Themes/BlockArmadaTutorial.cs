using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Block Armada's tutorial cards in Classic: the first
// time a tile or an enemy shows up, a card drops in to explain it. Tap to go on. The battle and
// the shark wait while a card is up. Each card is shown once per player. Built by
// BlockArmadaHud. See BlockArmadaTutorialRules.
//
// The save box and the orca are also shown with a finger on the dimmed game (GuideOverlay), once each.
// It also knows what the player has met, so it decides what new may come now: see BlockArmadaPace.
public class BlockArmadaTutorial : MonoBehaviour
{
    public static BlockArmadaTutorial Current { get; private set; }

    /// <summary>A card, a demonstration or the first-launch tutorial is up: the battle waits.</summary>
    public static bool Showing => BlockArmadaFirstMove.Showing || Current != null && (Current.card != null || Current.guide != null);

    public const string SeenPref = "ba_tut_seen";
    private const float TeachDelay = 0.7f;   // the tray settles before its card comes
    // A tap this soon after the card comes does not close it (Remote Config: ba_tutorial_min_show).
    private static float MinShow => GameSettings.GetFloat(RemoteConfigKeys.BaTutorialMinShow);

    private RectTransform root;
    private TMP_FontAsset font;
    private HashSet<string> seen;
    private BlockArmadaTutorialRules.CardQueue queue;
    private float readyAt;
    private BlockArmadaPace pace;
    private readonly List<string> demosDue = new List<string>();
    private GuideOverlay guide;
    private string demo;                     // what the guide is showing

    private RectTransform card;
    private Image tile;
    private Sprite[] tileFrames;
    private TextMeshProUGUI hint;
    private float shownAt;
    private bool blockedInput;

    /// <summary>Asks for a card; it comes once nothing else is going on, if this player has not seen it.</summary>
    public static void Teach(string key)
    {
        if (Current == null) return;
        Came(key);
        Current.Enqueue(key);
    }

    /// <summary>Asks for a card of the battle itself, which every game has: it does not count as a new thing.</summary>
    public static void Tell(string key)
    {
        if (Current != null) Current.Enqueue(key);
    }

    public static void Teach(BlockArmadaSpecial special) => Teach(BlockArmadaTutorialRules.KeyFor(special));

    // ---- what may come now ----

    // Seconds of play: they stand still while a card is up.
    private static float Now => BlockArmadaBattleRun.Current != null ? BlockArmadaBattleRun.Current.Battle.Played : Time.timeSinceLevelLoad;

    /// <summary>Whether this tile or enemy may come now.</summary>
    public static bool MayCome(string key) => Current == null || Current.pace.MayCome(key, Now, ChestDemoDue || OrcaDemoDue);

    /// <summary>It came (Teach says so too).</summary>
    public static void Came(string key)
    {
        if (Current != null && key != null) Current.pace.Came(key, Now);
    }

    /// <summary>A chest may be dealt, and its demonstration will not meet the orca's.</summary>
    public static bool MayDealChest() => Current == null ||
        MayCome(BlockArmadaTutorialRules.Chest) && (Current.seen.Contains(BlockArmadaTutorialRules.ChestDemo) || !OrcaDemoDue);

    /// <summary>The next ORCA letter may be dealt. The last one, which calls her for the first time, waits its turn.</summary>
    public static bool MayDealLetter(int collected)
    {
        if (Current == null) return true;
        if (!MayCome(BlockArmadaTutorialRules.OrcaLetter)) return false;
        return Current.seen.Contains(BlockArmadaTutorialRules.OrcaDemo) || collected < BlockArmadaOrcaRules.Letters - 1 ||
               !ChestDemoDue && Current.pace.Rested(Now);
    }

    /// <summary>The special a tray gets: the one picked, or another if that one may not come now.</summary>
    public static BlockArmadaSpecial Settle(BlockArmadaSpecial picked, bool chestAllowed) => Current == null ? picked :
        Current.pace.Settle(picked, BlockArmadaSpecialRules.Pool(BlockArmadaFeatures.Battle, chestAllowed), Random.value, Now,
            ChestDemoDue || OrcaDemoDue, chestAllowed);

    // A chest is in play, or its box is open, and the player has not been shown the box yet.
    private static bool ChestDemoDue => !Current.seen.Contains(BlockArmadaTutorialRules.ChestDemo) &&
        (InPlay(s => s == BlockArmadaSpecial.Chest) ||
         BlockArmadaHold.Current != null && BlockArmadaHold.Current.IsOpen && BlockArmadaHold.Current.Held == null);

    // The last letter is in play, or the orca is here, and the player has not been shown her yet.
    private static bool OrcaDemoDue
    {
        get
        {
            BlockArmadaOrca orca = BlockArmadaOrca.Current;
            if (orca == null || orca.Used || Current.seen.Contains(BlockArmadaTutorialRules.OrcaDemo)) return false;
            return orca.Ready || orca.Collected >= BlockArmadaOrcaRules.Letters ||
                   orca.Collected == BlockArmadaOrcaRules.Letters - 1 && InPlay(BlockArmadaOrcaRules.IsLetter);
        }
    }

    private static bool InPlay(System.Predicate<BlockArmadaSpecial> which)
    {
        foreach (BlockArmadaSpecialBlock b in FindObjectsByType<BlockArmadaSpecialBlock>(FindObjectsSortMode.None))
            if (which(b.Type)) return true;
        return false;
    }

    // ---- a game left in the middle (SavedGameKeeper) ----

    public static void Save(SavedPirateGame game) { if (Current != null) Current.pace.Save(game); }
    public static void Restore(SavedPirateGame game) { if (Current != null) Current.pace.Restore(game); }

    // ---- the demonstrations ----

    /// <summary>Asks for a demonstration; it comes at the next quiet moment, if this player has not seen it.</summary>
    public static void Demonstrate(string key)
    {
        if (Current == null || Current.seen.Contains(key) || Current.demosDue.Contains(key)) return;
        Current.demosDue.Add(key);
        Current.readyAt = Mathf.Max(Current.readyAt, Time.time + TeachDelay);
    }

    /// <summary>The player tapped the orca's button: there is nothing left to show about it.</summary>
    public static void OrcaTapped()
    {
        if (Current == null) return;
        Current.demosDue.Remove(BlockArmadaTutorialRules.OrcaDemo);
        Current.MarkSeen(BlockArmadaTutorialRules.OrcaDemo);
        if (Current.demo == BlockArmadaTutorialRules.OrcaDemo) Current.Close();
    }

    /// <summary>The player is picking a spot for the orca: the first time, a finger shows how.</summary>
    public static void AimStarted(GridBoard board)
    {
        if (Current == null || board == null || Current.root == null || Current.seen.Contains(BlockArmadaTutorialRules.AimDemo)) return;
        Current.MarkSeen(BlockArmadaTutorialRules.AimDemo);
        Current.demo = BlockArmadaTutorialRules.AimDemo;
        Current.pace.Demonstrated(Now);
        Vector3 a = board.GridToWorld(Vector2Int.zero), b = board.GridToWorld(new Vector2Int(board.Columns - 1, board.Rows - 1));
        Rect area = GuideOverlay.AreaOf(Current.root, new Bounds((a + b) / 2f, new Vector3(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y), 0f)));
        // Nothing is dimmed or covered: the first press on the board aims, and the finger goes.
        Current.guide = GuideOverlay.Open(Current.root, Current.font)
            .Say("PRESS THE BOARD, SLIDE TO AIM, LET GO TO STRIKE", area)
            .Drag(area.min + area.size * 0.25f, area.center);
    }

    private void MarkSeen(string key)
    {
        if (!seen.Add(key)) return;
        PlayerPrefs.SetString(SeenPref, string.Join(",", seen));
        PlayerPrefs.Save();
    }

    // Shows the next demonstration if its moment is here. Returns whether something is due.
    private bool NextDemo()
    {
        if (demosDue.Count == 0) return false;
        string key = demosDue[0];
        if (key == BlockArmadaTutorialRules.ChestDemo)
        {
            BlockArmadaHold hold = BlockArmadaHold.Current;
            if (hold == null || !hold.WaitsForPiece)
            {
                demosDue.RemoveAt(0);
                if (hold != null && hold.Held != null) MarkSeen(key);   // the player found out already
                return false;
            }
            ShowBox(hold);
        }
        else
        {
            BlockArmadaOrca orca = BlockArmadaOrca.Current;
            if (orca == null || !orca.Ready)
            {
                demosDue.RemoveAt(0);
                return false;
            }
            if (!orca.WaitsForTap) return true;      // she is still leaping
            Rect button = GuideOverlay.AreaOf(root, orca.ButtonRect);
            // The button itself can be tapped through the veil; a tap anywhere else goes on with the game.
            OpenGuide(button, true).Say("THE ORCA IS READY! TAP HER BUTTON", button).Tap(button.center);
        }
        demosDue.RemoveAt(0);
        demo = key;
        MarkSeen(key);
        pace.Demonstrated(Now);
        BlockArmadaSound.Play("card");
        return true;
    }

    // A finger takes a piece from the tray to the box.
    private void ShowBox(BlockArmadaHold hold)
    {
        Rect box = GuideOverlay.AreaOf(root, hold.Area), lit = box;
        Vector2 chest = GuideOverlay.PointOf(root, hold.BoxPlace);
        Shape piece = null;
        var tray = FindFirstObjectByType<ShapeTrayManager>();
        if (tray != null)
            foreach (Shape s in tray.GetAvailableShapes())
                if (piece == null || Mathf.Abs(s.transform.position.x - hold.BoxPlace.x) < Mathf.Abs(piece.transform.position.x - hold.BoxPlace.x)) piece = s;
        if (piece != null)
        {
            Rect from = GuideOverlay.AreaOf(root, GuideOverlay.BoundsOf(piece.gameObject));
            lit = Rect.MinMaxRect(Mathf.Min(box.xMin, from.xMin), Mathf.Min(box.yMin, from.yMin), Mathf.Max(box.xMax, from.xMax), Mathf.Max(box.yMax, from.yMax));
            OpenGuide(lit, false).Say("DRAG A PIECE INTO THE CHEST TO SAVE IT FOR LATER", lit).Drag(from.center, chest).Carry(piece.gameObject);
        }
        else OpenGuide(lit, false).Say("DRAG A PIECE INTO THE CHEST TO SAVE IT FOR LATER", lit).Tap(chest);
    }

    private GuideOverlay OpenGuide(Rect lit, bool touchable)
    {
        guide = GuideOverlay.Open(root, font).Light(lit, touchable)
            .CloseOnTap(GameSettings.GetFloat(RemoteConfigKeys.BaDemoMinShow), () => { Close(); BlockArmadaSound.Play("cardClose"); });
        BlockInput();
        return guide;
    }

    private void BlockInput()
    {
        if (ShapeDragHandler.InputBlocked) return;
        ShapeDragHandler.InputBlocked = true;
        blockedInput = true;
    }

    // ---- the cards ----

    public void Init(RectTransform root, TMP_FontAsset font)
    {
        this.root = root;
        this.font = font;
    }

    private void Awake()
    {
        Current = this;
        seen = new HashSet<string>(PlayerPrefs.GetString(SeenPref, "").Split(','));
        seen.Remove("");
        queue = new BlockArmadaTutorialRules.CardQueue(seen);
        pace = new BlockArmadaPace(seen);
    }

    private void Start()
    {
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent += HandleRestart;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        if (GameManager.instance != null) GameManager.instance.OnLevelRestartedEvent -= HandleRestart;
        if (blockedInput) ShapeDragHandler.InputBlocked = false;
    }

    private void Enqueue(string key)
    {
        if (queue.Teach(key)) readyAt = Mathf.Max(readyAt, Time.time + TeachDelay);
    }

    private void HandleRestart(LevelData _)
    {
        queue.Clear();
        demosDue.Clear();
        pace.Reset();
        Close();
    }

    private void Update()
    {
        if (card != null)
        {
            if (tileFrames != null && tileFrames.Length > 0 && tile != null)
                tile.sprite = tileFrames[(int)(Time.unscaledTime / 0.11f) % tileFrames.Length];
            if (hint != null)
                hint.enabled = Time.unscaledTime - shownAt > 0.6f && Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0;
            return;
        }
        if (guide != null)
        {
            // The aiming finger goes once the player presses the board, or cancels.
            if (demo == BlockArmadaTutorialRules.AimDemo && (BlockArmadaOrca.Current == null || !BlockArmadaOrca.Current.WaitsForSpot)) Close();
            return;
        }
        // Wait for a quiet moment: nothing dragged, no popup, the orca not aiming, no other guide.
        if (queue.Count == 0 && demosDue.Count == 0 || GuideOverlay.Showing || BlockArmadaFirstMove.Showing || Time.time < readyAt || root == null) return;
        if (Input.GetMouseButton(0) || BlockArmadaFx.PopupShowing() || BlockArmadaOrca.Busy || BlockArmadaEndScreen.Showing) return;
        if (BlockArmadaBattleRun.Current != null && BlockArmadaBattleRun.Current.Over) return;
        if (NextDemo() || queue.Count == 0) return;
        string key = queue.Next();
        PlayerPrefs.SetString(SeenPref, string.Join(",", seen));
        PlayerPrefs.Save();
        Show(key);
    }

    // ---- the card ----

    private void Show(string key)
    {
        if (!BlockArmadaTutorialRules.Cards.TryGetValue(key, out BlockArmadaTutorialRules.Card c)) return;
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        float k = root.rect.width / 195f;   // canvas units per game pixel

        // A dark veil over the game that takes the tap.
        card = New("BA_TutorialCard", root);
        card.anchorMin = Vector2.zero;
        card.anchorMax = Vector2.one;
        card.offsetMin = card.offsetMax = Vector2.zero;
        card.SetAsLastSibling();
        var veil = card.gameObject.AddComponent<Image>();
        veil.color = new Color(0.01f, 0.07f, 0.15f, 0f);
        veil.raycastTarget = true;
        veil.DOFade(0.6f, 0.22f).SetUpdate(true).SetLink(card.gameObject);
        var click = card.gameObject.AddComponent<CardClick>();
        click.owner = this;

        // The panel, 147 x 160 game px, dropping in from above.
        RectTransform panel = New("Panel", card);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
        panel.sizeDelta = new Vector2(147f, 160f) * k;
        var panelImg = panel.gameObject.AddComponent<Image>();
        panelImg.sprite = decor != null ? decor.panelCard : null;
        panelImg.raycastTarget = false;
        panel.anchoredPosition = new Vector2(0f, root.rect.height * 0.5f + 100f * k);
        panel.DOAnchorPos(Vector2.zero, 0.46f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(panel.gameObject);

        // NEW POWER! or WATCH OUT! across the top edge.
        Sprite badgeSprite = decor == null ? null : c.Good ? decor.badgeNewPower : decor.badgeWatchOut;
        if (badgeSprite != null)
        {
            RectTransform badge = Place(panel, "Badge", 0f, 80f, 140f, 30f, k);
            var img = badge.gameObject.AddComponent<Image>();
            img.sprite = badgeSprite;
            img.raycastTarget = false;
            badge.DOPunchScale(Vector3.one * 0.15f, 0.3f, 5, 0.5f).SetDelay(0.42f).SetUpdate(true).SetLink(badge.gameObject);
        }

        // The tile itself, big, with a glow: green if it helps, red if it hurts.
        RectTransform glow = Place(panel, "Glow", 0f, 28f, 70f, 70f, k);
        var glowImg = glow.gameObject.AddComponent<Image>();
        glowImg.color = c.Good ? new Color(0.55f, 1f, 0.69f, 0.35f) : new Color(1f, 0.42f, 0.42f, 0.35f);
        glowImg.raycastTarget = false;
        glow.localRotation = Quaternion.Euler(0f, 0f, 45f);
        glow.DORotate(new Vector3(0f, 0f, 405f), 6f, RotateMode.FastBeyond360).SetLoops(-1).SetEase(Ease.Linear).SetUpdate(true).SetLink(glow.gameObject);

        RectTransform tileRt = Place(panel, "Tile", 0f, 28f, 57f, 57f, k);
        tile = tileRt.gameObject.AddComponent<Image>();
        tile.preserveAspect = true;
        tile.raycastTarget = false;
        tileFrames = Frames(key, decor);
        tile.sprite = tileFrames != null && tileFrames.Length > 0 ? tileFrames[0] : null;
        tile.enabled = tile.sprite != null;
        tileRt.localScale = Vector3.zero;
        tileRt.DOScale(1f, 0.32f).SetEase(Ease.OutBack).SetDelay(0.22f).SetUpdate(true).SetLink(tileRt.gameObject);

        Text(Place(panel, "Title", 0f, -18f, 130f, 16f, k), c.Title, new Color(1f, 0.91f, 0.56f), 0.3f, false);
        Text(Place(panel, "Body", 0f, -44f, 126f, 34f, k), c.Body, Color.white, 0.2f, true);
        hint = Text(Place(panel, "Hint", 0f, -69f, 110f, 9f, k), "TAP TO CONTINUE", new Color(0.56f, 0.82f, 1f), 0.2f, false);
        hint.enabled = false;

        shownAt = Time.unscaledTime;
        BlockInput();
        BlockArmadaSound.Play("card");
    }

    private static Sprite[] Frames(string key, BlockArmadaDecor decor)
    {
        if (decor == null) return null;
        switch (key)
        {
            case BlockArmadaTutorialRules.Bomb: return decor.SpecialFrames(BlockArmadaSpecial.Bomb);
            case BlockArmadaTutorialRules.Anchor: return decor.SpecialFrames(BlockArmadaSpecial.Anchor);
            case BlockArmadaTutorialRules.Tide: return decor.SpecialFrames(BlockArmadaSpecial.Tide);
            case BlockArmadaTutorialRules.Star: return decor.SpecialFrames(BlockArmadaSpecial.Star);
            case BlockArmadaTutorialRules.Hourglass: return decor.SpecialFrames(BlockArmadaSpecial.Hourglass);
            case BlockArmadaTutorialRules.Chest: return decor.SpecialFrames(BlockArmadaSpecial.Chest);
            case BlockArmadaTutorialRules.OrcaLetter: return decor.SpecialFrames(BlockArmadaSpecial.OrcaA1);
            case BlockArmadaTutorialRules.Shark: return decor.SpecialFrames(BlockArmadaSpecial.Shark);
            case BlockArmadaTutorialRules.Battle: return decor.heroShip;
            case BlockArmadaTutorialRules.Shot: return decor.SpecialFrames(BlockArmadaSpecial.Skull);
            default: return null;
        }
    }

    private static RectTransform New(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    // A child centred at (x, y) game px from the panel's centre (y up), w x h game px.
    private static RectTransform Place(RectTransform panel, string name, float x, float y, float w, float h, float k)
    {
        RectTransform rt = New(name, panel);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h) * k;
        rt.anchoredPosition = new Vector2(x, y) * k;
        return rt;
    }

    private TextMeshProUGUI Text(RectTransform rt, string s, Color color, float outline, bool wrap)
    {
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = s;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.enableAutoSizing = true;
        t.fontSizeMin = 4f;
        t.fontSizeMax = 200f;
        t.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.outlineWidth = outline;
        t.outlineColor = new Color32(6, 20, 42, 255);
        return t;
    }

    private void Tap()
    {
        if (card == null || Time.unscaledTime - shownAt < MinShow) return;
        Close();
        BlockArmadaSound.Play("cardClose");
    }

    private void Close()
    {
        if (guide != null) guide.Close();
        guide = null;
        demo = null;
        if (card != null) Destroy(card.gameObject);
        card = null;
        tile = null;
        hint = null;
        tileFrames = null;
        if (blockedInput)
        {
            ShapeDragHandler.InputBlocked = false;
            blockedInput = false;
        }
        readyAt = Time.time + 0.3f;   // a breath before the next card
    }

    // The veil passes its taps to the card.
    private class CardClick : MonoBehaviour, IPointerClickHandler
    {
        public BlockArmadaTutorial owner;
        public void OnPointerClick(PointerEventData eventData) => owner?.Tap();
    }
}
