using System;
using System.IO;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

/// <summary>
/// Import settings for the Block Armada art pack in Assets/art/BlockArmada (see its README.md).
/// The art is pixel art at 2 PNG pixels per game pixel (4 for the two home-screen ships), so every
/// texture is a Point-filtered, uncompressed sprite with no mipmaps, at 100 pixels per unit per
/// density step (200 / 400), which matches the pack's FBX scale.
/// Sprite sheets in sheets/ are sliced from their JSON, frame by frame, with stable sprite IDs so
/// references survive a reimport.
/// </summary>
public class BlockArmadaArtImporter : AssetPostprocessor
{
    private const string Root = "Assets/art/BlockArmada/";
    private const string SheetsRoot = Root + "sheets/";
    private const string Smooth = Root + "png/splash/";        // the opening's logo and fin are drawn, not pixel art

    [Serializable] private class SheetFrame { public int x, y, w, h, ms; }
    [Serializable] private class SheetData { public string image; public SheetFrame[] frames; public int density = 2; public float[] pivot; }

    // Bump when the settings below change, so Unity reimports the pack with them.
    public override uint GetVersion() => 3;

    private void OnPreprocessTexture()
    {
        string path = assetPath.Replace('\\', '/');
        if (!path.StartsWith(Root, StringComparison.Ordinal)) return;

        var importer = (TextureImporter)assetImporter;
        SheetData sheet = path.StartsWith(SheetsRoot, StringComparison.Ordinal) ? ReadSheet(path) : null;
        int density = sheet != null ? Mathf.Max(1, sheet.density) : DensityFromName(path);

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = sheet != null ? SpriteImportMode.Multiple : SpriteImportMode.Single;
        importer.spritePixelsPerUnit = BoardPixelsPerUnit(path) ?? 100 * density;
        importer.filterMode = path.StartsWith(Smooth, StringComparison.Ordinal) ? FilterMode.Bilinear : FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;   // pixel art: no tight mesh cutting into edge pixels
        settings.spriteExtrude = 0;
        settings.spriteBorder = NineSliceBorder(path);
        importer.SetTextureSettings(settings);

        if (sheet != null) SliceSheet(importer, path, sheet);
    }

    // Board pieces are sized for this game's board, not the pack's FBX scale: in Block Armada a
    // cell is 22 game px, and here a cell is 0.5 world units (GridBoard.cellSize), so one game px
    // is 0.5 / 22 world units and the art (2 PNG px per game px) is 88 PNG px per world unit.
    // The sprites sit under prefab scales, which the PPU divides out: blocks are 0.62 in the
    // shape prefabs, the cell sprite is 0.47 in GridCell.prefab. A gem (19 game px) then takes
    // 19/22 of a cell and a slot (21 game px) 21/22, as in Block Armada.
    private const float WorldPxPerUnit = 2f * 22f / 0.5f;          // 88
    private const float BlockPrefabScale = 0.62f;
    private const float CellSpritePrefabScale = 0.47f;

    private static float? BoardPixelsPerUnit(string path)
    {
        bool sheet = path.StartsWith(SheetsRoot, StringComparison.Ordinal);
        string rel = path.Substring((sheet ? SheetsRoot : Root + "png/").Length);
        if (rel.StartsWith("board/gems/") || rel.StartsWith("board/special/"))
            return WorldPxPerUnit * BlockPrefabScale;
        if (rel.StartsWith("board/slots/"))
            return WorldPxPerUnit * CellSpritePrefabScale;
        return null;
    }

    // The blank boxes and buttons stretch to any width as 9-slice sprites: their rounded
    // corners and outline (10 PNG px) keep their size.
    private static Vector4 NineSliceBorder(string path)
    {
        const string Png = Root + "png/";
        string rel = path.StartsWith(Png, StringComparison.Ordinal) ? path.Substring(Png.Length) : "";
        if (rel == "ui/hud/hud_box_blank.png" || rel.StartsWith("ui/buttons/blank/"))
            return new Vector4(10, 10, 10, 10);
        if (rel == "ui/panels/panel_pause.png" || rel == "ui/panels/panel_end.png")
            return new Vector4(16, 16, 16, 16);   // stretched to fit the Adventure popups
        return Vector4.zero;
    }

    /// <summary>The home-screen ships carry 4 PNG pixels per game pixel, everything else 2.</summary>
    private static int DensityFromName(string path)
    {
        string file = Path.GetFileName(path);
        return path.Contains("/ships/") && file.Contains("_home") ? 4 : 2;
    }

    private static SheetData ReadSheet(string pngPath)
    {
        string json = Path.ChangeExtension(pngPath, ".json");
        if (!File.Exists(json)) return null;
        try { return JsonUtility.FromJson<SheetData>(File.ReadAllText(json)); }
        catch (Exception e) { Debug.LogWarning($"[BlockArmadaArtImporter] Could not read {json}: {e.Message}"); return null; }
    }

    private static void SliceSheet(TextureImporter importer, string path, SheetData sheet)
    {
        if (sheet.frames == null || sheet.frames.Length == 0) return;
        int texH = PngHeight(path);
        if (texH <= 0) { Debug.LogWarning($"[BlockArmadaArtImporter] Could not read the size of {path}"); return; }

        Vector2 pivot = sheet.pivot != null && sheet.pivot.Length == 2 ? new Vector2(sheet.pivot[0], 1f - sheet.pivot[1]) : new Vector2(.5f, .5f);
        string baseName = Path.GetFileNameWithoutExtension(path).Replace("_sheet", "");
        var rects = new SpriteRect[sheet.frames.Length];
        for (int i = 0; i < rects.Length; i++)
        {
            var f = sheet.frames[i];
            string name = $"{baseName}_{i:00}";
            rects[i] = new SpriteRect
            {
                name = name,
                rect = new Rect(f.x, texH - f.y - f.h, f.w, f.h),   // JSON is top-left origin, Unity bottom-left
                alignment = SpriteAlignment.Custom,
                pivot = pivot,
                spriteID = StableId(path + "#" + i),
            };
        }

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        provider.SetSpriteRects(rects);
        var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (names != null)
        {
            var pairs = new SpriteNameFileIdPair[rects.Length];
            for (int i = 0; i < rects.Length; i++) pairs[i] = new SpriteNameFileIdPair(rects[i].name, rects[i].spriteID);
            names.SetNameFileIdPairs(pairs);
        }
        provider.Apply();
    }

    /// <summary>Height from the PNG header (IHDR), read before Unity has loaded the texture.</summary>
    private static int PngHeight(string path)
    {
        try
        {
            using var s = File.OpenRead(path);
            var b = new byte[24];
            if (s.Read(b, 0, 24) < 24) return -1;
            return (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23];
        }
        catch { return -1; }
    }

    private static GUID StableId(string key)
    {
        using var md5 = System.Security.Cryptography.MD5.Create();
        byte[] h = md5.ComputeHash(System.Text.Encoding.UTF8.GetBytes(key));
        return new GUID(BitConverter.ToString(h).Replace("-", "").ToLowerInvariant());
    }
}
