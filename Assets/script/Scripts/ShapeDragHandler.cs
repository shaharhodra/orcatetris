using UnityEngine;
using UnityEngine.EventSystems;
using DG.Tweening;

public class ShapeDragHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public static bool InputBlocked;
    [SerializeField] private GridBoard board;
    [SerializeField] private GridPlacer boardPlacer;
    [SerializeField] private Shape shape;
    [Header("Ghost Preview")]
    [SerializeField] private Shape ghostPrefab; // אופציונלי: אם לא הוגדר, נשתמש בעותק של הצורה עצמה
    [SerializeField, Min(0)] private int ghostSnapRadius = 0; // כמה תאים סביב התא המרכזי לחפש מיקום חוקי
    [Header("Click Particle")]
    [SerializeField] private GameObject clickParticlePrefab;
    [SerializeField] private float minFingerOffsetX = 0f;
    [SerializeField] private float maxFingerOffsetX = 1.5f;
    [SerializeField] private float minFingerOffsetY = 0.5f;
    [SerializeField] private float maxFingerOffsetY = 3.0f;
    [SerializeField] private float horizontalOffsetRangePixels = 200f;
    [SerializeField] private float verticalOffsetRangePixels = 200f; // כמה גרירת מסך דרושה כדי להגיע למקסימום
    [SerializeField] private float validAlpha = 0.8f;
    [SerializeField] private float invalidAlpha = 0.3f;
    [SerializeField] private int dragSortingOrderBoost = 100;

    [Header("Press Scale")]
    [SerializeField] private bool usePressScale = true;
    [SerializeField] private float idleScaleFactor = 0.7f;      // גודל במנוחה (קטן)
    [SerializeField] private float pressedScaleFactor = 1.0f;    // 1.0 = גודל מקורי
    [SerializeField] private float pressScaleDuration = 0.15f;

    private Camera mainCam;
    private Vector3 startPos;
    private Vector3 dragOffset;
    private bool isPlaced;
    private float startPointerX;
    private float startPointerY;
    private float followGain = 1f;          // how far the piece moves per px of finger (drag_follow_gain)
    private Vector2 gainAnchor;             // where the finger went down
    private bool pointerDown;
    private bool beganDrag;

    private Vector3 originalScale;
    private Tween scaleTween;

    private Shape currentGhost;
    private Vector2Int? lastValidCell;
    private System.Collections.Generic.List<Vector2Int> previewBuffer;
    private int[] originalSortingOrders;
    private bool wasPreviewingClear; // כדי להשמיע את צליל "אפשרות למחיקה" פעם אחת בלבד במעבר, לא בכל פריים

    private void Awake()
    {
        ApplyRemoteSettings();
        mainCam = Camera.main;
        startPos = transform.position;
        originalScale = transform.localScale;

        // צורה מתחילה קטנה יותר
        if (usePressScale && idleScaleFactor > 0f && idleScaleFactor < 1.5f)
        {
            transform.localScale = originalScale * idleScaleFactor;
        }
    }

    // The drag feel comes from Remote Config (RemoteConfigKeys.Drag*), read when the piece is made.
    private float returnSeconds;
    private Tween returnTween;

    // Where the piece belongs under the finger. It is drawn there too, except for a moment after it
    // is picked up, when it glides from the tray to the finger instead of jumping.
    private Vector3 aim, pickUpGap;
    private float pickedUpAt;

    private void ShowAtAim()
    {
        float t = pressScaleDuration > 0f ? Mathf.Clamp01((Time.unscaledTime - pickedUpAt) / pressScaleDuration) : 1f;
        transform.position = aim + pickUpGap * ((1f - t) * (1f - t) * (1f - t));
    }

    private void Update()
    {
        if (!pointerDown || isPlaced || pickUpGap == Vector3.zero) return;
        ShowAtAim();
        if (Time.unscaledTime - pickedUpAt >= pressScaleDuration) pickUpGap = Vector3.zero;
    }

    // Slides back to the tray, over everything until it is there.
    private void GoHome()
    {
        returnTween?.Kill();
        returnTween = null;
        pickUpGap = Vector3.zero;
        if (returnSeconds > 0f && (transform.position - startPos).sqrMagnitude > 0.0001f)
        {
            returnTween = transform.DOMove(startPos, returnSeconds).SetEase(Ease.OutCubic).SetLink(gameObject)
                .OnKill(() => { if (this != null) RestoreSortingOrder(); });
            return;
        }
        transform.position = startPos;
        RestoreSortingOrder();
    }

    private void ApplyRemoteSettings()
    {
        minFingerOffsetX = 0f;
        maxFingerOffsetX = GameSettings.GetFloat(RemoteConfigKeys.DragSideMax);
        horizontalOffsetRangePixels = GameSettings.GetFloat(RemoteConfigKeys.DragSideRangePixels);
        minFingerOffsetY = GameSettings.GetFloat(RemoteConfigKeys.DragLiftMin);
        maxFingerOffsetY = Mathf.Max(minFingerOffsetY, GameSettings.GetFloat(RemoteConfigKeys.DragLiftMax));
        verticalOffsetRangePixels = GameSettings.GetFloat(RemoteConfigKeys.DragLiftRangePixels);
        idleScaleFactor = GameSettings.GetFloat(RemoteConfigKeys.DragTrayScale);
        pressedScaleFactor = GameSettings.GetFloat(RemoteConfigKeys.DragHeldScale);
        pressScaleDuration = GameSettings.GetFloat(RemoteConfigKeys.DragPickUpSeconds);
        returnSeconds = GameSettings.GetFloat(RemoteConfigKeys.DragReturnSeconds);
        followGain = GameSettings.GetFloat(RemoteConfigKeys.DragFollowGain);
        // A drag starts after this many px (Unity's default of 10 feels like the piece sticks to the tray).
        if (UnityEngine.EventSystems.EventSystem.current != null)
            UnityEngine.EventSystems.EventSystem.current.pixelDragThreshold = Mathf.RoundToInt(GameSettings.GetFloat(RemoteConfigKeys.DragStartPixels));
    }

    public void Init(GridBoard newBoard, GridPlacer newBoardPlacer, Shape newShape)
    {
        board = newBoard;
        boardPlacer = newBoardPlacer;
        shape = newShape;

        if (mainCam == null)
            mainCam = Camera.main;
    }

    /// <summary>Moves the piece's resting place (the Block Armada save box), at this resting size.</summary>
    public void SetHome(Vector3 position, float idleFactor)
    {
        startPos = position;
        idleScaleFactor = idleFactor;
        scaleTween?.Kill();
        transform.DOKill();
        transform.DOMove(position, 0.2f).SetEase(Ease.OutQuad);
        scaleTween = transform.DOScale(originalScale * idleFactor, 0.2f).SetEase(Ease.OutQuad);
    }

    /// <summary>Shifts the piece's resting place sideways, in world units.</summary>
    public void ShiftHome(float x) => startPos += new Vector3(x, 0f, 0f);

    /// <summary>Where the piece rests when it is not held.</summary>
    public Vector3 Home => startPos;

    /// <summary>At rest in its place: not held, not on its way back and not played.</summary>
    public bool IsResting => !isPlaced && !pointerDown && !(returnTween != null && returnTween.IsActive()) &&
                             !(scaleTween != null && scaleTween.IsActive());

    /// <summary>Held over a place on the board where it fits.</summary>
    public bool IsOverPlace => pointerDown && lastValidCell.HasValue;

    /// <summary>Held by the finger.</summary>
    public bool IsHeld => pointerDown;

    // The piece picked up last.
    private static ShapeDragHandler lastHeld;

    /// <summary>How fast a line clear plays: quicker while the next piece is already in hand, so that the free cells show at once.</summary>
    public static float ClearSpeed => lastHeld != null && lastHeld.pointerDown ? 3f : 1f;

    public void IBeginDragHandler_OnBeginDrag(PointerEventData eventData) {}

    public void OnPointerDown(PointerEventData eventData)
    {
        if (InputBlocked)
            return;

        if (isPlaced)
            return;

        if (SoundManager.instance != null)
        {
            SoundManager.instance.PlayClickShape();
        }

        PlayClickParticle();

        returnTween?.Kill();       // caught on its way back
        returnTween = null;
        pointerDown = true;
        lastHeld = this;
        beganDrag = false;

        // Raise sorting order so dragged shape appears above grid blocks
        RaiseSortingOrder();

        if (usePressScale)
        {
            scaleTween?.Kill();
            // גדילה לגודל המקורי (או מעט יותר, לפי pressedScaleFactor)
            Vector3 targetScale = originalScale * pressedScaleFactor;
            scaleTween = transform.DOScale(targetScale, pressScaleDuration).SetEase(Ease.OutBack);
        }

        if (mainCam == null)
            mainCam = Camera.main;

        if (mainCam == null)
            return;

        float z = Mathf.Abs(transform.position.z - mainCam.transform.position.z);
        gainAnchor = eventData.position;
        Vector3 worldPos = mainCam.ScreenToWorldPoint(new Vector3(eventData.position.x, eventData.position.y, z));

        dragOffset = transform.position - worldPos;
        dragOffset.x = minFingerOffsetX;
        dragOffset.y = minFingerOffsetY;
        startPointerX = eventData.position.x;
        startPointerY = eventData.position.y;

        aim = worldPos + dragOffset;
        pickUpGap = transform.position - aim;
        pickedUpAt = Time.unscaledTime;
        ShowAtAim();

        EnsureGhostCreated();
        UpdatePlacementFeedback();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (InputBlocked)
            return;

        if (isPlaced)
            return;

        beganDrag = true;
        returnTween?.Kill();

        if (mainCam == null)
            mainCam = Camera.main;

        if (mainCam == null)
            return;

        float z = Mathf.Abs(transform.position.z - mainCam.transform.position.z);
        Vector3 worldPos = mainCam.ScreenToWorldPoint(new Vector3(eventData.position.x, eventData.position.y, z));
        // נשמור את ההפרש בין מיקום הצורה למיקום האצבע בתחילת הגרירה,
        // אבל נכפה מרחק מינימלי בציר Y כדי ליצור "קפיצה" קטנה מעל האצבע
        dragOffset = transform.position - worldPos;
        dragOffset.x = minFingerOffsetX;
        dragOffset.y = minFingerOffsetY;
        startPointerX = eventData.position.x;
        startPointerY = eventData.position.y;
        wasPreviewingClear = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (InputBlocked)
            return;

        if (isPlaced)
            return;

        if (mainCam == null)
            mainCam = Camera.main;

        if (mainCam == null)
            return;

        float z = Mathf.Abs(transform.position.z - mainCam.transform.position.z);
        // worldPos = מיקום מתחת לאצבע בעולם
        Vector2 fingerPos = gainAnchor + (eventData.position - gainAnchor) * followGain;
        Vector3 worldPos = mainCam.ScreenToWorldPoint(new Vector3(fingerPos.x, fingerPos.y, z));
        float deltaX = eventData.position.x - startPointerX;
        float tx = Mathf.Clamp01(Mathf.Abs(deltaX) / horizontalOffsetRangePixels);
        float dynamicOffsetX = Mathf.Lerp(0f, maxFingerOffsetX - minFingerOffsetX, tx) * Mathf.Sign(deltaX);
        // חישוב אוף־סט נוסף לגובה מעל האצבע – גדל ככל שגוררים יותר למעלה
        float deltaY = eventData.position.y - startPointerY;
        float t = Mathf.Clamp01(deltaY / verticalOffsetRangePixels);
        float dynamicOffsetY = Mathf.Lerp(0f, maxFingerOffsetY - minFingerOffsetY, t);

        // מיקום הצורה נקבע יחסית לאצבע, בתוספת אוף־סט התחלתי + אוף־סט דינמי בציר Y
        Vector3 targetPos = worldPos + dragOffset + Vector3.right * dynamicOffsetX + Vector3.up * dynamicOffsetY;
        aim = targetPos;
        ShowAtAim();

        // Block Armada save box (Classic, chest and hold switch): grows under the finger.
        if (BlockArmadaHold.Current != null)
            BlockArmadaHold.Current.Hover(shape, worldPos);

        UpdatePlacementFeedback();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (isPlaced)
            return;

        pointerDown = false;

        if (beganDrag)
            return;

        SetAlpha(1f);
        GoHome();

        if (usePressScale)
        {
            scaleTween?.Kill();
            // חזרה לגודל מנוחה קטן
            Vector3 idleScale = originalScale * idleScaleFactor;
            scaleTween = transform.DOScale(idleScale, pressScaleDuration).SetEase(Ease.OutQuad);
        }

        HideAndDestroyGhost();

        if (board != null)
        {
            board.ClearPreviewClear();
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (InputBlocked)
            return;

        if (isPlaced)
            return;

        pointerDown = false;

        // Block Armada save box (Classic, chest and hold switch): a piece dropped on it is kept.
        BlockArmadaHold hold = BlockArmadaHold.Current;
        if (hold != null)
        {
            hold.EndHover();
            if (mainCam != null)
            {
                float z = Mathf.Abs(transform.position.z - mainCam.transform.position.z);
                Vector3 pointer = mainCam.ScreenToWorldPoint(new Vector3(eventData.position.x, eventData.position.y, z));
                if (hold.TryStash(shape, pointer))
                {
                    SetAlpha(1f);
                    RestoreSortingOrder();
                    HideAndDestroyGhost();
                    if (board != null)
                        board.ClearPreviewClear();
                    return;
                }
            }
        }

        // נשתמש בתא החוקי האחרון שנמצא (עם הרדיוס), ואם אין – בתא מתחת לצורה
        Vector2Int cell = lastValidCell.HasValue
            ? lastValidCell.Value
            : board.WorldToGrid((Vector2)aim);

        bool canPlace = boardPlacer.CanPlaceShape(shape, cell);
        if (canPlace)
        {
            if (hold != null)
                hold.Played(shape);

            // Dropped so quickly that it is still growing: its blocks must land full size.
            if (scaleTween != null && scaleTween.IsActive()) scaleTween.Kill(true);

            bool linesCleared = boardPlacer.PlaceShape(shape, cell);

            // Skip the generic "place" sound when a line/board-clear sound is about to
            // play for this same placement (played inside PlaceShape) — one sound per
            // placement, not two stacked together.
            if (!linesCleared && SoundManager.instance != null)
            {
                SoundManager.instance.PlayPlaceShape();
            }

            SetAlpha(1f);
            RestoreSortingOrder();

            HideAndDestroyGhost();

            isPlaced = true;

            // אופציונלי: לכבות קוליידר כדי שלא יתפסו עוד דרגים
            var col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.enabled = false;
            }

            if (board != null)
            {
                board.ClearPreviewClear();
            }
        }
        else
        {
            SetAlpha(1f);
            GoHome();

            if (usePressScale)
            {
                scaleTween?.Kill();
                // חזרה לגודל מנוחה קטן
                Vector3 idleScale = originalScale * idleScaleFactor;
                scaleTween = transform.DOScale(idleScale, pressScaleDuration).SetEase(Ease.OutQuad);
            }

            HideAndDestroyGhost();

            if (board != null)
            {
                board.ClearPreviewClear();
            }
        }
    }

    private void PlayClickParticle()
    {
        if (clickParticlePrefab == null)
            return;

        GameObject instance = Instantiate(clickParticlePrefab, transform.position, Quaternion.identity);

        float maxDuration = 0f;
        foreach (var ps in instance.GetComponentsInChildren<ParticleSystem>(true))
        {
            ps.Play();
            float duration = ps.main.duration + ps.main.startLifetime.constantMax;
            if (duration > maxDuration)
                maxDuration = duration;
        }

        Destroy(instance, maxDuration > 0f ? maxDuration : 2f);
    }

    private void SetAlpha(float alpha)
    {
        var renderers = GetComponentsInChildren<SpriteRenderer>();
        foreach (var r in renderers)
        {
            var c = r.color;
            c.a = alpha;
            r.color = c;
        }
    }

    private void RaiseSortingOrder()
    {
        // Already raised (a second finger on the same piece): raising again would lose the resting orders.
        if (originalSortingOrders != null) return;

        var renderers = GetComponentsInChildren<SpriteRenderer>();
        originalSortingOrders = new int[renderers.Length];
        for (int i = 0; i < renderers.Length; i++)
        {
            originalSortingOrders[i] = renderers[i].sortingOrder;
            renderers[i].sortingOrder += dragSortingOrderBoost;
        }
    }

    private void RestoreSortingOrder()
    {
        if (originalSortingOrders == null) return;
        var renderers = GetComponentsInChildren<SpriteRenderer>();
        for (int i = 0; i < renderers.Length && i < originalSortingOrders.Length; i++)
        {
            renderers[i].sortingOrder = originalSortingOrders[i];
        }
        originalSortingOrders = null;
    }

    private void UpdatePlacementFeedback()
    {
        if (board == null || boardPlacer == null || shape == null)
            return;

        Vector2Int baseCell = board.WorldToGrid((Vector2)aim);

        // חיפוש תא חוקי בטווח רדיוס מסביב לתא הבסיס
        Vector2Int chosenCell = baseCell;
        bool canPlace = TryFindPlacementCell(baseCell, out chosenCell);

        if (canPlace)
            lastValidCell = chosenCell;
        else
            lastValidCell = null;

        // Keep dragged shape always at full opacity
        SetAlpha(1f);

        UpdateGhostPreview(chosenCell, canPlace);

        // עדכון היילייט של שורות/עמודות שעומדות להימחק
        if (board != null)
        {
            if (canPlace && lastValidCell.HasValue)
            {
                if (previewBuffer == null)
                    previewBuffer = new System.Collections.Generic.List<Vector2Int>();

                var cellsToClear = board.GetPreviewClearCells(shape, lastValidCell.Value, previewBuffer);
                board.SetPreviewClearCells(cellsToClear);

                bool isPreviewingClear = cellsToClear != null && cellsToClear.Count > 0;
                // Guard with beganDrag so this doesn't fire on the initial OnPointerDown
                // call (which also runs UpdatePlacementFeedback at the shape's resting
                // position) — that would stack this sound directly on top of the
                // click-pickup sound on every single grab.
                if (isPreviewingClear && !wasPreviewingClear && beganDrag && SoundManager.instance != null)
                    SoundManager.instance.PlayLineClearPossible();
                wasPreviewingClear = isPreviewingClear;
            }
            else
            {
                board.ClearPreviewClear();
                wasPreviewingClear = false;
            }
        }
    }

    /// <summary>
    /// מחפש תא חוקי להצבת הצורה, החל מהתא הנתון ובטווח רדיוס ghostSnapRadius מסביבו.
    /// אם הרדיוס 0 – בודק רק את התא הנתון (התנהגות ישנה).
    /// </summary>
    private bool TryFindPlacementCell(Vector2Int baseCell, out Vector2Int chosenCell)
    {
        chosenCell = baseCell;

        int radius = Mathf.Max(ghostSnapRadius, 0);
        if (radius == 0)
        {
            bool canPlaceBase = boardPlacer.CanPlaceShape(shape, baseCell);
            return canPlaceBase;
        }

        bool foundAny = false;
        float bestDistSq = float.MaxValue;
        Vector3 shapePos = aim;

        for (int dx = -radius; dx <= radius; dx++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                Vector2Int testCell = new Vector2Int(baseCell.x + dx, baseCell.y + dy);

                if (!board.IsInside(testCell))
                    continue;

                if (!boardPlacer.CanPlaceShape(shape, testCell))
                    continue;

                // מודדים מרחק בין מרכז התא למיקום הצורה כדי לבחור את התא הקרוב ביותר
                Vector3 cellWorld = board.GridToWorld(testCell);
                float distSq = (cellWorld - shapePos).sqrMagnitude;

                if (!foundAny || distSq < bestDistSq)
                {
                    foundAny = true;
                    bestDistSq = distSq;
                    chosenCell = testCell;
                }
            }
        }

        return foundAny;
    }

    private const int GhostOrderDrop = 50;

    private void EnsureGhostCreated()
    {
        if (currentGhost != null || board == null || shape == null)
            return;

        Shape source = ghostPrefab != null ? ghostPrefab : shape;

        currentGhost = Instantiate(source, board.transform);
        
        // Use the target scale (full size) instead of current scale
        Vector3 targetScale = usePressScale ? originalScale * pressedScaleFactor : originalScale;
        currentGhost.transform.localScale = targetScale;

        // לכבות קוליידרים על ה-Ghost כדי שלא ישפיעו על פיזיקה / קלט
        var colliders = currentGhost.GetComponentsInChildren<Collider2D>();
        foreach (var col in colliders)
        {
            col.enabled = false;
        }

        // להוריד את ה-sortingOrder של ה-Ghost כדי שיהיה מתחת לצורה הנגררת
        // The ghost is a copy of the raised piece: it goes down far enough that its symbols and
        // signs (up to +10 over its blocks) stay under the dragged blocks too.
        var ghostRenderers = currentGhost.GetComponentsInChildren<Renderer>(true);
        foreach (var r in ghostRenderers)
        {
            r.sortingOrder -= GhostOrderDrop;
        }

        // להסיר ThemeBlock מה-Ghost כדי שלא ידרוס את האלפה
        var themeBlocks = currentGhost.GetComponentsInChildren<ThemeBlock>();
        foreach (var tb in themeBlocks)
        {
            Destroy(tb);
        }

        // להפוך את ה-Ghost לשקוף יותר
        ApplyGhostAlpha();

        currentGhost.gameObject.SetActive(false);
    }

    private Color currentGhostColor;

    private void ApplyGhostAlpha()
    {
        if (currentGhost == null) return;

        // The place it will land shows the piece's own colours, clearly enough to follow the piece from cell to cell.
        currentGhostColor = new Color(1f, 1f, 1f, 0.4f);

        var renderers = currentGhost.GetComponentsInChildren<SpriteRenderer>();
        foreach (var r in renderers)
        {
            if (r == null) continue;
            r.color = currentGhostColor;
        }
    }

    private void RefreshGhostColor()
    {
        if (currentGhost == null) return;
        var renderers = currentGhost.GetComponentsInChildren<SpriteRenderer>();
        foreach (var r in renderers)
        {
            if (r == null) continue;
            r.color = currentGhostColor;
        }
    }

    private void UpdateGhostPreview(Vector2Int targetCell, bool canPlace)
    {
        if (currentGhost == null)
            return;

        if (!canPlace)
        {
            currentGhost.gameObject.SetActive(false);
            return;
        }

        // למקם את ה-Ghost כך שיהיה "מודבק" לגריד מתחת לצורה
        Vector3 snappedWorld = board.GridToWorld(targetCell);
        Vector3 delta = snappedWorld - transform.position;

        if (!currentGhost.gameObject.activeSelf)
            currentGhost.gameObject.SetActive(true);

        currentGhost.transform.position = shape.transform.position + delta;

        // Refresh color every frame to prevent overrides
        RefreshGhostColor();
    }

    private void HideAndDestroyGhost()
    {
        if (currentGhost == null)
            return;

        Destroy(currentGhost.gameObject);
        currentGhost = null;
    }
}
