using UnityEngine;

// The Block Armada scenery that sits on top of the background: the two ships.
// The asset lives in a Resources folder so it can be found at runtime without
// a scene reference; the editor fills its frames automatically
// (BlockArmadaDecorBuilder).
[CreateAssetMenu(fileName = "BA_Decor", menuName = "Themes/Block Armada Decor")]
public class BlockArmadaDecor : ScriptableObject
{
    public const string ResourcePath = "BA_Decor";

    [Tooltip("Our ship, top left of the game screen: 8 frames of 78x87 game pixels.")]
    public Sprite[] heroShip;

    [Tooltip("The pirate ship, top right of the game screen: 8 frames of 76x77 game pixels.")]
    public Sprite[] pirateShip;

    [Tooltip("Seconds per frame of the ship animation.")]
    public float frameTime = 0.11f;

    [Header("HUD")]
    public Sprite homeButton;      // ui/buttons/button_home_square
    public Sprite hudBox;          // ui/hud/hud_box_blank
    public Sprite starIcon;        // ui/hud/star_score
    public Sprite coinIcon;        // ui/icons/icon_coin

    [Header("Home screen")]
    public Sprite homeBackground;  // backgrounds/home_background
    public Sprite[] homeSea;       // backgrounds/home_sea, 32 frames of 120 ms
    public Sprite[] heroShipHome;  // ships/hero_ship_home, 8 frames of 110 ms
    public Sprite[] pirateShipHome;// ships/pirate_ship_home, 8 frames of 130 ms
    public Sprite titleBlock;      // title/title_block
    public Sprite titleArmada;     // title/title_armada
    public Sprite buttonEndless;   // ui/buttons/button_endless
    public Sprite buttonStory;     // ui/buttons/button_story_mode_locked

    public static BlockArmadaDecor Load() => Resources.Load<BlockArmadaDecor>(ResourcePath);
}
