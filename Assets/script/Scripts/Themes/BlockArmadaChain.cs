using DG.Tweening;
using UnityEngine;

// A gem the pirates locked in chains (Classic, enemies switch on). Clearing its line breaks
// the chain and leaves the gem; clearing it again clears it.
public class BlockArmadaChain : MonoBehaviour
{
    private SpriteRenderer overlay;
    private SpriteRenderer block;

    public static bool IsChained(GameObject blockObject) =>
        blockObject != null && blockObject.GetComponent<BlockArmadaChain>() != null;

    public static void Lock(GameObject blockObject)
    {
        if (blockObject == null || IsChained(blockObject)) return;
        var chain = blockObject.AddComponent<BlockArmadaChain>();
        chain.block = blockObject.GetComponent<SpriteRenderer>();
        BlockArmadaDecor decor = BlockArmadaDecor.Load();
        chain.overlay = BlockArmadaFx.Overlay(chain.block, "BA_Chain", decor != null ? decor.chainOverlay : null, 3);
        if (chain.overlay != null)
        {
            // The chain slams on.
            Transform t = chain.overlay.transform;
            Vector3 size = t.localScale;
            t.localScale = size * 2.2f;
            t.DOScale(size, 0.2f).SetEase(Ease.InQuad).SetLink(chain.overlay.gameObject);
        }
    }

    public static void Break(GameObject blockObject)
    {
        if (blockObject == null) return;
        var chain = blockObject.GetComponent<BlockArmadaChain>();
        if (chain == null) return;
        if (chain.overlay != null)
        {
            GameObject o = chain.overlay.gameObject;
            o.transform.SetParent(null, true);
            var seq = DOTween.Sequence();
            seq.Append(o.transform.DOMoveY(o.transform.position.y + 0.6f, 0.35f).SetEase(Ease.OutQuad));
            seq.Join(chain.overlay.DOFade(0f, 0.35f));
            seq.OnComplete(() => Destroy(o));
            seq.SetLink(o);
        }
        blockObject.transform.DOKill(true);
        blockObject.transform.DOPunchScale(Vector3.one * 0.2f, 0.25f, 6, 0.5f);
        Destroy(chain);
    }

    private void LateUpdate()
    {
        if (overlay == null || block == null) return;
        overlay.sortingLayerID = block.sortingLayerID;
        overlay.sortingOrder = block.sortingOrder + 3;
        overlay.enabled = block.enabled;
    }
}
