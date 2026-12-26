using System.Collections.Generic;

/// <summary>
/// Block Armada's tutorial cards, as in the HTML game, kept free of Unity so they can be tested.
/// Used in Classic only. The first
/// time a tile or an enemy shows up, a card explains it: a green NEW POWER! card for what helps,
/// a red WATCH OUT! card for what hurts. Each card is shown once per player.
/// </summary>
public static class BlockArmadaTutorialRules
{
    public struct Card
    {
        public string Title;
        public string Body;
        public bool Good;
        public Card(string title, string body, bool good) { Title = title; Body = body; Good = good; }
    }

    public const string Bomb = "bomb", Anchor = "anchor", Tide = "tide", Hourglass = "repair", Star = "star",
        Chest = "chest", OrcaLetter = "orcaA", Shark = "sharkHeart",
        Battle = "battle", Shot = "shipShot";

    // Shown with a finger on the dimmed game instead of a card, once each: a piece goes in the save box,
    // the orca's button is tapped, and her strike is aimed.
    public const string ChestDemo = "chestDemo", OrcaDemo = "orcaDemo", AimDemo = "aimDemo";

    public static readonly Dictionary<string, Card> Cards = new Dictionary<string, Card>
    {
        { Bomb, new Card("POWDER KEG", "CLEAR ITS LINE AND IT BLOWS UP EVERYTHING AROUND IT", true) },
        { Anchor, new Card("ANCHOR", "CLEAR ITS LINE AND IT SINKS, TAKING ITS WHOLE COLUMN DOWN", true) },
        { Tide, new Card("TIDE", "CLEAR ITS LINE AND A WAVE WASHES ITS ROW AND ITS COLUMN", true) },
        { Hourglass, new Card("HOURGLASS", "CLEAR IT TO GIVE YOUR SHIP A HEART BACK", true) },
        { OrcaLetter, new Card("ORCA LETTER", "THERE ARE 3 DIFFERENT ONES. CLEAR THEM ALL TO SPELL ORCAAA AND CALL THE ORCA. ONCE PER GAME", true) },
        { Chest, new Card("TREASURE", "CLEAR ITS LINE TO EARN A SAVE BOX. DROP A PIECE IN IT TO KEEP IT FOR LATER. ONE USE", true) },
        { Star, new Card("STARFISH", "CLEAR IT TO DOUBLE THE POINTS OF THAT MOVE", true) },
        { Battle, new Card("SEA BATTLE", "EVERY LINE YOU CLEAR FIRES AT THE PIRATES. SINK THEM AND YOUR SHIP GETS STRONGER", true) },
        { Shot, new Card("THEY AIM AT US", "CLEAR A LINE BEFORE THEY FIRE TO STOP THE SHOT, OR YOUR SHIP LOSES A HEART", false) },
        { Shark, new Card("SHARK BITE", "CLEAR IT BEFORE ITS COUNT HITS 0, OR IT BITES A HEART OFF YOUR SHIP", false) },
    };

    /// <summary>The card key for a special tile, or null if it has none.</summary>
    public static string KeyFor(BlockArmadaSpecial special)
    {
        switch (special)
        {
            case BlockArmadaSpecial.Bomb: return Bomb;
            case BlockArmadaSpecial.Anchor: return Anchor;
            case BlockArmadaSpecial.Tide: return Tide;
            case BlockArmadaSpecial.Star: return Star;
            case BlockArmadaSpecial.Hourglass: return Hourglass;
            case BlockArmadaSpecial.Chest: return Chest;
            case BlockArmadaSpecial.OrcaA1:
            case BlockArmadaSpecial.OrcaA2:
            case BlockArmadaSpecial.OrcaA3: return OrcaLetter;
            case BlockArmadaSpecial.Shark: return Shark;
            case BlockArmadaSpecial.Skull: return Shot;
            default: return null;
        }
    }

    /// <summary>
    /// The cards waiting to be shown, in the order they came up. A card already shown (to this player,
    /// in any game) or already waiting is not added again; one still waiting when a game restarts
    /// comes again next time.
    /// </summary>
    public class CardQueue
    {
        private readonly ISet<string> seen;
        private readonly Queue<string> waiting = new Queue<string>();

        public CardQueue(ISet<string> seen) { this.seen = seen; }

        public int Count => waiting.Count;

        /// <summary>Returns whether the card was added.</summary>
        public bool Teach(string key)
        {
            if (string.IsNullOrEmpty(key) || !Cards.ContainsKey(key) || seen.Contains(key) || waiting.Contains(key)) return false;
            waiting.Enqueue(key);
            return true;
        }

        /// <summary>The next card to show; it counts as seen from now on.</summary>
        public string Next()
        {
            if (waiting.Count == 0) return null;
            string key = waiting.Dequeue();
            seen.Add(key);
            return key;
        }

        public void Clear() => waiting.Clear();
    }
}
