using UnityEngine;

// The ships of Pirate mode's battle that the scenery (BlockArmadaDecor) does not have: our ship with
// one gun and with two, with red sails and in gold, and the last three pirate ships. Each is a strip
// of 8 frames, recoloured from the game's own ships, in Resources/BlockArmadaFleet, cut here once.
public static class BlockArmadaFleet
{
    private const string Folder = "BlockArmadaFleet/";
    private const int Frames = 8;
    private const float PixelsPerUnit = 200f;

    private static readonly string[] OurNames = { "ship_1", "ship_2", null, "ship_4", "ship_5" };
    private static readonly string[] PirateNames = { null, null, "pirate_3", "pirate_4", "pirate_5" };
    private static readonly Sprite[][] ours = new Sprite[OurNames.Length][], pirates = new Sprite[PirateNames.Length][];

    /// <summary>Our ship's frames at a level (0 to 4), or null when it is the scenery's own.</summary>
    public static Sprite[] Ours(int level) => Get(OurNames, ours, level);

    /// <summary>A kind of pirate ship (0 to 4), or null when it is the scenery's own.</summary>
    public static Sprite[] Pirates(int kind) => Get(PirateNames, pirates, kind);

    private static Sprite[] Get(string[] names, Sprite[][] cut, int i)
    {
        if (i < 0 || i >= names.Length || names[i] == null) return null;
        if (cut[i] != null && cut[i].Length > 0 && cut[i][0] != null) return cut[i];
        var strip = Resources.Load<Texture2D>(Folder + names[i]);
        if (strip == null) return null;
        float w = strip.width / (float)Frames;
        var frames = new Sprite[Frames];
        for (int f = 0; f < Frames; f++)
            frames[f] = Sprite.Create(strip, new Rect(f * w, 0f, w, strip.height), new Vector2(.5f, .5f), PixelsPerUnit, 0, SpriteMeshType.FullRect);
        return cut[i] = frames;
    }
}
