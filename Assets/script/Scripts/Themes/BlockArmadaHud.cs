using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Block Armada top bar, laid over the game's own HUD elements:
//   [home] [star  score] [BEST  best] [settings]
// and a coin box between the two ships. It moves and restyles the existing
// objects (the back button, the score texts, the coins text, the settings
// button) instead of replacing them, so every script that drives them keeps
// working. Positions are in Block Armada game pixels (the screen is 195 wide).
// ThemeManager adds this only while the Block Armada themes are on.
public class BlockArmadaHud : MonoBehaviour
{
    [System.Serializable]
    public class Refs
    {
        public RectTransform backButton;
        public RectTransform settingsButton;
        public TextMeshProUGUI scoreText;
        public TextMeshProUGUI bestText;
        public TextMeshProUGUI coinsText;
        public Image oldCoinImage;
        [Tooltip("Adventure's goal counters; each gets its own box in the top row.")]
        public AdventureTargetUI adventureTargets;
    }

    private static readonly Rect GoalsRow = new Rect(35f, 7f, 132f, 25f);   // where score and best sit in Classic
    private const float GoalGap = 3f, GoalMaxWidth = 42f;

    private AdventureTargetUI.TargetUIItem[] goalItems;
    private readonly System.Collections.Generic.List<Placed> goalPlaced = new System.Collections.Generic.List<Placed>();
    private int goalsSignature = -1;

    private const float ScreenW = 195f;

    private static readonly Rect HomeRect = new Rect(5f, 5f, 26f, 29f);
    private static readonly Rect ScoreRect = new Rect(35f, 7f, 64f, 25f);
    private static readonly Rect BestRect = new Rect(103f, 7f, 64f, 25f);
    private static readonly Rect SettingsRect = new Rect(169f, 5f, 23f, 29f);
    private static readonly Rect CoinsRect = new Rect(74f, 36f, 50f, 20f);

    private static readonly Color Gold = new Color(1f, 0.84f, 0.35f, 1f);

    private struct Placed { public RectTransform rt; public Rect rect; public bool center; }
    private readonly System.Collections.Generic.List<Placed> placed = new System.Collections.Generic.List<Placed>();
    private Vector2Int laidOutFor;

    public static BlockArmadaHud Attach(Refs refs)
    {
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        if (refs == null || decor == null) return null;

        var hud = new GameObject("BlockArmadaHud").AddComponent<BlockArmadaHud>();
        hud.Build(refs, decor);
        return hud;
    }

    private void Build(Refs r, BlockArmadaDecor decor)
    {
        // The pixel font first: everything built below takes its font from the score text.
        BlockArmadaPixelFont.Use(r.scoreText);
        BlockArmadaPixelFont.Use(r.bestText);
        BlockArmadaPixelFont.Use(r.coinsText);

        // The first game after installing, in every mode: a finger shows how to place a piece.
        BlockArmadaFirstMove.AttachIfNew(gameObject);

        // The shine that rolls over the gems on the board.
        gameObject.AddComponent<BlockArmadaGemShine>();

        // Pirate mode's effects: cannon shots along the cleared lines, points, big words, and the
        // lights on the screen, the board and the tray.
        if (BlockArmadaFeatures.InPirate) BlockArmadaLayout.ShowTrueColors(Camera.main);
        if (BlockArmadaFeatures.InPirate && r.scoreText != null)
        {
            RectTransform root = CanvasRoot(r.scoreText.transform);
            gameObject.AddComponent<BlockArmadaClearFx>().Init(root);
            gameObject.AddComponent<BlockArmadaStage>().Init(root);
            gameObject.AddComponent<BlockArmadaPoints>().Init(root, r.scoreText.rectTransform);
            gameObject.AddComponent<BlockArmadaBigWords>().Init(root);
            gameObject.AddComponent<BlockArmadaScreenShow>().Init(root);
            gameObject.AddComponent<BlockArmadaBoardShow>();
            gameObject.AddComponent<BlockArmadaTrayShow>();
        }
        // The plain Classic takes only the shots along the cleared lines and what they earned.
        else if (BlockArmadaFeatures.InClassic && r.scoreText != null)
        {
            RectTransform root = CanvasRoot(r.scoreText.transform);
            gameObject.AddComponent<BlockArmadaClearFx>().Init(root);
            gameObject.AddComponent<BlockArmadaPoints>().Init(root, r.scoreText.rectTransform);
        }

        // Home: the back button wears the home square; its arrow is hidden.
        if (r.backButton != null && decor.homeButton != null)
        {
            var img = r.backButton.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = decor.homeButton;
                img.color = Color.white;
                img.preserveAspect = false;
            }
            for (int i = 0; i < r.backButton.childCount; i++)
                r.backButton.GetChild(i).gameObject.SetActive(false);
            Track(r.backButton, HomeRect);
        }

        // Score: a box with the star, the number on its right.
        if (r.scoreText != null)
        {
            RectTransform box = MakeBox(CanvasRoot(r.scoreText.transform), "BA_ScoreBox", decor.hudBox, ScoreRect,
                                        r.scoreText.transform.parent);
            RectTransform star = MakeIcon(box, "Star", decor.starIcon, new Rect(4f, 6f, 13.5f, 12f), ScoreRect);
            FitText(r.scoreText, box, 19f, 4f, Color.white);
            // Pirate mode: stars from the cleared gems fly there, and the number runs.
            if (BlockArmadaFeatures.InPirate)
                gameObject.AddComponent<BlockArmadaScoreStars>().Init(CanvasRoot(box), r.scoreText, star);
        }

        // Timer on (Classic): the clock takes the best box's place, as in Block Armada's top bar,
        // and the time bar goes on the board's top edge. The best score is still kept, just not shown.
        bool timed = BlockArmadaFeatures.Timer && r.bestText != null;
        if (timed)
        {
            BuildTimer(r, decor);
        }
        // Best: a box with a small BEST label and the number.
        else if (r.bestText != null)
        {
            RectTransform box = MakeBox(CanvasRoot(r.bestText.transform), "BA_BestBox", decor.hudBox, BestRect,
                                        r.bestText.transform.parent);
            var label = new GameObject("BestLabel", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(box, false);
            label.font = r.bestText.font;
            label.text = "BEST";
            label.color = Gold;
            label.raycastTarget = false;
            FitText(label, box, 5f, 64f - 22f, Gold);
            FitText(r.bestText, box, 26f, 5f, Color.white);
        }

        // Coins: their own box between the ships, coin icon on the left.
        if (r.coinsText != null && timed)
        {
            r.coinsText.gameObject.SetActive(false);
            if (r.oldCoinImage != null) r.oldCoinImage.enabled = false;
        }
        else if (r.coinsText != null)
        {
            RectTransform box = MakeBox(CanvasRoot(r.coinsText.transform), "BA_CoinsBox", decor.hudBox, CoinsRect, null);
            MakeIcon(box, "Coin", decor.coinIcon, new Rect(4f, 3f, 14f, 14f), CoinsRect);
            FitText(r.coinsText, box, 20f, 4f, Color.white);
            if (r.oldCoinImage != null) r.oldCoinImage.enabled = false;
        }

        // Settings: same button, as a ship's wheel on the home button's square.
        if (r.settingsButton != null)
        {
            var img = r.settingsButton.GetComponent<Image>();
            if (img != null && decor.settingsButton != null)
            {
                img.sprite = decor.settingsButton;
                img.color = Color.white;
                img.preserveAspect = false;
            }
            Track(r.settingsButton, SettingsRect);
        }

        if (r.adventureTargets != null)
            BuildGoals(r.adventureTargets, decor);

        // Enemies (Classic): the pirates and the shark.
        if (BlockArmadaFeatures.Enemies && r.scoreText != null)
            gameObject.AddComponent<BlockArmadaEnemies>();

        // The orca (Classic, orca switch): the ORC plaque and her button between the ships.
        if (BlockArmadaFeatures.Orca && r.scoreText != null)
            BuildOrca(r, decor);

        // Special tile effects and sounds (Classic, with special tiles, chest or orca on).
        if ((BlockArmadaFeatures.SpecialTiles || BlockArmadaFeatures.ChestHold || BlockArmadaFeatures.Orca) && r.scoreText != null)
            gameObject.AddComponent<BlockArmadaSpecialFx>();

        // The Adventure popups get Block Armada's look (graphics only).
        if (r.scoreText != null)
        {
            BlockArmadaPopupSkin.SkinAll(r.scoreText.font);
            BlockArmadaReviveSkin.Attach(FindFirstObjectByType<ReviveManager>(FindObjectsInactive.Include), r.scoreText.font);
        }

        // The gear: Pirate mode gets the pause and end screens; every other mode the settings panel in the
        // same look (graphics only).
        // (Adventure hides the score texts, so their canvas can't be found from them; the gear is always there.)
        if (r.scoreText != null)
        {
            RectTransform gearRoot = CanvasRoot(r.scoreText.transform);
            if (gearRoot == null && r.settingsButton != null) gearRoot = CanvasRoot(r.settingsButton);
            gameObject.AddComponent<BlockArmadaEndScreen>().Init(gearRoot, r.scoreText.font,
                settingsOnly: !BlockArmadaFeatures.PauseEndScreen);
        }

        // Tutorial cards (Classic, tutorial cards switch): the first time each tile or enemy shows up.
        if (BlockArmadaFeatures.TutorialCards && r.scoreText != null)
            gameObject.AddComponent<BlockArmadaTutorial>().Init(CanvasRoot(r.scoreText.transform), r.scoreText.font);

        // Alert banners (Classic, alert banners switch): CLOSING IN!, CLOSE CALL!, ORCA IS HERE!.
        if (BlockArmadaFeatures.Alerts && r.scoreText != null)
            gameObject.AddComponent<BlockArmadaAlerts>().Init(CanvasRoot(r.scoreText.transform), r.scoreText.font);

        // Treasure chest and save box (Classic, chest and hold switch).
        if (BlockArmadaFeatures.ChestHold)
            gameObject.AddComponent<BlockArmadaHold>().Init(r.scoreText != null ? r.scoreText.font : null);

        Layout();
    }

    private static readonly Rect OrcaPlaqueRect = new Rect(80f, 30f, 67f, 18f);
    private static readonly Rect OrcaButtonRect = new Rect(36f, 32f, 80f, 26f);     // beside the home button

    private void BuildOrca(Refs r, BlockArmadaDecor decor)
    {
        RectTransform root = CanvasRoot(r.scoreText.transform);
        RectTransform plaque = MakeBox(root, "BA_OrcaPlaque", decor.hudBox, OrcaPlaqueRect, null);
        RectTransform button = MakeBox(root, "BA_OrcaButton", decor.buttonRed, OrcaButtonRect, null);
        gameObject.AddComponent<BlockArmadaOrca>().Init(root, plaque, button, r.scoreText.font);
    }

    private void BuildTimer(Refs r, BlockArmadaDecor decor)
    {
        RectTransform root = CanvasRoot(r.bestText.transform);

        // The clock: a box with the clock icon and m:ss.
        RectTransform box = MakeBox(root, "BA_ClockBox", decor.hudBox, BestRect, r.bestText.transform.parent);
        MakeIcon(box, "Clock", decor.clockIcon, new Rect(5f, 7f, 10f, 11f), BestRect);
        var clockText = new GameObject("ClockText", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        clockText.font = r.bestText.font;
        clockText.raycastTarget = false;
        FitText(clockText, box, 17f, 5f, Color.white);
        r.bestText.gameObject.SetActive(false);

        // The time bar lies on the board's top edge.
        gameObject.AddComponent<BlockArmadaTimeBar>().Init(root, decor.pirateHat, decor.pirateHatDanger);

        gameObject.AddComponent<BlockArmadaTimer>().Init(clockText, root, r.bestText.font);
        gameObject.AddComponent<BlockArmadaStuck>();
    }

    // Adventure's goal counters: each one in a box (icon left, count right).
    // Their roots stay the same objects, so the counting, the punch and the
    // symbols flying into the icons keep working.
    private void BuildGoals(AdventureTargetUI targets, BlockArmadaDecor decor)
    {
        goalItems = targets.ManualItems;
        if (goalItems == null) return;

        foreach (var item in goalItems)
        {
            if (item == null || item.Root == null) continue;

            // The holder arranged the counters itself; from now on we place them.
            var group = item.Root.parent != null ? item.Root.parent.GetComponent<LayoutGroup>() : null;
            if (group != null) group.enabled = false;

            // Hide the old backgrounds, keep the icon and the count.
            for (int i = 0; i < item.Root.childCount; i++)
            {
                Transform child = item.Root.GetChild(i);
                bool keep = (item.Icon != null && child == item.Icon.transform) ||
                            (item.CountText != null && child == item.CountText.transform);
                if (!keep) child.gameObject.SetActive(false);
            }

            var box = new GameObject("BA_GoalBox", typeof(RectTransform), typeof(Image));
            var boxRt = (RectTransform)box.transform;
            boxRt.SetParent(item.Root, false);
            boxRt.SetAsFirstSibling();
            boxRt.anchorMin = Vector2.zero;
            boxRt.anchorMax = Vector2.one;
            boxRt.offsetMin = boxRt.offsetMax = Vector2.zero;
            var img = box.GetComponent<Image>();
            img.sprite = decor.hudBox;
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;

            if (item.Icon != null)
            {
                RectTransform icon = item.Icon.rectTransform;
                icon.anchorMin = new Vector2(0f, 0.2f);
                icon.anchorMax = new Vector2(0f, 0.8f);
                icon.pivot = new Vector2(0f, 0.5f);
                item.Icon.preserveAspect = true;
            }
            if (item.CountText != null)
            {
                RectTransform text = item.CountText.rectTransform;
                text.SetParent(item.Root, false);
                var tmp = item.CountText;
                BlockArmadaPixelFont.Use(tmp);
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = 4f;
                tmp.fontSizeMax = 200f;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.margin = Vector4.zero;
                tmp.enableVertexGradient = false;
                tmp.colorGradientPreset = null;
                tmp.color = Color.white;
            }
        }
    }

    // Spreads the visible goal counters over the top row, centred; runs again
    // whenever a level shows a different set of goals.
    private void LayoutGoals()
    {
        goalPlaced.Clear();
        if (goalItems == null) return;

        var shown = new System.Collections.Generic.List<AdventureTargetUI.TargetUIItem>();
        foreach (var item in goalItems)
            if (item != null && item.Root != null && item.Root.gameObject.activeSelf) shown.Add(item);
        if (shown.Count == 0) return;

        int n = shown.Count;
        float w = Mathf.Min(GoalMaxWidth, (GoalsRow.width - GoalGap * (n - 1)) / n);
        float total = n * w + (n - 1) * GoalGap;
        float x = GoalsRow.x + (GoalsRow.width - total) * 0.5f;

        foreach (var item in shown)
        {
            var rect = new Rect(x, GoalsRow.y, w, GoalsRow.height);
            goalPlaced.Add(new Placed { rt = (RectTransform)item.Root, rect = rect, center = true });

            float iconW = 14f;
            if (item.Icon != null)
            {
                RectTransform icon = item.Icon.rectTransform;
                icon.anchorMin = new Vector2(3f / w, 0.18f);
                icon.anchorMax = new Vector2((3f + iconW) / w, 0.82f);
                icon.pivot = new Vector2(0.5f, 0.5f);
                icon.offsetMin = icon.offsetMax = Vector2.zero;
            }
            if (item.CountText != null)
            {
                RectTransform text = item.CountText.rectTransform;
                text.localScale = Vector3.one;
                text.anchorMin = new Vector2((4f + iconW) / w, 0.18f);
                text.anchorMax = new Vector2(1f - 3f / w, 0.86f);
                text.pivot = new Vector2(0.5f, 0.5f);
                text.offsetMin = text.offsetMax = Vector2.zero;
            }
            x += w + GoalGap;
        }

        foreach (Placed p in goalPlaced) PlaceOne(p);
    }

    private int GoalsSignature()
    {
        if (goalItems == null) return 0;
        int sig = 0;
        for (int i = 0; i < goalItems.Length; i++)
            if (goalItems[i] != null && goalItems[i].Root != null && goalItems[i].Root.gameObject.activeSelf) sig |= 1 << i;
        return sig;
    }

    private static RectTransform CanvasRoot(Transform t)
    {
        Canvas c = t.GetComponentInParent<Canvas>();
        return c != null ? (RectTransform)c.rootCanvas.transform : null;
    }

    // A box image placed in a canvas root. With a parent given (the text's own
    // parent), it is placed there instead, so it shows and hides with it (the
    // score texts are hidden in Adventure by turning their parent off).
    private RectTransform MakeBox(RectTransform root, string boxName, Sprite sprite, Rect rect, Transform parent)
    {
        var go = new GameObject(boxName, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent != null ? parent : root, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        Track(rt, rect);
        return rt;
    }

    // An icon inside a box, its rect given in game px relative to the box.
    private static RectTransform MakeIcon(RectTransform box, string iconName, Sprite sprite, Rect r, Rect boxRect)
    {
        if (sprite == null) return null;
        var go = new GameObject(iconName, typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(box, false);
        rt.anchorMin = new Vector2(r.x / boxRect.width, 1f - (r.y + r.height) / boxRect.height);
        rt.anchorMax = new Vector2((r.x + r.width) / boxRect.width, 1f - r.y / boxRect.height);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        img.preserveAspect = true;
        return rt;
    }

    // Moves a text into a box, filling it between the given left and right
    // margins (game px), sized to fit.
    private static void FitText(TextMeshProUGUI text, RectTransform box, float left, float right, Color color)
    {
        RectTransform rt = text.rectTransform;
        rt.SetParent(box, false);
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        float w = box.GetComponent<Image>() != null ? BoxWidth(box) : 64f;
        rt.anchorMin = new Vector2(left / w, 0.18f);
        rt.anchorMax = new Vector2(1f - right / w, 0.86f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        text.enableAutoSizing = true;
        text.fontSizeMin = 4f;
        text.fontSizeMax = 200f;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.margin = Vector4.zero;               // the coins text had a wide old margin that squeezed it
        text.enableVertexGradient = false;        // the old blue-purple gradient fades the numbers on the boxes
        text.colorGradientPreset = null;
        text.color = color;
    }

    private static float BoxWidth(RectTransform box)
    {
        if (box.name == "BA_CoinsBox") return CoinsRect.width;
        return ScoreRect.width;      // the score and best boxes share a width
    }

    private void Track(RectTransform rt, Rect rect)
    {
        placed.Add(new Placed { rt = rt, rect = rect });
    }

    // Places every tracked element at its game-pixel rect, measured from the
    // top left of its canvas. Run again whenever the screen size changes.
    private void Layout()
    {
        laidOutFor = new Vector2Int(Screen.width, Screen.height);
        foreach (Placed p in placed) PlaceOne(p);
        goalsSignature = GoalsSignature();
        LayoutGoals();
    }

    private static void PlaceOne(Placed p)
    {
        if (p.rt == null) return;
        RectTransform root = CanvasRoot(p.rt);
        RectTransform parent = p.rt.parent as RectTransform;
        if (root == null || parent == null) return;

        float k = root.rect.width / ScreenW;      // canvas units per game pixel

        // The rect is given relative to the canvas root's top left; convert
        // that point into the parent's space.
        Vector2 corner = p.center ? new Vector2(p.rect.x + p.rect.width * 0.5f, p.rect.y + p.rect.height * 0.5f)
                                  : new Vector2(p.rect.x, p.rect.y);
        Vector3 world = root.TransformPoint(new Vector3(root.rect.xMin + corner.x * k, root.rect.yMax - corner.y * k, 0f));
        Vector2 local = parent.InverseTransformPoint(world);
        Vector2 parentScale = new Vector2(parent.lossyScale.x / root.lossyScale.x,
                                          parent.lossyScale.y / root.lossyScale.y);

        p.rt.localScale = Vector3.one;
        p.rt.localRotation = Quaternion.identity;
        p.rt.anchorMin = p.rt.anchorMax = parent.pivot;
        p.rt.pivot = p.center ? new Vector2(0.5f, 0.5f) : new Vector2(0f, 1f);
        // The anchor sits on the parent's pivot, and InverseTransformPoint
        // measures from the pivot too, so the local point is the position.
        p.rt.anchoredPosition = local;
        p.rt.sizeDelta = new Vector2(p.rect.width * k / parentScale.x, p.rect.height * k / parentScale.y);

        // Sliced boxes inside keep a 5 game px border at this scale.
        foreach (Image img in p.rt.GetComponentsInChildren<Image>(true))
        {
            if (img.type != Image.Type.Sliced || img.sprite == null) continue;
            Canvas c = img.canvas;
            float refPpu = c != null ? c.referencePixelsPerUnit : 100f;
            float borderUnits = 5f * k / parentScale.x;
            img.pixelsPerUnitMultiplier = (10f * refPpu / img.sprite.pixelsPerUnit) / Mathf.Max(0.0001f, borderUnits);
        }
    }

    private int framesSinceBuild;

    private void Update()
    {
        // The canvases may not have their final size on the first frames, so
        // lay out again for a few frames, then only when the screen changes,
        // and the goal counters whenever a level shows a different set.
        if (framesSinceBuild++ < 5 || laidOutFor.x != Screen.width || laidOutFor.y != Screen.height)
            Layout();
        else if (goalItems != null && GoalsSignature() != goalsSignature)
        {
            goalsSignature = GoalsSignature();
            LayoutGoals();
        }
    }
}
