using UnityEditor;
using UnityEngine;

// Tools > Block Armada > Features: test aids for the Block Armada features (always on in Classic).
public static class BlockArmadaFeatureMenu
{
    private const string Root = "Tools/Block Armada/Features/";

    [MenuItem(Root + "Test: Specials On Every Tray", false, 200)]
    private static void EveryTray()
    {
        bool on = PlayerPrefs.GetInt(BlockArmadaSpecialBlock.TestEveryTrayPref, 0) != 1;
        PlayerPrefs.SetInt(BlockArmadaSpecialBlock.TestEveryTrayPref, on ? 1 : 0);
        PlayerPrefs.Save();
        Debug.Log($"[BlockArmada] Specials on every tray (test): {(on ? "ON" : "off")}");
    }

    [MenuItem(Root + "Test: Specials On Every Tray", true)]
    private static bool EveryTrayCheck()
    {
        Menu.SetChecked(Root + "Test: Specials On Every Tray", PlayerPrefs.GetInt(BlockArmadaSpecialBlock.TestEveryTrayPref, 0) == 1);
        return true;
    }

    // Play mode only, in the Adventure lobby: shows or hides the daily gift popup with "+2", to see
    // its look. Display only: no levels are granted and the day's gift is not used.
    [MenuItem(Root + "Test: Preview Lobby Gift", false, 205)]
    private static void PreviewLobbyGift()
    {
        var gift = Application.isPlaying ? Object.FindFirstObjectByType<GiftPopupController>(FindObjectsInactive.Include) : null;
        if (gift == null)
        {
            Debug.Log("[BlockArmada] Enter Play mode in the Adventure lobby first.");
            return;
        }
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var root = typeof(GiftPopupController).GetField("popupRoot", flags)?.GetValue(gift) as GameObject;
        var reward = typeof(GiftPopupController).GetField("rewardText", flags)?.GetValue(gift) as TMPro.TextMeshProUGUI;
        if (root == null) return;
        bool show = !root.activeSelf || root.transform.localScale.x < 0.5f;
        if (reward != null) reward.text = "+2";
        root.SetActive(show);
        root.transform.localScale = show ? Vector3.one : Vector3.zero;
    }

    private static int fxPreview;

    // Play mode only: plays the next special tile's effect (keg, anchor, tide, hourglass, starfish,
    // treasure, A) on a board cell, to see it without lining the tile up. Effects only: nothing
    // is cleared or scored.
    [MenuItem(Root + "Test: Play Next Special Effect", false, 204)]
    private static void PlayNextSpecialEffect()
    {
        var board = Application.isPlaying ? Object.FindFirstObjectByType<GridBoard>() : null;
        if (board == null)
        {
            Debug.Log("[BlockArmada] Enter Play mode in Classic first.");
            return;
        }
        BlockArmadaSpecial[] all = { BlockArmadaSpecial.Bomb, BlockArmadaSpecial.Anchor, BlockArmadaSpecial.Tide,
            BlockArmadaSpecial.Hourglass, BlockArmadaSpecial.Star, BlockArmadaSpecial.Chest, BlockArmadaSpecial.OrcaA1 };
        BlockArmadaSpecial type = all[fxPreview++ % all.Length];
        var cell = new Vector2Int(3, 2);
        BlockArmadaSpecialBlock.RaiseFired(type, cell, board.GridToWorld(cell));
        Debug.Log("[BlockArmada] Effect: " + type);
    }

    private static int popupPreview;

    // Play mode only: shows the Adventure popups one after another (start, failed, complete, none)
    // so their look can be checked without playing a level to its end. Shows them only; it runs
    // none of their logic.
    [MenuItem(Root + "Test: Preview Adventure Popups", false, 203)]
    private static void PreviewAdventurePopups()
    {
        if (!Application.isPlaying)
        {
            Debug.Log("[BlockArmada] Enter Play mode in an Adventure level first.");
            return;
        }
        System.Type[] types = { typeof(AdventureLevelStartPopup), typeof(AdventureLevelFailPopup), typeof(AdventureLevelCompletePopup) };
        popupPreview = (popupPreview + 1) % (types.Length + 1);
        for (int i = 0; i < types.Length; i++)
        {
            Object p = Object.FindFirstObjectByType(types[i], FindObjectsInactive.Include);
            if (p == null) continue;
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var root = types[i].GetField("popupRoot", flags)?.GetValue(p) as GameObject;
            var overlay = types[i].GetField("overlay", flags)?.GetValue(p) as UnityEngine.UI.Image;
            var panel = types[i].GetField("popupPanel", flags)?.GetValue(p) as RectTransform;
            bool show = popupPreview == i + 1;
            if (root != null) root.SetActive(show);
            if (panel != null)
            {
                panel.localScale = Vector3.one;
                var cg = panel.GetComponent<CanvasGroup>();
                if (cg != null) cg.alpha = 1f;
            }
            if (show && overlay != null)
            {
                overlay.gameObject.SetActive(true);
                Color c = overlay.color;
                c.a = 0.75f;
                overlay.color = c;
            }
        }
        if (popupPreview == 0)
        {
            var anyOverlay = Object.FindFirstObjectByType<AdventureLevelFailPopup>(FindObjectsInactive.Include);
            var o = anyOverlay == null ? null : typeof(AdventureLevelFailPopup).GetField("overlay",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(anyOverlay) as UnityEngine.UI.Image;
            if (o != null) o.gameObject.SetActive(false);
        }
        Debug.Log("[BlockArmada] Popup preview: " + (popupPreview == 0 ? "none" : types[popupPreview - 1].Name));
    }

    [MenuItem(Root + "Test: Reset Tutorial Cards", false, 202)]
    private static void ResetTutorialCards()
    {
        PlayerPrefs.DeleteKey(BlockArmadaTutorial.SeenPref);
        PlayerPrefs.Save();
        Debug.Log("[BlockArmada] Tutorial cards reset: each shows again the next time it comes up.");
    }

    [MenuItem(Root + "Test: First-Launch Tutorial Again", false, 203)]
    private static void ResetFirstMove()
    {
        PlayerPrefs.DeleteKey(BlockArmadaFirstMove.SeenPref);
        PlayerPrefs.DeleteKey(BlockArmadaFirstMove.OldTutorialPref);
        PlayerPrefs.Save();
        Debug.Log("[BlockArmada] The next game shows the first-launch tutorial, in any mode.");
    }

    [MenuItem(Root + "Test: Enemies Early", false, 201)]
    private static void EnemiesEarly()
    {
        bool on = PlayerPrefs.GetInt(BlockArmadaEnemies.TestEarlyPref, 0) != 1;
        PlayerPrefs.SetInt(BlockArmadaEnemies.TestEarlyPref, on ? 1 : 0);
        PlayerPrefs.Save();
        Debug.Log($"[BlockArmada] Enemies early (test): {(on ? "ON" : "off")}");
    }

    [MenuItem(Root + "Test: Enemies Early", true)]
    private static bool EnemiesEarlyCheck()
    {
        Menu.SetChecked(Root + "Test: Enemies Early", PlayerPrefs.GetInt(BlockArmadaEnemies.TestEarlyPref, 0) == 1);
        return true;
    }
}
