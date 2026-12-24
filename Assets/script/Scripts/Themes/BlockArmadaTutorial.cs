using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Block Armada's tutorial cards in Classic: the first
// time a tile or an enemy shows up, a card drops in to explain it. Tap to go on. The clock and
// the enemies wait while a card is up. Each card is shown once per player. Built by
// BlockArmadaHud. See BlockArmadaTutorialRules.
public class BlockArmadaTutorial : MonoBehaviour
{
    public static BlockArmadaTutorial Current { get; private set; }

    /// <summary>A card, or the first-launch tutorial, is up: the clock and the enemies wait.</summary>
    public static bool Showing => BlockArmadaFirstMove.Showing || (Current != null && Current.card != null);

    public const string SeenPref = "ba_tut_seen";
    private const float TeachDelay = 0.7f;   // the tray settles before its card comes
    // A tap this soon after the card comes does not close it (Remote Config: ba_tutorial_min_show).
    private static float MinShow => GameSettings.GetFloat(RemoteConfigKeys.BaTutorialMinShow);

    private RectTransform root;
    private TMP_FontAsset font;
    private HashSet<string> seen;
    private BlockArmadaTutorialRules.CardQueue queue;
    private float readyAt;

    private RectTransform card;
    private Image tile;
    private Sprite[] tileFrames;
    private TextMeshProUGUI hint;
    private float shownAt;
    private bool blockedInput;

    /// <summary>Asks for a card; it comes once nothing else is going on, if this player has not seen it.</summary>
    public static void Teach(string key)
    {
        if (Current != null) Current.Enqueue(key);
    }

    public static void Teach(BlockArmadaSpecial special) => Teach(BlockArmadaTutorialRules.KeyFor(special));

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
        // Wait for a quiet moment: nothing dragged, no popup, the orca not aiming.
        if (queue.Count == 0 || Time.time < readyAt || root == null || BlockArmadaFirstMove.Showing) return;
        if (Input.GetMouseButton(0) || BlockArmadaFx.PopupShowing() || BlockArmadaOrca.Busy || BlockArmadaEndScreen.Showing) return;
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
        if (!ShapeDragHandler.InputBlocked)
        {
            ShapeDragHandler.InputBlocked = true;
            blockedInput = true;
        }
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
            case BlockArmadaTutorialRules.Skull: return decor.SpecialFrames(BlockArmadaSpecial.Skull);
            case BlockArmadaTutorialRules.Chain: return decor.chainOverlay != null ? new[] { decor.chainOverlay } : null;
            case BlockArmadaTutorialRules.Orca: return decor.orcaFront != null ? new[] { decor.orcaFront } : null;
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
