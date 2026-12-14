using UnityEngine;
using UnityEngine.UI;

// The Block Armada home screen on top of the menu scene: the beach and sea,
// the animated water, our big ship and the pirate on the horizon, the
// BLOCK ARMADA title and the ENDLESS / STORY MODE buttons. The existing
// buttons keep their Button components and click handlers; only what they
// look like changes. Turn useBlockArmada off to get the original menu back.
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
    private static readonly Rect BlockTitleRect = new Rect(34.5f, 22f, 126f, 34f);
    private static readonly Rect ArmadaTitleRect = new Rect(20.5f, 58f, 154f, 34f);
    private static readonly Rect EndlessRect = new Rect(26f, 330f, 143f, 35f);
    private static readonly Rect StoryRect = new Rect(26f, 370.5f, 143f, 29f);

    private BlockArmadaDecor decor;
    private Image sea, pirate, hero;
    private RectTransform pirateClip, heroClip, titleBlock, titleArmada, endless, story;
    private Vector2Int laidOutFor;
    private int framesSinceBuild;

    private void Start()
    {
        if (!useBlockArmada) return;
        decor = BlockArmadaDecor.Load();
        if (decor == null || backgroundImage == null) return;

        Transform bgCanvas = backgroundImage.transform.parent;

        backgroundImage.sprite = decor.homeBackground;
        backgroundImage.color = Color.white;

        sea = BlockArmadaLayout.MakeImage(bgCanvas, "BA_Sea", BlockArmadaLayout.Frame(decor.homeSea, 0f, 0.12f));
        pirateClip = MakeClip(bgCanvas, "BA_PirateClip");
        pirate = BlockArmadaLayout.MakeImage(pirateClip, "BA_PirateShip", BlockArmadaLayout.Frame(decor.pirateShipHome, 0f, 0.13f));
        heroClip = MakeClip(bgCanvas, "BA_HeroClip");
        hero = BlockArmadaLayout.MakeImage(heroClip, "BA_HeroShip", BlockArmadaLayout.Frame(decor.heroShipHome, 0f, 0.11f));
        titleBlock = BlockArmadaLayout.MakeImage(bgCanvas, "BA_TitleBlock", decor.titleBlock).rectTransform;
        titleArmada = BlockArmadaLayout.MakeImage(bgCanvas, "BA_TitleArmada", decor.titleArmada).rectTransform;

        if (oldTitle != null)
            foreach (GameObject go in oldTitle) if (go != null) go.SetActive(false);

        endless = SkinButton(classicButton, classicVisual, decor.buttonEndless, "BA_Endless");
        story = SkinButton(adventureButton, adventureVisual, decor.buttonStory, "BA_Story");

        Layout(0f);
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
        }
        return img.rectTransform;
    }

    private void Layout(float t)
    {
        laidOutFor = new Vector2Int(Screen.width, Screen.height);
        BlockArmadaLayout.Place(backgroundImage.rectTransform, new Rect(0f, 0f, BlockArmadaLayout.W, BlockArmadaLayout.H));
        BlockArmadaLayout.Place(sea.rectTransform, SeaRect);
        BlockArmadaLayout.Place(pirateClip, PirateClip);
        BlockArmadaLayout.Place(heroClip, HeroClip);
        BlockArmadaLayout.Place(titleBlock, BlockTitleRect);
        BlockArmadaLayout.Place(titleArmada, ArmadaTitleRect);
        if (endless != null) BlockArmadaLayout.Place(endless, EndlessRect, fromBottom: true);
        if (story != null) BlockArmadaLayout.Place(story, StoryRect, fromBottom: true);
        PlaceShips(t);
    }

    // The ships ride the swell: the pirate drifts a little on the horizon,
    // ours bobs up and down (half-pixel steps, like the original).
    private void PlaceShips(float t)
    {
        float px = Half(Mathf.Sin(t / 1.3f) * 3f), py = Half(Mathf.Sin(t / 0.52f + 1f) * 2f);
        BlockArmadaLayout.Place(pirate.rectTransform, new Rect(PirateRect.x + px, PirateRect.y + py, PirateRect.width, PirateRect.height));
        float hy = Half(Mathf.Sin(t / 0.6f) * 2f);
        BlockArmadaLayout.Place(hero.rectTransform, new Rect(HeroRect.x, HeroRect.y + hy, HeroRect.width, HeroRect.height));
    }

    private static float Half(float v) => Mathf.Round(v * 2f) / 2f;

    private void Update()
    {
        if (decor == null || sea == null) return;
        float t = Time.unscaledTime;

        sea.sprite = BlockArmadaLayout.Frame(decor.homeSea, t, 0.12f);
        pirate.sprite = BlockArmadaLayout.Frame(decor.pirateShipHome, t, 0.13f, 3);
        hero.sprite = BlockArmadaLayout.Frame(decor.heroShipHome, t, 0.11f);

        if (framesSinceBuild++ < 5 || laidOutFor.x != Screen.width || laidOutFor.y != Screen.height)
            Layout(t);
        else
            PlaceShips(t);
    }
}
