/// <summary>
/// Block Armada's end screen, kept free of Unity so it can be tested. Used in Classic only:
/// why the run ended, and the four numbers
/// the end screen counts up (lines, best combo, powers used, shots blocked).
/// </summary>
public static class BlockArmadaEndRules
{
    public enum Reason { BoardFull, OutOfTime }

    public static string ReasonText(Reason why) => why == Reason.OutOfTime ? "OUT OF TIME" : "BOARD FULL";

    /// <summary>Whether a special tile counts as a power used when it goes off.</summary>
    public static bool IsPower(BlockArmadaSpecial s)
    {
        switch (s)
        {
            case BlockArmadaSpecial.Bomb:
            case BlockArmadaSpecial.Anchor:
            case BlockArmadaSpecial.Tide:
            case BlockArmadaSpecial.Star:
            case BlockArmadaSpecial.Hourglass:
            case BlockArmadaSpecial.Chest:
                return true;
            default:
                return false;
        }
    }

    /// <summary>How many powers went off: power tiles in the cells being cleared.</summary>
    public static int CountPowers(BlockArmadaSpecial[,] specials, bool[,] clear)
    {
        if (specials == null || clear == null) return 0;
        int n = 0;
        for (int x = 0; x < specials.GetLength(0); x++)
            for (int y = 0; y < specials.GetLength(1); y++)
                if (clear[x, y] && IsPower(specials[x, y])) n++;
        return n;
    }

    /// <summary>A new best only beats the best the run started with, and never with 0.</summary>
    public static bool IsNewBest(int score, int bestBefore) => score > 0 && score > bestBefore;

    /// <summary>The numbers of one run.</summary>
    public class RunStats
    {
        public int Lines { get; private set; }
        public int BestCombo { get; private set; }
        public int Powers { get; private set; }
        public int Blocked { get; private set; }
        private int streak;

        /// <summary>A move that cleared lines: the combo goes on.</summary>
        public void Cleared(int lines, int powers)
        {
            if (lines > 0)
            {
                Lines += lines;
                streak++;
                if (streak > BestCombo) BestCombo = streak;
            }
            Powers += powers;
        }

        /// <summary>A move that cleared nothing: the combo ends.</summary>
        public void Missed() => streak = 0;

        /// <summary>The orca struck: one power, and whatever lines and powers she set off.</summary>
        public void Strike(int powers) => Powers += 1 + powers;

        /// <summary>A cannon shot landed on a covered cell.</summary>
        public void ShotBlocked() => Blocked++;

        public void Save(SavedPirateGame game)
        {
            game.lines = Lines;
            game.bestCombo = BestCombo;
            game.powers = Powers;
            game.blocked = Blocked;
            game.comboNow = streak;
        }

        /// <summary>Goes on with a game left in the middle.</summary>
        public void Restore(SavedPirateGame game)
        {
            Lines = game.lines;
            BestCombo = game.bestCombo;
            Powers = game.powers;
            Blocked = game.blocked;
            streak = game.comboNow;
        }

        public void Reset()
        {
            Lines = BestCombo = Powers = Blocked = streak = 0;
        }
    }
}
