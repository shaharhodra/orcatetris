using UnityEngine;

// The loading screen in Block Armada art: the beach background and the
// BLOCK ARMADA title in place of TETRA RUSH, on the same sprite renderers.
// The ORCAAA! opening plays over it (BlockArmadaSplash).
// Turn useBlockArmada off to get the original loading screen back.
public class BlockArmadaLoading : MonoBehaviour
{
    [SerializeField] private bool useBlockArmada = true;
    [SerializeField] private SpriteRenderer background;
    [SerializeField] private SpriteRenderer titleTop;       // was TETRA
    [SerializeField] private SpriteRenderer titleBottom;    // was RUSH

    // Same places as on the home screen (game px on the 195x422 grid).
    private static readonly Rect BlockTitleRect = new Rect(34.5f, 22f, 126f, 34f);
    private static readonly Rect ArmadaTitleRect = new Rect(20.5f, 58f, 154f, 34f);

    // The opening screen covers all this, from the first frame until the home screen is up.
    private void Awake()
    {
        if (useBlockArmada) BlockArmadaSplash.Play();
    }

    private void Start()
    {
        if (!useBlockArmada) return;
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        Camera cam = Camera.main;
        if (decor == null || cam == null || !cam.orthographic) return;

        Fit(background, decor.homeBackground, new Rect(0f, 0f, BlockArmadaLayout.W, BlockArmadaLayout.H), cam);
        Fit(titleTop, decor.titleBlock, BlockTitleRect, cam);
        Fit(titleBottom, decor.titleArmada, ArmadaTitleRect, cam);
    }

    // Puts a sprite over a game-pixel rect of the camera's view, covering the
    // view like the home screen does (cropped at the bottom when wider).
    private static void Fit(SpriteRenderer sr, Sprite sprite, Rect r, Camera cam)
    {
        if (sr == null || sprite == null) return;
        sr.sprite = sprite;
        sr.color = Color.white;

        float viewH = cam.orthographicSize * 2f, viewW = viewH * cam.aspect;
        float s = Mathf.Max(viewW / BlockArmadaLayout.W, viewH / BlockArmadaLayout.H);   // world units per game px
        float spare = viewH - BlockArmadaLayout.H * s;
        float top = cam.transform.position.y + viewH * 0.5f - (spare < 0f ? 0f : spare * 0.5f);
        float left = cam.transform.position.x - BlockArmadaLayout.W * s * 0.5f;

        Vector3 centre = new Vector3(left + (r.x + r.width * 0.5f) * s, top - (r.y + r.height * 0.5f) * s, sr.transform.position.z);
        Vector2 size = sprite.bounds.size;
        Vector3 parentScale = sr.transform.parent != null ? sr.transform.parent.lossyScale : Vector3.one;
        Vector2 scale = new Vector2(r.width * s / size.x, r.height * s / size.y);
        sr.transform.position = centre - (Vector3)Vector2.Scale(sprite.bounds.center, scale);   // in case the pivot is off-centre
        sr.transform.localScale = new Vector3(scale.x / parentScale.x, scale.y / parentScale.y, 1f);
    }
}
