using UnityEngine;

// Pirate mode: sees that no piece has a place on the board and offers the revive, so that nobody
// waits for the clock to run out. The check after each placed piece misses some of these: a piece
// put in the save box is not a placed one, and an empty box counts as a move for the last piece.
// Built by BlockArmadaHud, next to the clock.
public class BlockArmadaStuck : MonoBehaviour
{
    private const float LookEvery = 0.25f;
    private const float OfferAfter = 1f;            // the last piece and its clear are seen first
    private const float OfferAfterWithBox = 4f;     // time to put the last piece in the box

    private ShapeTrayManager tray;
    private ReviveManager revive;
    private float lookIn, stuckFor;
    private bool offeredWithBox;

    private void Start()
    {
        tray = FindFirstObjectByType<ShapeTrayManager>();
        revive = FindFirstObjectByType<ReviveManager>();
    }

    private void Update()
    {
        BlockArmadaTimer timer = BlockArmadaTimer.Current;
        if (tray == null || revive == null || timer == null || !timer.Running || ShapeDragHandler.InputBlocked) return;

        lookIn -= Time.deltaTime;
        if (lookIn > 0f) return;
        lookIn = LookEvery;

        if (tray.AnyPieceFits())
        {
            stuckFor = 0f;
            offeredWithBox = false;
            return;
        }

        stuckFor += LookEvery;
        if (Holding()) return;

        if (!tray.HasAnyMoveAvailable())
        {
            if (stuckFor < OfferAfter) return;
            stuckFor = 0f;
            revive.RequestRevive();
        }
        else if (!offeredWithBox && stuckFor >= OfferAfterWithBox)
        {
            offeredWithBox = true;
            revive.OfferReviveBesideBox();
        }
    }

    // A piece is under the finger.
    private bool Holding()
    {
        foreach (Shape shape in tray.GetAvailableShapes())
            if (shape.TryGetComponent(out ShapeDragHandler handler) && handler.IsHeld) return true;
        BlockArmadaHold hold = BlockArmadaHold.Current;
        return hold != null && hold.Held != null && hold.Held.TryGetComponent(out ShapeDragHandler held) && held.IsHeld;
    }
}
