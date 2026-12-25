using System;

/// <summary>
/// Block Armada's scoring rule, as in the HTML game. Used in Classic only;
/// Adventure keeps the old per-cell scoring.
///
///   placing a piece      1 point per cell
///   clearing lines       10 x lines² x streak bonus, where the streak bonus grows by 0.5 for each
///                        clearing move in a row, up to x3.5 (a streak of 6)
///   special tiles        3 points for each extra cell they clear, and every starfish set off
///                        doubles the clearing points of that move
///   clearing the board   50 more
///
/// A move that clears nothing ends the streak.
/// </summary>
public sealed class BlockArmadaScoreRules
{
    public static int PointsPerPlacedCell => GameSettings.GetInt(RemoteConfigKeys.BaPointsPerPlacedCell);
    public static int LineBase => GameSettings.GetInt(RemoteConfigKeys.BaLineBase);
    public static double StreakStep => GameSettings.GetDouble(RemoteConfigKeys.BaStreakStep);
    public static int MaxStreakSteps => GameSettings.GetInt(RemoteConfigKeys.BaMaxStreakSteps);
    public static int PointsPerExtraCell => GameSettings.GetInt(RemoteConfigKeys.BaPointsPerExtraCell);
    public static int BoardClearBonus => GameSettings.GetInt(RemoteConfigKeys.BaBoardClearBonus);

    /// <summary>Clearing moves in a row so far, this one included once scored.</summary>
    public int Streak { get; private set; }

    /// <summary>What the last move earned for its clear alone, without the placed cells or the empty-board bonus.</summary>
    public int LastClearPoints { get; private set; }

    public void Reset()
    {
        Streak = 0;
        LastClearPoints = 0;
    }

    /// <summary>Goes on with a game left in the middle.</summary>
    public void Resume(int streak)
    {
        Streak = streak;
        LastClearPoints = 0;
    }

    /// <summary>Points for one move, and moves the streak along.</summary>
    public int ScoreMove(int placedCells, int linesCleared, bool boardCleared, int extraCells = 0, int stars = 0)
    {
        int points = Math.Max(0, placedCells) * PointsPerPlacedCell;
        LastClearPoints = 0;
        if (linesCleared <= 0)
        {
            Streak = 0;
            return points;
        }

        Streak++;
        double streakBonus = 1 + Math.Min(Streak - 1, MaxStreakSteps) * StreakStep;
        double clearing = LineBase * linesCleared * linesCleared * streakBonus + Math.Max(0, extraCells) * PointsPerExtraCell;
        clearing *= Math.Pow(2, Math.Max(0, stars));
        LastClearPoints = (int)Math.Round(clearing, MidpointRounding.AwayFromZero);
        points += LastClearPoints;
        if (boardCleared)
            points += BoardClearBonus;
        return points;
    }
}
