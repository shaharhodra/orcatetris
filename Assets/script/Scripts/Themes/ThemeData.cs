using UnityEngine;

[CreateAssetMenu(fileName = "ThemeData", menuName = "OrcaTetris/Theme Data")]
public class ThemeData : ScriptableObject
{
    [Header("General")]
    public string themeName = "Default";

    [Header("Camera")]
    public Color cameraBackgroundColor = Color.black;

    [Header("Background Sprite")]
    public Sprite backgroundSprite;
    public Color backgroundTint = Color.white;

    [Header("Grid Colors")]
    public Color gridCellEmptyColor = new Color(1f, 1f, 1f, 0.05f);
    public Color gridCellOccupiedColor = Color.white;

    [Header("Block Sprite")]
    public Sprite blockSprite;           // ספרייט לבלוקי הצורות
    public Color blockColor = Color.white;

    [Header("Block Sprite Variants (optional)")]
    [Tooltip("If not empty, each shape picks one of these at random and all its blocks use it (e.g. one gem colour per piece). Overrides blockSprite. Leave empty to use blockSprite for every block.")]
    public Sprite[] blockSpriteVariants;

    [Header("Placed Square")]
    [Tooltip("צבע הקוביות שנשארות על הגריד אחרי הנחה. אם אלפא=0, ישתמש ב-blockColor")]
    public Color squareColor = Color.white;

    [Header("Grid Cell Sprite")]
    public Sprite gridCellSprite;        // ספרייט לתאי הגריד

    [Header("Board Frame (optional)")]
    [Tooltip("A whole board drawn behind the cells, its frame showing around them. Leave empty to keep the scene's own frame as it is.")]
    public Sprite boardFrameSprite;

    [Header("Preview Clear Particles")]
    [Tooltip("Optional particle prefab to play on grid cells in preview-clear state. Leave empty to keep each cell's own assigned prefab.")]
    public GameObject previewClearParticlePrefab;

    [Header("Board Cleared Particle")]
    [Tooltip("Optional particle prefab played once when the whole board is fully cleared while this theme is active. Leave empty to disable.")]
    public GameObject boardClearedParticlePrefab;

    [Header("Grid Glow Particle")]
    [Tooltip("Optional particle prefab that plays around the grid border only while the \"Amazing\" popup (multi-line clear) is showing. Leave empty to disable.")]
    public GameObject gridGlowParticlePrefab;

    [Header("UI Colors")]
    public Color uiPrimaryColor = Color.white;
    public Color uiSecondaryColor = new Color(0.8f, 0.8f, 0.8f, 1f);

    [Header("Transition")]
    [Tooltip("Duration in seconds to lerp between themes")]
    public float transitionDuration = 1.5f;
}
