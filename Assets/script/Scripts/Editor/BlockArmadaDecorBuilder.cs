using System.IO;
using UnityEditor;
using UnityEngine;

// Creates and fills Assets/themes/BlockArmada/Resources/BA_Decor.asset with the
// ship animation frames from the art pack, so nobody has to drag 16 sprites by
// hand. Runs after every script reload and only writes when something is missing.
[InitializeOnLoad]
public static class BlockArmadaDecorBuilder
{
    private const string Folder = "Assets/themes/BlockArmada/Resources";
    private const string AssetPath = Folder + "/" + BlockArmadaDecor.ResourcePath + ".asset";
    private const string Ships = "Assets/art/BlockArmada/png/ships/";
    private const string Background = "Assets/art/BlockArmada/png/backgrounds/game_background_clean.png";
    private const string ThemesFolder = "Assets/themes/BlockArmada";

    static BlockArmadaDecorBuilder()
    {
        EditorApplication.delayCall += Build;
        // Also right before entering Play, in case Play was pressed before the
        // delayed call above got a chance to run.
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode) Build();
        };
    }

    [MenuItem("Tools/Block Armada/Rebuild Decor Asset")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) return;

        LinkBackgrounds();

        Sprite[] hero = LoadFrames("hero_ship");
        Sprite[] pirate = LoadFrames("pirate_ship");
        if (hero == null || pirate == null) return;      // art not imported yet

        var decor = AssetDatabase.LoadAssetAtPath<BlockArmadaDecor>(AssetPath);
        if (decor != null && Same(decor.heroShip, hero) && Same(decor.pirateShip, pirate)) return;

        if (decor == null)
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            decor = ScriptableObject.CreateInstance<BlockArmadaDecor>();
            AssetDatabase.CreateAsset(decor, AssetPath);
        }
        decor.heroShip = hero;
        decor.pirateShip = pirate;
        EditorUtility.SetDirty(decor);
        AssetDatabase.SaveAssets();
        Debug.Log("[Block Armada] Decor asset updated: " + AssetPath);
    }

    // Points every Block Armada theme at the clean game background (the one
    // without a board painted into it), resolving the sprite through the asset
    // database so the reference is always the one Unity actually imported.
    private static void LinkBackgrounds()
    {
        var bg = AssetDatabase.LoadAssetAtPath<Sprite>(Background);
        if (bg == null)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(Background);
            var found = new System.Text.StringBuilder();
            foreach (var a in all) found.Append(a == null ? "null" : a.GetType().Name + " '" + a.name + "'").Append(", ");
            Debug.LogWarning("[Block Armada] Clean background sprite not found at " + Background +
                             ". Assets at that path: " + (all.Length == 0 ? "none" : found.ToString()));
            return;
        }
        foreach (string guid in AssetDatabase.FindAssets("t:ThemeData", new[] { ThemesFolder }))
        {
            var theme = AssetDatabase.LoadAssetAtPath<ThemeData>(AssetDatabase.GUIDToAssetPath(guid));
            if (theme == null || theme.backgroundSprite == bg) continue;
            theme.backgroundSprite = bg;
            EditorUtility.SetDirty(theme);
            Debug.Log("[Block Armada] Background linked on theme " + theme.name);
        }
        AssetDatabase.SaveAssets();
    }

    private static Sprite[] LoadFrames(string ship)
    {
        var frames = new Sprite[8];
        for (int i = 0; i < frames.Length; i++)
        {
            frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{Ships}{ship}/{ship}_{i:00}.png");
            if (frames[i] == null) return null;
        }
        return frames;
    }

    private static bool Same(Sprite[] a, Sprite[] b)
    {
        if (a == null || a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }
}
