using System.Collections.Generic;

/// <summary>The special tiles Block Armada deals into Classic.</summary>
public enum BlockArmadaSpecial
{
    None = 0,
    Bomb = 1,    // powder keg: clears the 3x3 around it
    Anchor = 2,  // clears its whole column
    Tide = 3,    // clears its whole row and column
    Star = 4,    // starfish: doubles the points of the move that clears it
    Hourglass = 5, // gives our ship a heart back (dealt only in the battle)
    Shark = 6,   // enemy: bites a heart off our ship when its count runs out (never dealt)
    Skull = 7,   // the pirates' cannonball: only its picture is used now, as a sign (never dealt)
    Chest = 8,   // treasure chest: clearing it opens the save box (Classic, chest and hold switch)
    OrcaA1 = 9,  // the three A tiles: clear all three to spell ORCAAA and call the orca (orca switch)
    OrcaA2 = 10,
    OrcaA3 = 11,
}

/// <summary>
/// Block Armada's special tile rules, as in the HTML game, kept free of Unity so they can be tested.
///
/// Dealing: from the third tray on, a fresh tray has a 1 in 4 chance that one random block of one
/// random piece is special. Bombs come twice as often as the others.
///
/// Clearing: a special goes off when its cell is cleared, by a line or by another special, so
/// specials can set each other off in a chain.
/// </summary>
public static class BlockArmadaSpecialRules
{
    public static int FirstTrayWithSpecials => GameSettings.GetInt(RemoteConfigKeys.BaFirstSpecialTray);
    public static double DealChance => GameSettings.GetDouble(RemoteConfigKeys.BaSpecialChance);

    /// <summary>What a dealt special can be; a bomb is listed twice so it comes twice as often.</summary>
    public static readonly BlockArmadaSpecial[] DealPool =
    {
        BlockArmadaSpecial.Bomb, BlockArmadaSpecial.Bomb, BlockArmadaSpecial.Anchor,
        BlockArmadaSpecial.Tide, BlockArmadaSpecial.Star,
    };

    /// <summary>The pool with the battle on: hourglasses come as often as bombs, as in the HTML game.</summary>
    public static readonly BlockArmadaSpecial[] DealPoolWithHourglass =
    {
        BlockArmadaSpecial.Bomb, BlockArmadaSpecial.Bomb, BlockArmadaSpecial.Hourglass, BlockArmadaSpecial.Hourglass,
        BlockArmadaSpecial.Anchor, BlockArmadaSpecial.Tide, BlockArmadaSpecial.Star,
    };

    /// <summary>The pool when the chest and hold box is on: two chests, as in the HTML game.</summary>
    public static BlockArmadaSpecial[] Pool(bool withHourglass, bool withChest)
    {
        var pool = new List<BlockArmadaSpecial>(withHourglass ? DealPoolWithHourglass : DealPool);
        if (withChest) { pool.Add(BlockArmadaSpecial.Chest); pool.Add(BlockArmadaSpecial.Chest); }
        return pool.ToArray();
    }

    /// <summary>Whether the tray with this number (counting from 1) gets a special, for a roll in [0, 1).</summary>
    public static bool ShouldDeal(int trayNumber, double roll) =>
        trayNumber >= FirstTrayWithSpecials && roll < DealChance;

    /// <summary>The special for a roll in [0, 1).</summary>
    public static BlockArmadaSpecial Pick(double roll, bool withHourglass = false, bool withChest = false)
    {
        var pool = withChest ? Pool(withHourglass, true) : withHourglass ? DealPoolWithHourglass : DealPool;
        int i = (int)(roll * pool.Length);
        if (i < 0) i = 0;
        if (i >= pool.Length) i = pool.Length - 1;
        return pool[i];
    }

    /// <summary>
    /// Sets off every special inside <paramref name="clear"/> and marks the cells they reach, until
    /// nothing new goes off. Both arrays are indexed [x, y]. Returns how many starfish went off.
    /// </summary>
    public static int Expand(BlockArmadaSpecial[,] specials, bool[,] clear) => Expand(specials, clear, out _);

    /// <summary>As above, also counting the hourglasses that went off.</summary>
    public static int Expand(BlockArmadaSpecial[,] specials, bool[,] clear, out int hourglasses) =>
        Expand(specials, clear, out hourglasses, out _);

    /// <summary>As above, also counting the chests that went off.</summary>
    public static int Expand(BlockArmadaSpecial[,] specials, bool[,] clear, out int hourglasses, out int chests) =>
        Expand(specials, clear, out hourglasses, out chests, out _);

    /// <summary>As above, also counting the ORCA letters cleared.</summary>
    public static int Expand(BlockArmadaSpecial[,] specials, bool[,] clear, out int hourglasses, out int chests, out int letters)
    {
        hourglasses = 0;
        chests = 0;
        letters = 0;
        int width = clear.GetLength(0), height = clear.GetLength(1);
        var fired = new bool[width, height];
        var queue = new Queue<(int x, int y)>();
        int stars = 0;

        void Mark(int x, int y)
        {
            if (x < 0 || y < 0 || x >= width || y >= height) return;
            clear[x, y] = true;
            if (!fired[x, y] && specials[x, y] != BlockArmadaSpecial.None)
            {
                fired[x, y] = true;
                queue.Enqueue((x, y));
            }
        }

        for (int x = 0; x < width; x++)
            for (int y = 0; y < height; y++)
                if (clear[x, y]) Mark(x, y);

        while (queue.Count > 0)
        {
            var (x, y) = queue.Dequeue();
            switch (specials[x, y])
            {
                case BlockArmadaSpecial.Bomb:
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                            Mark(x + dx, y + dy);
                    break;
                case BlockArmadaSpecial.Anchor:
                    for (int j = 0; j < height; j++) Mark(x, j);
                    break;
                case BlockArmadaSpecial.Tide:
                    for (int j = 0; j < height; j++) Mark(x, j);
                    for (int i = 0; i < width; i++) Mark(i, y);
                    break;
                case BlockArmadaSpecial.Star:
                    stars++;
                    break;
                case BlockArmadaSpecial.Hourglass:
                    hourglasses++;
                    break;
                case BlockArmadaSpecial.Chest:
                    chests++;
                    break;
                case BlockArmadaSpecial.OrcaA1:
                case BlockArmadaSpecial.OrcaA2:
                case BlockArmadaSpecial.OrcaA3:
                    letters++;
                    break;
            }
        }

        return stars;
    }
}
