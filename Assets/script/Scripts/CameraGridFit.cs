using UnityEngine;

/// <summary>
/// Fits the camera's orthographic size and position so the grid and the shape
/// tray stay fully visible regardless of the device's screen aspect ratio.
/// Bounds come from the grid's own size (origin/width/height/cellSize) plus a
/// fixed radius around each tray slot's anchor position — NOT from scanning
/// live renderers, because a shape mid-drag would otherwise drag the camera
/// along with it. The fit only recomputes when the screen size or the grid's
/// column/row count actually changes (e.g. on a new level), so placing or
/// dragging a shape never shifts the camera.
/// Attach to the Main Camera.
/// </summary>
[RequireComponent(typeof(Camera))]
public class CameraGridFit : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GridBoard gridBoard;
    [Tooltip("Fixed anchor points that must stay visible, e.g. the shape tray slots. Only their own position is used (not their children), so a dragged/placed shape never moves the camera.")]
    [SerializeField] private Transform[] anchorPoints;
    [Tooltip("Radius reserved around each anchor point for its content (e.g. half the biggest shape's footprint)")]
    [SerializeField] private float anchorRadius = 1.5f;

    [Header("Padding")]
    [SerializeField] private float extraPadding = 0.3f;

    [Header("Limits")]
    [SerializeField] private float minOrthoSize = 3f;
    [SerializeField] private float maxOrthoSize = 14f;

    private Camera cam;
    private int lastScreenWidth;
    private int lastScreenHeight;
    private int lastGridColumns = -1;
    private int lastGridRows = -1;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (gridBoard == null)
            gridBoard = FindFirstObjectByType<GridBoard>();
        PlacePirateTray();
    }

    // Pirate mode: the tray sits closer to the board, as in the HTML game, leaving room under it for
    // the save box. Done before the first pieces are dealt.
    private void PlacePirateTray()
    {
        if (!BlockArmadaFeatures.InPirate || gridBoard == null || anchorPoints == null)
            return;

        float px = gridBoard.cellSize / 22f;
        float y = gridBoard.transform.position.y - (FrameHalf + BlockArmadaLayout.FrameToTray) * px;
        foreach (var anchor in anchorPoints)
            if (anchor != null)
                anchor.position = new Vector3(anchor.position.x, y, anchor.position.z);
    }

    // Half the board's frame, in game px.
    private const float FrameHalf = 92f;

    private void Start()
    {
        if (gridBoard == null)
            gridBoard = FindFirstObjectByType<GridBoard>();

        Fit();
    }

    private void LateUpdate()
    {
        bool screenChanged = Screen.width != lastScreenWidth || Screen.height != lastScreenHeight;
        bool gridChanged = gridBoard != null && (gridBoard.Columns != lastGridColumns || gridBoard.Rows != lastGridRows);

        if (screenChanged || gridChanged)
            Fit();
    }

    public void Fit()
    {
        if (cam == null)
            return;

        if (FitBoardToWidth())
            return;

        bool hasBounds = false;
        Bounds bounds = new Bounds();

        if (gridBoard != null)
        {
            Vector2 min = gridBoard.origin;
            Vector2 max = min + new Vector2(gridBoard.width, gridBoard.height) * gridBoard.cellSize;
            bounds.SetMinMax(new Vector3(min.x, min.y, 0f), new Vector3(max.x, max.y, 0f));
            hasBounds = true;
        }

        if (anchorPoints != null)
        {
            foreach (var anchor in anchorPoints)
            {
                if (anchor == null)
                    continue;

                Bounds anchorBounds = new Bounds(anchor.position, Vector3.one * (anchorRadius * 2f));

                if (!hasBounds)
                {
                    bounds = anchorBounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(anchorBounds);
                }
            }
        }

        if (!hasBounds)
            return;

        float aspect = cam.aspect;

        float contentWidth = bounds.size.x + extraPadding * 2f;
        float contentHeight = bounds.size.y + extraPadding * 2f;

        float orthoForHeight = contentHeight * 0.5f;
        float orthoForWidth = (contentWidth * 0.5f) / aspect;

        float targetOrtho = Mathf.Clamp(Mathf.Max(orthoForHeight, orthoForWidth), minOrthoSize, maxOrthoSize);
        cam.orthographicSize = targetOrtho;

        Vector3 center = bounds.center;
        transform.position = new Vector3(center.x, center.y, transform.position.z);

        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;
        if (gridBoard != null)
        {
            lastGridColumns = gridBoard.Columns;
            lastGridRows = gridBoard.Rows;
        }
    }

    // The board frame reaches this far past the cells on each side (184 game px of board for 176 of cells).
    private const float FrameToCells = 184f / 176f;
    // World units kept below the tray slots for the tray pieces themselves.
    private const float TrayBelowSlots = 0.8f;
    private const float BottomPadding = 0.15f;

    /// <summary>
    /// The phone layout (Remote Config layout_board_width / layout_board_top): the board frame fills
    /// that share of the screen's width, its top edge sits that many Block Armada game pixels down
    /// from the top (below the HUD and the ships), and the tray falls below it. On a screen too short
    /// for that, the camera zooms out just enough to keep the tray on screen. Returns false, leaving
    /// the old fit, when layout_board_width is 0.
    /// </summary>
    private bool FitBoardToWidth()
    {
        float widthShare = GameSettings.GetFloat(RemoteConfigKeys.LayoutBoardWidth);
        if (widthShare <= 0f || gridBoard == null || Screen.height <= 0)
            return false;

        float cell = gridBoard.cellSize;
        // From the board's own position (as GridBoard.CenterOrigin does), so it is right even before the
        // board has built itself.
        Vector2 origin = (Vector2)gridBoard.transform.position - new Vector2(gridBoard.width, gridBoard.height) * cell * 0.5f;
        float frameW = gridBoard.width * cell * FrameToCells;
        float frameH = gridBoard.height * cell * FrameToCells;
        float frameTop = origin.y + gridBoard.height * cell + (frameH - gridBoard.height * cell) * 0.5f;
        float boardCentreX = origin.x + gridBoard.width * cell * 0.5f;

        // Pirate mode keeps the save box on screen too.
        float trayBelow = BlockArmadaFeatures.InPirate ? (BlockArmadaLayout.TrayToBox + 11f) * cell / 22f : TrayBelowSlots;

        // Lowest point that must stay on screen: the tray pieces under their slots.
        float contentBottom = origin.y - (frameH - gridBoard.height * cell) * 0.5f;
        if (anchorPoints != null)
            foreach (var anchor in anchorPoints)
                if (anchor != null)
                    contentBottom = Mathf.Min(contentBottom, anchor.position.y - trayBelow);

        // Where the board's top edge goes, as a share of the screen height from the top.
        Rect topRow = BlockArmadaLayout.GameToScreen(new Rect(0f, BlockArmadaLayout.BoardTop, 1f, 1f));
        float topShare = Mathf.Clamp01((Screen.height - topRow.yMax) / Screen.height);

        float aspect = cam.aspect;
        float orthoForWidth = frameW / widthShare * 0.5f / aspect;
        float orthoForHeight = (frameTop - contentBottom + BottomPadding) / (2f * Mathf.Max(0.2f, 1f - topShare));
        float ortho = Mathf.Max(orthoForWidth, orthoForHeight);

        cam.orthographicSize = ortho;
        float camY = frameTop - ortho + topShare * 2f * ortho;
        transform.position = new Vector3(boardCentreX, camY, transform.position.z);

        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;
        lastGridColumns = gridBoard.Columns;
        lastGridRows = gridBoard.Rows;
        return true;
    }
}
