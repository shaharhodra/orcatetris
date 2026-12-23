using DG.Tweening;
using UnityEngine;

// A gem the pirates locked in chains (Classic). Clearing its line breaks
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

    /// <summary>The gem is free at once; the chain is seen to snap after a delay in seconds, when the shot gets there.</summary>
    public static void Break(GameObject blockObject, float delay = 0f)
    {
        if (blockObject == null) return;
        var chain = blockObject.GetComponent<BlockArmadaChain>();
        if (chain == null) return;
        if (chain.overlay != null) Destroy(chain.overlay.gameObject, delay);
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
