using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Adventure lobby in Block Armada's look, graphics only: the underwater background, the
// home square for the back arrow, the ADVENTURE title in a HUD box, the level grid on a panel
// with each level as a board piece (a gold gem when finished, a cyan gem with the gold star for
// the one to play, an empty slot with a lock when locked), and a green PLAY pill. Every button,
// label and level keeps its own logic; only what they look like changes. Started by
// LobbyLevelManager (its useBlockArmada switch).
public class BlockArmadaLobby : MonoBehaviour
{
    private static readonly Rect FullRect = new Rect(0f, 0f, BlockArmadaLayout.W, BlockArmadaLayout.H);
    private static readonly Rect HomeRect = new Rect(5f, 5f, 26f, 29f);         // as in the game's HUD
    private static readonly Rect TitleRect = new Rect(38f, 6.5f, 120f, 26f);
    private const float PanelPad = 7f;                                           // game px around the grid

    private static readonly Color Gold = new Color(1f, 0.85f, 0.29f);
    private static readonly Color LockedText = new Color(0.66f, 0.8f, 0.96f, 0.85f);

    private BlockArmadaDecor decor;
    private LobbyLevelCell[] cells;
    private RectTransform pointer;
    private Image background, back, titleBox, panel;
    private TextMeshProUGUI title;
    private RectTransform grid;
    private Vector2Int laidOutFor;
    private int framesSinceBuild;
    private readonly HashSet<Object> styled = new HashSet<Object>();

    private static readonly FieldInfo NumberField = Field("levelNumberText");
    private static readonly FieldInfo LockedField = Field("lockedOverlay");
    private static readonly FieldInfo StaticCoverField = Field("staticCover");
    private static readonly FieldInfo CoverField = Field("coverInstance");

    private static FieldInfo Field(string name) =>
        typeof(LobbyLevelCell).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);

    public static void Attach(LobbyLevelCell[] cells, RectTransform pointer)
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        if (decor == null || cells == null || cells.Length == 0) return;
        var skin = new GameObject("BlockArmadaLobby").AddComponent<BlockArmadaLobby>();
        skin.decor = decor;
        skin.cells = cells;
        skin.pointer = pointer;
        // Only the look: whatever goes wrong here must not stop the lobby's own setup.
        try { skin.Build(); }
        catch (System.Exception e) { Debug.LogException(e); }
    }

    private void Build()
    {
        // The background: the underwater sea of the game screen.
        GameObject bgCanvas = GameObject.Find("BackgroundCanvas");
        background = bgCanvas != null ? bgCanvas.GetComponentInChildren<Image>(true) : null;
        if (background != null && decor.lobbyBackground != null)
        {
            background.sprite = decor.lobbyBackground;
            background.color = Color.white;
            background.type = Image.Type.Simple;
            background.preserveAspect = false;
        }

        // Back: the home square, as in the game's HUD (it still goes back to the menu).
        GameObject backGo = GameObject.Find("back");
        back = backGo != null ? backGo.GetComponent<Image>() : null;
        if (back != null && decor.homeButton != null)
        {
            back.sprite = decor.homeButton;
            back.color = Color.white;
            back.type = Image.Type.Simple;
            back.preserveAspect = false;
        }

        // The title in a HUD box, gold with a dark outline.
        GameObject titleGo = GameObject.Find("advanturtext");
        title = titleGo != null ? titleGo.GetComponent<TextMeshProUGUI>() : null;
        if (title != null && decor.hudBox != null)
        {
            titleBox = BlockArmadaLayout.MakeImage(title.transform.parent, "BA_TitleBox", decor.hudBox);
            titleBox.transform.SetSiblingIndex(title.transform.GetSiblingIndex());
            title.text = "ADVENTURE";
            BlockArmadaPopupSkin.Text(title, null, Gold, 0.25f);
            title.enableAutoSizing = true;
            title.fontSizeMin = 8f;
            title.fontSizeMax = 200f;
            title.alignment = TextAlignmentOptions.Center;
            title.margin = Vector4.zero;
        }

        // The grid sits on the pause panel's art, behind the cells.
        grid = cells[0] != null ? cells[0].transform.parent as RectTransform : null;
        if (grid != null && decor.panelPause != null)
        {
            panel = BlockArmadaLayout.MakeImage(grid.parent, "BA_LevelPanel", decor.panelPause);
            panel.transform.SetSiblingIndex(grid.GetSiblingIndex());
            var gridImage = grid.GetComponent<Image>();
            if (gridImage != null) gridImage.color = Color.clear;
        }

        // The star that marks the level to play: Block Armada's gold star, on the piece's corner.
        if (pointer != null && decor.starIcon != null)
        {
            var star = pointer.GetComponent<Image>();
            if (star != null)
            {
                star.sprite = decor.starIcon;
                star.color = Color.white;
                star.preserveAspect = true;
                star.raycastTarget = false;
            }
        }

        SkinPlayButton();
        FindGift();
    }

    // PLAY: the green pill with the play icon; its label (Level N) stays as the lobby writes it.
    private void SkinPlayButton()
    {
        GameObject play = GameObject.Find("playimage");
        var img = play != null ? play.GetComponent<Image>() : null;
        if (img == null || decor.buttonGreen == null) return;
        img.sprite = decor.buttonGreen;
        img.color = Color.white;
        var label = play.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null)
        {
            BlockArmadaPopupSkin.Text(label, null, Color.white, 0.25f);
            label.alignment = TextAlignmentOptions.Center;
            var lrt = label.rectTransform;
            lrt.anchorMin = new Vector2(0.24f, 0.2f);
            lrt.anchorMax = new Vector2(0.9f, 0.8f);
            lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            label.enableAutoSizing = true;
            label.fontSizeMin = 8f;
            label.fontSizeMax = 200f;
        }
        if (decor.iconPlay != null)
        {
            Image icon = BlockArmadaLayout.MakeImage(play.transform, "BA_PlayIcon", decor.iconPlay);
            icon.preserveAspect = true;
            var rt = icon.rectTransform;
            rt.anchorMin = new Vector2(0.1f, 0.3f);
            rt.anchorMax = new Vector2(0.2f, 0.7f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
        playImage = img;
    }

    private Image playImage;

    // The bar with PLAY hangs a fixed way down from the top, which is past the bottom of a short
    // screen (16:9): there it moves up until the pill is all in.
    private const float PlayMargin = 5f;                                         // game px

    private static void KeepOnScreen(RectTransform pill)
    {
        var bar = pill.parent != null ? pill.parent.parent as RectTransform : null;
        var root = (RectTransform)pill.GetComponentInParent<Canvas>(true).rootCanvas.transform;
        if (bar == null || bar == root) return;
        var corners = new Vector3[4];
        pill.GetWorldCorners(corners);
        float under = root.rect.yMin + PlayMargin * root.rect.width / BlockArmadaLayout.W - root.InverseTransformPoint(corners[0]).y;
        if (under > 0f) bar.anchoredPosition += new Vector2(0f, under);
    }

    private void Layout()
    {
        laidOutFor = new Vector2Int(Screen.width, Screen.height);
        if (background != null) BlockArmadaLayout.Place(background.rectTransform, FullRect);
        if (back != null) BlockArmadaLayout.Place(back.rectTransform, HomeRect);
        if (titleBox != null)
        {
            BlockArmadaLayout.Place(titleBox.rectTransform, TitleRect);
            BlockArmadaPopupSkin.Slice(titleBox, 5f);
            BlockArmadaLayout.Place(title.rectTransform, new Rect(TitleRect.x + 6f, TitleRect.y + 4f, TitleRect.width - 12f, TitleRect.height - 9f));
        }
        if (playImage != null)
        {
            // The pill keeps its place and width; its ends are drawn at Block Armada's scale.
            BlockArmadaPopupSkin.Slice(playImage, 6f);
            KeepOnScreen(playImage.rectTransform);
        }
        PlacePanel();
        giftLaidOut = false;
    }

    // ---- the daily gift ----
    // Once a day the lobby gives a few levels ahead ("+N bonus"). Its card becomes a Block Armada
    // panel with a green DAILY GIFT! badge, the open treasure chest, the +N in gold and BONUS
    // LEVELS under it, on a navy veil. Sizes in game px; the card is centred where it was.
    private static readonly Vector2 GiftCard = new Vector2(140f, 112f);

    private Image giftCard, giftBadge;

    private GameObject giftRoot;
    private TextMeshProUGUI giftReward;
    private bool giftSkinned;

    private void FindGift()
    {
        var gift = FindFirstObjectByType<GiftPopupController>(FindObjectsInactive.Include);
        if (gift == null) return;
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        giftRoot = typeof(GiftPopupController).GetField("popupRoot", flags)?.GetValue(gift) as GameObject;
        giftReward = typeof(GiftPopupController).GetField("rewardText", flags)?.GetValue(gift) as TextMeshProUGUI;
    }

    // Done the first time the gift shows: TMP texts cannot be styled before they have been active.
    private void SkinGift()
    {
        if (giftSkinned || giftRoot == null || giftReward == null || !giftRoot.activeInHierarchy) return;
        giftSkinned = true;
        if (decor.panelPause == null) return;
        GameObject root = giftRoot;
        TextMeshProUGUI reward = giftReward;

        var veil = root.GetComponent<Image>();
        if (veil != null) veil.color = new Color(0.01f, 0.07f, 0.15f, 0.72f);

        giftCard = reward.transform.parent != null ? reward.transform.parent.GetComponent<Image>() : null;
        if (giftCard == null) return;
        giftCard.sprite = decor.panelPause;
        giftCard.color = Color.white;

        TextMeshProUGUI caption = null;
        foreach (TextMeshProUGUI t in giftCard.GetComponentsInChildren<TextMeshProUGUI>(true))
            if (t != reward) caption = t;

        if (decor.dockChestOpen != null)
        {
            Image chest = BlockArmadaLayout.MakeImage(giftCard.transform, "BA_GiftChest", decor.dockChestOpen);
            chest.preserveAspect = true;
            Fit(chest.rectTransform, new Rect(48f, 16f, 44f, 36f));
        }

        BlockArmadaPopupSkin.Text(reward, null, Gold, 0.25f);
        reward.alignment = TextAlignmentOptions.Center;
        reward.enableAutoSizing = true;
        reward.fontSizeMin = 8f;
        reward.fontSizeMax = 300f;
        Fit(reward.rectTransform, new Rect(20f, 52f, 100f, 32f));

        if (caption != null)
        {
            caption.text = "BONUS LEVELS";
            BlockArmadaPopupSkin.Text(caption, null, new Color32(191, 233, 255, 255), 0.2f);
            caption.alignment = TextAlignmentOptions.Center;
            caption.enableAutoSizing = true;
            caption.fontSizeMin = 6f;
            caption.fontSizeMax = 200f;
            Fit(caption.rectTransform, new Rect(14f, 86f, 112f, 13f));
        }

        if (decor.buttonGreen != null)
        {
            giftBadge = BlockArmadaLayout.MakeImage(giftCard.transform, "BA_GiftBadge", decor.buttonGreen);
            Fit(giftBadge.rectTransform, new Rect(30f, -9f, 80f, 20f));
            var label = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.transform.SetParent(giftBadge.transform, false);
            label.font = reward.font;
            label.text = "DAILY GIFT!";
            label.raycastTarget = false;
            BlockArmadaPopupSkin.Text(label, null, Color.white, 0.25f);
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 6f;
            label.fontSizeMax = 200f;
            var lrt = label.rectTransform;
            lrt.anchorMin = new Vector2(0.08f, 0.18f);
            lrt.anchorMax = new Vector2(0.92f, 0.82f);
            lrt.offsetMin = lrt.offsetMax = Vector2.zero;
        }
    }

    // Canvas units per game px on the card's canvas.
    private float GiftScale()
    {
        var root = (RectTransform)giftCard.canvas.rootCanvas.transform;
        return root.rect.width / BlockArmadaLayout.W;
    }

    // Places a child of the card at a rect given in card game px (from its top left).
    private void Fit(RectTransform rt, Rect r)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.localScale = Vector3.one;
        giftFits.Add((rt, r));
    }

    private readonly List<(RectTransform rt, Rect r)> giftFits = new List<(RectTransform, Rect)>();

    private bool giftLaidOut;

    private void LayoutGift()
    {
        if (giftLaidOut || giftCard == null || !giftCard.isActiveAndEnabled || giftCard.canvas == null) return;
        giftLaidOut = true;
        float k = GiftScale();
        var card = giftCard.rectTransform;
        card.anchorMin = card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.localScale = Vector3.one;   // the old card was a 100 x 100 square stretched by its scale
        card.anchoredPosition = Vector2.zero;
        card.sizeDelta = GiftCard * k;
        BlockArmadaPopupSkin.Slice(giftCard, 8f);
        foreach (var (rt, r) in giftFits)
        {
            rt.anchoredPosition = new Vector2(r.x, -r.y) * k;
            rt.sizeDelta = r.size * k;
        }
        if (giftBadge != null) BlockArmadaPopupSkin.Slice(giftBadge, 5f);
    }

    // The panel follows the cells (the grid lays them out itself), with a margin all round.
    private void PlacePanel()
    {
        if (panel == null) return;
        Vector3 min = new Vector3(float.MaxValue, float.MaxValue), max = new Vector3(float.MinValue, float.MinValue);
        var parent = (RectTransform)panel.transform.parent;
        var corners = new Vector3[4];
        foreach (LobbyLevelCell cell in cells)
        {
            if (cell == null || !cell.gameObject.activeInHierarchy) continue;
            ((RectTransform)cell.transform).GetWorldCorners(corners);
            foreach (Vector3 c in corners)
            {
                Vector3 p = parent.InverseTransformPoint(c);
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
            }
        }
        if (min.x > max.x) return;
        var root = (RectTransform)panel.canvas.rootCanvas.transform;
        float pad = PanelPad * root.rect.width / BlockArmadaLayout.W * root.localScale.x / Mathf.Max(0.0001f, parent.lossyScale.x);
        var rt = panel.rectTransform;
        rt.anchorMin = rt.anchorMax = parent.pivot;
        rt.pivot = Vector2.zero;
        rt.localScale = Vector3.one;
        rt.anchoredPosition = new Vector2(min.x - pad, min.y - pad);
        rt.sizeDelta = new Vector2(max.x - min.x + 2f * pad, max.y - min.y + 2f * pad);
        BlockArmadaPopupSkin.Slice(panel, 8f);
    }

    // Each frame: the cells change with the lobby (re-windowed levels, covers flying in after a
    // gift), so their look is set again; it only touches what differs.
    private void LateUpdate()
    {
        if (decor == null) return;
        if (framesSinceBuild++ < 5 || laidOutFor.x != Screen.width || laidOutFor.y != Screen.height)
            Layout();

        foreach (LobbyLevelCell cell in cells)
            if (cell != null) SkinCell(cell);
        SkinGift();
        LayoutGift();

        if (pointer != null && pointer.parent is RectTransform cellRt && cellRt.GetComponent<LobbyLevelCell>() != null)
        {
            // On the piece's top right corner, a little over half a piece across.
            pointer.anchorMin = pointer.anchorMax = Vector2.one;
            pointer.pivot = new Vector2(0.5f, 0.5f);
            pointer.anchoredPosition = new Vector2(-0.12f, -0.12f) * cellRt.rect.width;
            float s = cellRt.rect.width * 0.55f;
            pointer.sizeDelta = new Vector2(s, s);
            pointer.SetAsLastSibling();
        }
    }

    // A small lock on a locked piece's corner (made once per cell, shown while locked).
    private readonly Dictionary<LobbyLevelCell, Image> locks = new Dictionary<LobbyLevelCell, Image>();

    private void SetLock(LobbyLevelCell cell, bool locked)
    {
        if (decor.iconLock == null) return;
        if (!locks.TryGetValue(cell, out Image icon))
        {
            if (!locked) return;
            icon = BlockArmadaLayout.MakeImage(cell.transform, "BA_Lock", decor.iconLock);
            icon.preserveAspect = true;
            var rt = icon.rectTransform;
            rt.anchorMin = new Vector2(0.64f, 0.08f);
            rt.anchorMax = new Vector2(0.92f, 0.4f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            locks[cell] = icon;
        }
        if (icon.gameObject.activeSelf != locked) icon.gameObject.SetActive(locked);
        if (locked) icon.transform.SetAsLastSibling();
    }

    private void SkinCell(LobbyLevelCell cell)
    {
        var lockedOverlay = LockedField?.GetValue(cell) as Image;
        var staticCover = StaticCoverField?.GetValue(cell) as GameObject;
        var cover = CoverField?.GetValue(cell) as GameObject;
        var number = NumberField?.GetValue(cell) as TextMeshProUGUI;
        if (number == null) number = cell.GetComponentInChildren<TextMeshProUGUI>(true);

        // The lobby's cells have no locked overlay of their own, so the state comes from the progress.
        int highest = PlayerManeger.instance != null ? PlayerManeger.instance.PlayerProgress.HighestUnlockedLevel : int.MaxValue;
        bool locked = cell.LevelIndex > highest || (lockedOverlay != null && lockedOverlay.gameObject.activeSelf);
        bool done = !locked && (cell.LevelIndex < highest || cover != null || (staticCover != null && staticCover.activeSelf));
        SetLock(cell, locked);

        var bg = cell.GetComponent<Image>();
        if (bg != null)
        {
            Sprite want = locked ? decor.lobbySlot : done ? decor.lobbyGemDone : decor.lobbyGemCurrent;
            if (want != null && bg.sprite != want)
            {
                bg.sprite = want;
                bg.type = Image.Type.Simple;
                bg.preserveAspect = true;
                bg.color = Color.white;
            }
        }

        // Locked: a small lock in the corner instead of the dark veil.
        if (lockedOverlay != null && decor.iconLock != null && lockedOverlay.sprite != decor.iconLock)
        {
            lockedOverlay.sprite = decor.iconLock;
            lockedOverlay.color = new Color(1f, 1f, 1f, 0.9f);
            lockedOverlay.preserveAspect = true;
            lockedOverlay.type = Image.Type.Simple;
            lockedOverlay.raycastTarget = false;
            var rt = lockedOverlay.rectTransform;
            rt.anchorMin = new Vector2(0.62f, 0.06f);
            rt.anchorMax = new Vector2(0.94f, 0.42f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // Finished: the cover that flies in is the gold gem itself.
        if (cover != null && styled.Add(cover))
        {
            Image[] imgs = cover.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < imgs.Length; i++)
            {
                if (i == 0 && decor.lobbyGemDone != null)
                {
                    imgs[i].sprite = decor.lobbyGemDone;
                    imgs[i].color = Color.white;
                    imgs[i].type = Image.Type.Simple;
                    imgs[i].preserveAspect = true;
                }
                else imgs[i].enabled = false;
            }
            foreach (Graphic g in cover.GetComponentsInChildren<TMP_Text>(true)) g.enabled = false;
        }

        if (number != null)
        {
            if (styled.Add(number))
            {
                number.outlineWidth = 0.25f;
                number.outlineColor = new Color32(6, 20, 42, 255);
            }
            Color c = locked ? LockedText : Color.white;
            if (number.color != c) number.color = c;
            if (cover != null && number.transform.GetSiblingIndex() < cover.transform.GetSiblingIndex())
                number.transform.SetAsLastSibling();   // the number stays readable on the gem
        }
    }
}
