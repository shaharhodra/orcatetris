using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The Block Armada home screen on top of the menu scene: the beach and sea,
// the animated water, our big ship and the pirate on the horizon trading shots, the
// BLOCK ARMADA title dropping in letter by letter, the best score, and the PIRATE MODE / CLASSIC / STORY MODE buttons.
// The existing Classic and Story buttons keep their Button components and click
// handlers; only what they look like changes. PIRATE MODE is a new button that
// starts Classic in Pirate mode (AppManager.LoadClassicGame(pirate: true)). Turn useBlockArmada off to get the original menu back.
public class BlockArmadaMenu : MonoBehaviour
{
    [SerializeField] private bool useBlockArmada = true;

    [Header("Menu scene objects")]
    [SerializeField] private Image backgroundImage;
    [SerializeField] private GameObject[] oldTitle;          // the TETRA / RUSH logo images
    [SerializeField] private RectTransform classicButton;
    [SerializeField] private GameObject classicVisual;       // the old glass panel, icon and label
    [SerializeField] private RectTransform adventureButton;
    [SerializeField] private GameObject adventureVisual;

    // Block Armada game-pixel rects (195x422 screen), from the original home screen.
    private static readonly Rect SeaRect = new Rect(0f, 222f, 195f, 200f);
    private static readonly Rect PirateClip = new Rect(0f, 0f, 195f, 213f);
    private static readonly Rect HeroClip = new Rect(0f, 0f, 195f, 245.5f);
    private static readonly Rect PirateRect = new Rect(138f, 134f, 80f, 82f);
    private static readonly Rect HeroRect = new Rect(-12f, 76f, 156f, 174f);
    private const float BlockTitleY = 22f, ArmadaTitleY = 58f, BestTagY = 404f;
    private static readonly Rect PirateModeRect = new Rect(26f, 296f, 143f, 35f);
    private static readonly Rect ClassicRect = new Rect(26f, 336f, 143f, 29f);
    private static readonly Rect StoryRect = new Rect(26f, 370.5f, 143f, 29f);

    private BlockArmadaDecor decor;
    private static readonly Rect FullRect = new Rect(0f, 0f, BlockArmadaLayout.W, BlockArmadaLayout.H);
    private static readonly Rect BadgeRect = new Rect(4f, 4f, 70f, 13f);
    private const int LetterCell = 4;                        // half game px to a cell of a title letter
    private const float WaterEveryMs = 33f;

    private class Letter
    {
        public char letter;
        public BlockArmadaLogo.Paint paint;
        public Vector2 at;                                   // its own top left, game px
        public Image image;
    }

    private Image sea, pirate, hero, flash;
    private RectTransform pirateClip, heroClip, pirateMode, classic, story;
    private BlockArmadaPixelLayer farWater, nearWater, sparks, play, bestTag;
    private Letter[] letters;
    private float cameAt, waterDrawnAt = float.NegativeInfinity;    // seconds; ms
    private Vector2Int laidOutFor;
    private int framesSinceBuild;

    private static BlockArmadaMenu current;

    /// <summary>Puts the account badge in the corner over the title, below a phone's notch.</summary>
    public static void PlaceBadge(RectTransform badge)
    {
        if (current == null || badge == null) return;
        Rect at = BlockArmadaLayout.GameToScreen(BadgeRect);
        at.y = Mathf.Min(at.y, Screen.safeArea.yMax - at.height);
        at.x = Mathf.Max(at.x, 8f);
        BlockArmadaLayout.PlaceOnScreen(badge, at);
    }

    private void OnDestroy()
    {
        if (current == this) current = null;
    }

    // The buttons were on a canvas over everything, also over the popups, and took their touches.
    // On the camera's canvases they go under the popups.
    private static void PutUnderPopups(RectTransform button, Canvas background)
    {
        Canvas canvas = button != null ? button.GetComponentInParent<Canvas>() : null;
        Canvas on = canvas != null ? canvas.rootCanvas : null;
        if (on == null || background == null || on.renderMode != RenderMode.ScreenSpaceOverlay) return;
        on.renderMode = RenderMode.ScreenSpaceCamera;
        on.worldCamera = background.worldCamera;
        on.planeDistance = background.planeDistance;
        on.sortingOrder = background.sortingOrder + 1;
    }

    private void Start()
    {
        if (!useBlockArmada) return;
        decor = BlockArmadaDecor.Load();
        if (decor == null || backgroundImage == null) return;

        current = this;
        Transform bgCanvas = backgroundImage.transform.parent;
        Canvas behind = backgroundImage.canvas != null ? backgroundImage.canvas.rootCanvas : null;
        BlockArmadaLayout.ShowTrueColors(behind != null ? behind.worldCamera : null);
        PutUnderPopups(classicButton, behind);
        PutUnderPopups(adventureButton, behind);

        backgroundImage.sprite = decor.homeBackground;
        backgroundImage.color = Color.white;

        sea = BlockArmadaLayout.MakeImage(bgCanvas, "BA_Sea", BlockArmadaLayout.Frame(decor.homeSea, 0f, 0.12f));
        pirateClip = MakeClip(bgCanvas, "BA_PirateClip");
        pirate = BlockArmadaLayout.MakeImage(pirateClip, "BA_PirateShip", BlockArmadaLayout.Frame(decor.pirateShipHome, 0f, 0.13f));
        farWater = MakeLayer(bgCanvas, "BA_FarWater");
        heroClip = MakeClip(bgCanvas, "BA_HeroClip");
        hero = BlockArmadaLayout.MakeImage(heroClip, "BA_HeroShip", BlockArmadaLayout.Frame(decor.heroShipHome, 0f, 0.11f));
        nearWater = MakeLayer(bgCanvas, "BA_NearWater");
        letters = new Letter[11];
        MakeWord(bgCanvas, "BLOCK", BlockTitleY, BlockArmadaLogo.Paint.Gold, 0);
        MakeWord(bgCanvas, "ARMADA", ArmadaTitleY, BlockArmadaLogo.Paint.Aqua, 5);
        sparks = MakeLayer(bgCanvas, "BA_LetterSparks");

        if (oldTitle != null)
            foreach (GameObject go in oldTitle) if (go != null) go.SetActive(false);

        TMP_FontAsset font = classicVisual != null && classicVisual.GetComponentInChildren<TextMeshProUGUI>(true) != null
            ? classicVisual.GetComponentInChildren<TextMeshProUGUI>(true).font : null;
        font = BlockArmadaPixelFont.Asset(font);
        classic = SkinButton(classicButton, classicVisual, decor.buttonBlue, "BA_Classic");
        Label(classic, "CLASSIC", font, decor.iconPlay);
        pirateMode = MakePirateButton(classicButton != null ? classicButton.parent : null, font);
        story = SkinButton(adventureButton, adventureVisual, decor.buttonStory, "BA_Story");

        // Over the buttons: the best score and the white the screen comes up out of.
        Transform front = pirateMode != null ? pirateMode.parent : bgCanvas;
        if (ScoreManager.PirateBest > 0)
        {
            bestTag = MakeLayer(front, "BA_Best");
            bestTag.Begin();
            BlockArmadaHomeArt.Tag(bestTag, "BEST " + BlockArmadaEndArt.Number(ScoreManager.PirateBest), 98f, BestTagY,
                BlockArmadaPixelArt.Hex(0x3a2400), BlockArmadaPixelArt.Hex(0xffe98f));
            bestTag.End();
        }
        flash = new GameObject("BA_Flash", typeof(RectTransform)).AddComponent<Image>();
        flash.transform.SetParent(front, false);
        flash.raycastTarget = false;
        BlockArmadaLayout.PlaceOnScreen(flash.rectTransform, new Rect(0f, 0f, Screen.width, Screen.height));

        cameAt = Time.unscaledTime;
        Layout();
        Update();
    }

    private static BlockArmadaPixelLayer MakeLayer(Transform parent, string layerName) =>
        BlockArmadaPixelLayer.Create(parent, layerName, new Vector2(BlockArmadaLayout.W, BlockArmadaLayout.H)).OnItsOwn();

    // A word of the title, a picture to each letter, centred on the screen.
    private void MakeWord(Transform parent, string word, float y, BlockArmadaLogo.Paint paint, int first)
    {
        const float cell = LetterCell * .5f;
        float x = cell * BlockArmadaPixelArt.Round((98f - (BlockArmadaLogo.Cells(word) + 2)) / cell);
        for (int i = 0; i < word.Length; i++)
        {
            Image image = BlockArmadaLayout.MakeImage(parent, "BA_Letter" + word[i], BlockArmadaLogo.Letter(word[i], paint, LetterCell));
            letters[first + i] = new Letter { letter = word[i], paint = paint, at = new Vector2(x, y), image = image };
            x += (BlockArmadaLogo.Cells(word[i]) + 1) * cell;
        }
    }

    // PIRATE MODE: a new green button that starts Classic in Pirate mode.
    private RectTransform MakePirateButton(Transform parent, TMP_FontAsset font)
    {
        if (parent == null || decor.buttonGreen == null) return null;
        var go = new GameObject("BA_PirateMode", typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var img = go.GetComponent<Image>();
        img.sprite = decor.buttonGreen;
        var button = go.GetComponent<Button>();
        button.targetGraphic = img;
        button.onClick.AddListener(() =>
        {
            if (SoundManager.instance != null) SoundManager.instance.PlayButtonClick();
            if (AppManager.instance != null) AppManager.instance.LoadClassicGame(pirate: true);
        });
        go.AddComponent<BlockArmadaPress>();
        var rt = (RectTransform)go.transform;
        // The play arrow in its socket, nudging now and then, on a layer in the button's own px.
        play = BlockArmadaPixelLayer.Create(rt, "BA_Play", PirateModeRect.size).OnItsOwn();
        Label(rt, "PIRATE MODE", font, null, iconSpace: true);
        return rt;
    }

    // White outlined words on a blank button, with an optional icon on the left.
    private static void Label(RectTransform button, string words, TMP_FontAsset font, Sprite icon, bool iconSpace = false)
    {
        if (button == null) return;
        if (icon != null)
        {
            Image i = BlockArmadaLayout.MakeImage(button, "BA_Icon", icon);
            i.preserveAspect = true;
            var irt = i.rectTransform;
            irt.anchorMin = new Vector2(0.06f, 0.22f);
            irt.anchorMax = new Vector2(0.2f, 0.78f);
            irt.offsetMin = irt.offsetMax = Vector2.zero;
        }
        var go = new GameObject("BA_Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(button, false);
        var t = go.GetComponent<TextMeshProUGUI>();
        t.text = words;
        t.raycastTarget = false;
        BlockArmadaPopupSkin.Text(t, font, Color.white, 0.25f);
        t.alignment = TextAlignmentOptions.Center;
        t.enableAutoSizing = true;
        t.fontSizeMin = 8f;
        t.fontSizeMax = 200f;
        var rt = t.rectTransform;
        rt.anchorMin = new Vector2(icon != null || iconSpace ? 0.22f : 0.08f, 0.18f);
        rt.anchorMax = new Vector2(0.94f, 0.82f);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    private static void Slice(RectTransform button)
    {
        var img = button.GetComponent<Image>();
        if (img != null) BlockArmadaPopupSkin.Slice(img, 5f);
    }

    private static RectTransform MakeClip(Transform parent, string clipName)
    {
        var go = new GameObject(clipName, typeof(RectTransform), typeof(RectMask2D));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    // The button keeps its Button and click handler; its old look is hidden and
    // the Block Armada button image (which also takes the clicks) goes on top.
    private static RectTransform SkinButton(RectTransform button, GameObject oldVisual, Sprite sprite, string imageName)
    {
        if (button == null || sprite == null) return null;
        if (oldVisual != null) oldVisual.SetActive(false);
        Image img = BlockArmadaLayout.MakeImage(button, imageName, sprite, raycast: true);
        var b = button.GetComponent<Button>();
        if (b != null)
        {
            b.targetGraphic = img;
            b.transition = Selectable.Transition.ColorTint;
            button.gameObject.AddComponent<BlockArmadaPress>();
        }
        return img.rectTransform;
    }

    private void Layout()
    {
        laidOutFor = new Vector2Int(Screen.width, Screen.height);
        BlockArmadaLayout.Place(backgroundImage.rectTransform, FullRect);
        BlockArmadaLayout.Place(sea.rectTransform, SeaRect);
        BlockArmadaLayout.Place(pirateClip, PirateClip);
        BlockArmadaLayout.Place(heroClip, HeroClip);
        BlockArmadaLayout.Place(farWater.rectTransform, FullRect);
        BlockArmadaLayout.Place(nearWater.rectTransform, FullRect);
        BlockArmadaLayout.Place(sparks.rectTransform, FullRect);
        if (bestTag != null) BlockArmadaLayout.Place(bestTag.rectTransform, FullRect, fromBottom: true);
    }

    private static float Half(float v) => Mathf.Round(v * 2f) / 2f;

    // Since the home screen came up, in ms. Under the opening screen it is all in place already.
    private float Age => BlockArmadaSplash.Showing ? float.MaxValue : (Time.unscaledTime - cameAt) * 1000f;

    private void Update()
    {
        if (decor == null || sea == null) return;
        // The entrance waits for the opening screen, and for the first frames, which are slow.
        if (BlockArmadaSplash.Showing || framesSinceBuild < 4) cameAt = Time.unscaledTime;
        float now = Time.unscaledTime * 1000f, age = Age;
        if (framesSinceBuild++ < 5 || laidOutFor.x != Screen.width || laidOutFor.y != Screen.height) Layout();

        sea.sprite = BlockArmadaLayout.Frame(decor.homeSea, now, 120f);
        pirate.sprite = BlockArmadaLayout.Frame(decor.pirateShipHome, now, 130f, 3);
        hero.sprite = BlockArmadaLayout.Frame(decor.heroShipHome, now, 110f);
        MoveShips(now, age);
        MoveTitle(now, age);
        MoveButtons(now, age);
        if (bestTag != null) bestTag.canvasRenderer.SetAlpha(Mathf.Clamp01((age - 1200f) / 300f));

        // It all comes up out of white.
        flash.enabled = age < 300f;
        if (flash.enabled) flash.color = new Color(1f, 1f, 1f, 1f - BlockArmadaPixelArt.EaseOut(age / 300f));
    }

    // The ships sail in and ride the swell (half-pixel steps), the pirate small on the horizon,
    // and trade shots; the foam and the smoke are drawn over each.
    private void MoveShips(float now, float age)
    {
        float away = 1f - BlockArmadaPixelArt.EaseOut((age - 200f) / 800f), battle = now % BlockArmadaHomeArt.BattleLasts;
        float px = Half(PirateRect.x + 2f + away * 60f + Mathf.Sin(now / 1300f) * 3f), py = Half(PirateRect.y + 2f + Mathf.Sin(now / 520f + 1f) * 2f);
        float hx = Half(HeroRect.x + 2f - away * 150f), hy = Half(HeroRect.y + 2f + Mathf.Sin(now / 600f) * 2f), recoil = BlockArmadaHomeArt.Recoil(battle);
        BlockArmadaLayout.Place(pirate.rectTransform, new Rect(px - 2f, py - 2f, PirateRect.width, PirateRect.height));
        BlockArmadaLayout.Place(hero.rectTransform, new Rect(hx + recoil - 2f, hy - 2f, HeroRect.width, HeroRect.height));

        if (now - waterDrawnAt < WaterEveryMs) return;
        waterDrawnAt = now;
        farWater.Begin();
        BlockArmadaPixelArt.HullFoam(farWater, px + 15f, px + 65f, now + 400f, 212f, .55f, -1);
        BlockArmadaHomeArt.PirateFire(farWater, battle, px, py);
        farWater.End();
        nearWater.Begin();
        BlockArmadaPixelArt.HullFoam(nearWater, hx + 21f, hx + 117f, now, 244f, 1f, 1);
        BlockArmadaHomeArt.Broadside(nearWater, battle, hx + recoil, hy);
        nearWater.End();
    }

    // How far down the title goes on a phone with a notch, so that the account badge fits between them.
    private static float TitleDrop()
    {
        Rect screen = BlockArmadaLayout.GameToScreen(FullRect);
        float notch = (Mathf.Min(Screen.height, screen.yMax) - Screen.safeArea.yMax) / screen.height * BlockArmadaLayout.H;
        return Mathf.Clamp(Mathf.Ceil(notch + BadgeRect.height + 3f - (BlockTitleY - 2f)), 0f, 24f);
    }

    // Each letter drops in on its own, two sparks flying off as it lands; then the words roll like a wave.
    private void MoveTitle(float now, float age)
    {
        float drop = TitleDrop();
        sparks.Begin();
        for (int i = 0; i < letters.Length; i++)
        {
            Letter l = letters[i];
            float since = age - 150f - i * 60f, fallen = since / 340f;
            l.image.enabled = fallen > 0f;
            if (fallen <= 0f) continue;
            float wave = since > 420f ? Mathf.Round(Mathf.Sin(now / 420f - i * .6f) * 4f) * .5f : 0f;
            float rest = l.at.y + drop, y = Half(rest - 80f * (1f - BlockArmadaPixelArt.EaseBack(fallen))) + wave;
            Rect r = BlockArmadaLogo.Place(l.letter, LetterCell, l.at.x, y);
            BlockArmadaLayout.Place(l.image.rectTransform, r);
            BlockArmadaHomeArt.LetterSparks(sparks, l.at.x - 4f, l.at.x + r.width - 2f, rest + 32f, since - 300f, BlockArmadaLogo.Light(l.paint));
        }
        sparks.End();
    }

    // The buttons spring up from below, one after the other, and dip when they are pressed.
    private void MoveButtons(float now, float age)
    {
        MoveButton(pirateMode, PirateModeRect, age - 750f);
        MoveButton(classic, ClassicRect, age - 860f);
        MoveButton(story, StoryRect, age - 970f);
        if (pirateMode != null) Slice(pirateMode);
        if (classic != null) Slice(classic);
        if (play == null) return;
        play.Begin();
        BlockArmadaHomeArt.PlaySocket(play, 19f, 16f, BlockArmadaHomeArt.Nudge(now));
        if (age > 1500f) BlockArmadaHomeArt.Glint(play, 7f, 7f, now);
        play.End();
    }

    private static void MoveButton(RectTransform button, Rect at, float age)
    {
        if (button == null) return;
        if (button.gameObject.activeSelf != age > 0f) button.gameObject.SetActive(age > 0f);
        if (age <= 0f) return;
        var press = button.GetComponentInParent<BlockArmadaPress>();
        at.y += Mathf.Round((1f - BlockArmadaPixelArt.EaseBack(age / 420f)) * 70f) + (press != null ? press.Dy : 0f);
        BlockArmadaLayout.Place(button, at, fromBottom: true);
    }
}
