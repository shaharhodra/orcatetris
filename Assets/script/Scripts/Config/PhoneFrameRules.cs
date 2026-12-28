using System;

/// <summary>
/// The phone-shaped part of a wide screen that the game is played in: a folding phone, a tablet, a
/// browser window. The game is laid out for a tall phone, by the screen's width; on a nearly square
/// screen the top row and the ships would take the height and leave a tiny board.
/// </summary>
public static class PhoneFrameRules
{
    /// <summary>Screens up to this wide for their height are played on whole: every ordinary phone, up to 9:16.</summary>
    public const float WidestPhone = 9f / 16f;

    public static bool Needed(int screenWidth, int screenHeight) =>
        screenWidth > 0 && screenHeight > 0 && screenWidth > screenHeight * WidestPhone + 1f;

    /// <summary>The frame's width in screen pixels: the whole screen's when no frame is needed.</summary>
    public static int Width(int screenWidth, int screenHeight)
    {
        if (!Needed(screenWidth, screenHeight)) return screenWidth;
        int width = Math.Max(1, (int)Math.Round(screenHeight * WidestPhone));
        return (screenWidth - width) % 2 == 0 ? width : width + 1;      // as much sea on both sides
    }

    /// <summary>Where the frame's left edge is, in screen pixels.</summary>
    public static int Left(int screenWidth, int screenHeight) => (screenWidth - Width(screenWidth, screenHeight)) / 2;

    /// <summary>
    /// A canvas's scale for a reference size, as Unity's CanvasScaler has it with "match width or
    /// height" (0 = width, 1 = height).
    /// </summary>
    public static float Scale(float width, float height, float referenceWidth, float referenceHeight, float match)
    {
        double w = Math.Log(width / referenceWidth, 2), h = Math.Log(height / referenceHeight, 2);
        return (float)Math.Pow(2, w + (h - w) * match);
    }
}
