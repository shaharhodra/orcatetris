using UnityEngine;

// Pirate mode: sees that the player has no move left and offers the revive, so that nobody waits for
// the pirates to sink us. The check after each placed piece misses a piece put in the save box, which is
// not a placed one. An open, empty box is a move for the last piece: no revive then, the player is to
// find out alone that the piece can be saved.
// Built by BlockArmadaHud, with the battle.
public class BlockArmadaStuck : MonoBehaviour
{
    private const float LookEvery = 0.25f;
    private const float OfferAfter = 1f;            // the last piece and its clear are seen first

    private ShapeTrayManager tray;
    private ReviveManager revive;
    private float lookIn, stuckFor;

    private void Start()
    {
        tray = FindFirstObjectByType<ShapeTrayManager>();
        revive = FindFirstObjectByType<ReviveManager>();
    }

    private void Update()
    {
        BlockArmadaBattleRun run = BlockArmadaBattleRun.Current;
        if (tray == null || revive == null || run == null || !run.Running || ShapeDragHandler.InputBlocked) return;

        lookIn -= Time.deltaTime;
        if (lookIn > 0f) return;
        lookIn = LookEvery;

        if (tray.HasAnyMoveAvailable())
        {
            stuckFor = 0f;
            return;
        }

        stuckFor += LookEvery;
        if (stuckFor < OfferAfter || Holding()) return;
        stuckFor = 0f;
        revive.RequestRevive();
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
