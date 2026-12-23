/// <summary>Which big word Block Armada shows for a clearing move, as in the HTML game.</summary>
public static class BlockArmadaWordRules
{
    /// <summary>
    /// GREAT! for two lines at once and AMAZING! for three or more; from the second clearing move
    /// in a row the word is COMBO n, with the other one small under it. word is null when one
    /// line is cleared on its own.
    /// </summary>
    public static void ForMove(int lines, int streak, out string word, out string sub)
    {
        string praise = lines >= 3 ? "AMAZING!" : lines == 2 ? "GREAT!" : null;
        if (streak >= 2)
        {
            word = "COMBO " + streak;
            sub = praise;
        }
        else
        {
            word = praise;
            sub = null;
        }
    }
}
