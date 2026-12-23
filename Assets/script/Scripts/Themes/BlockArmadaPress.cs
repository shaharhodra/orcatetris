using UnityEngine;
using UnityEngine.EventSystems;

// How far a button is pushed in: down 2 game pixels under the finger, and a small bounce as it is
// let go, as in the HTML game. Whoever places the button takes Dy into account.
public class BlockArmadaPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    /// <summary>A button acts this long after the finger is lifted, so that the bounce is seen (seconds).</summary>
    public const float ActsAfter = .15f;

    private bool down;
    private float downAt = float.NegativeInfinity, upAt = float.NegativeInfinity;

    /// <summary>Game pixels down.</summary>
    public float Dy
    {
        get
        {
            float now = Time.unscaledTime;
            if (down) return Mathf.Round(2f * BlockArmadaPixelArt.EaseOut((now - downAt) / .06f));
            float up = (now - upAt) * 1000f;
            return up > 500f ? 0f : Mathf.Round(2f * Mathf.Exp(-up / 70f) * Mathf.Cos(up / 32f));
        }
    }

    public void OnPointerDown(PointerEventData _)
    {
        down = true;
        downAt = Time.unscaledTime;
    }

    public void OnPointerUp(PointerEventData _)
    {
        down = false;
        upAt = Time.unscaledTime;
    }

    private void OnDisable() => down = false;
}
