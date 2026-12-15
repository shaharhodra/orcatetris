using System.Collections.Generic;

/// <summary>
/// Block Armada's alert banners, kept free of Unity so they can be tested. Used in Classic only.
/// As in the HTML game, each kind has its own
/// words, colours, icon and sound; one shows at a time for <see cref="Duration"/> seconds and the
/// rest wait in line. The HTML game raises three of them: CLOSING IN! when the clock drops into
/// its last quarter, CLOSE CALL! when lines clear with 6 seconds or less left, and ORCA IS HERE!
/// when the orca comes. The other kinds are kept here for their look, as the HTML keeps them.
/// </summary>
public static class BlockArmadaAlertRules
{
    public enum Kind { Hurry, Shark, Full, Pirate, Orca, Close, Wave, Safe }

    /// <summary>How long one banner stays, in seconds (in, hold, out).</summary>
    public static float Duration => GameSettings.GetFloat(RemoteConfigKeys.BaAlertSeconds);

    /// <summary>A clear with this many seconds or fewer left is a close call.</summary>
    public static float CloseCallSeconds => GameSettings.GetFloat(RemoteConfigKeys.BaCloseCallSeconds);

    /// <summary>The words and the plate's colours (light, accent, base, shade, dark), as hex.</summary>
    public struct Look
    {
        public string Text, Light, Accent, Base, Shade, Dark, Sound;
        public Look(string text, string l, string a, string b, string sh, string d, string sound)
        {
            Text = text; Light = l; Accent = a; Base = b; Shade = sh; Dark = d; Sound = sound;
        }
    }

    public static readonly Dictionary<Kind, Look> Looks = new Dictionary<Kind, Look>
    {
        { Kind.Hurry, new Look("HURRY UP!", "#fff6c4", "#ffd84a", "#f5a90c", "#b97800", "#5a3400", "hurry") },
        { Kind.Shark, new Look("CLOSING IN!", "#ffd0cb", "#ff6a6a", "#e0364a", "#9e1a32", "#4a0a16", "alertShark") },
        { Kind.Full, new Look("BOARD FULL!", "#ffe0bd", "#ffb05a", "#f07a1a", "#b84e00", "#4a2000", "alertFull") },
        { Kind.Pirate, new Look("PIRATES!", "#e6d9ff", "#9a7bd6", "#6a4cb8", "#3f2a80", "#1c1038", "pirates") },
        { Kind.Orca, new Look("ORCA IS HERE!", "#ffd0cb", "#ff6a6a", "#c41c34", "#8a1020", "#3a0610", null) },
        { Kind.Close, new Look("CLOSE CALL!", "#d8fbff", "#3fe0f5", "#0e8fb0", "#0b6480", "#063040", null) },
        { Kind.Wave, new Look("BIGGER WAVES!", "#d8ecff", "#5aa8f5", "#2f6fd6", "#1b4a9e", "#0a2252", "wave") },
        { Kind.Safe, new Look("SAFE!", "#d9ffe4", "#7cf0a2", "#3fd277", "#249a55", "#0b4a2c", "alertSafe") },
    };

    /// <summary>Danger banners land with a shudder and carry hazard stripes.</summary>
    public static bool IsHot(Kind k) => k == Kind.Shark || k == Kind.Full;

    /// <summary>The clock's zone: 0 above half, 1 above a quarter, 2 in the last quarter.</summary>
    public static int Zone(float fraction) => fraction > 0.5f ? 0 : fraction > 0.25f ? 1 : 2;

    /// <summary>CLOSING IN! comes when the clock moves down into the last quarter (not when it starts there).</summary>
    public static bool EntersDanger(int oldZone, int newZone) => newZone > oldZone && newZone == 2;

    /// <summary>Lines cleared with the clock at or under <see cref="CloseCallSeconds"/> (before the clear's time bonus).</summary>
    public static bool IsCloseCall(int lines, float secondsLeftBefore) =>
        lines > 0 && secondsLeftBefore > 0f && secondsLeftBefore <= CloseCallSeconds;

    /// <summary>The line of banners: one showing, the rest waiting.</summary>
    public class Queue
    {
        private readonly List<Kind> waiting = new List<Kind>();

        public Kind? Showing { get; private set; }
        public float ShownAt { get; private set; }
        public IReadOnlyList<Kind> Waiting => waiting;

        /// <summary>Asks for a banner. The one already showing is not asked twice; a close call jumps the line.</summary>
        public void Raise(Kind kind)
        {
            if (Showing == kind) return;
            waiting.Remove(kind);
            if (kind == Kind.Close)
            {
                if (Showing.HasValue) waiting.Insert(0, Showing.Value);
                Showing = null;
                waiting.Insert(0, kind);
            }
            else waiting.Add(kind);
        }

        /// <summary>Moves time on; returns the kind that starts showing now, if one does.</summary>
        public Kind? Tick(float now)
        {
            if (Showing.HasValue && now - ShownAt > Duration) Showing = null;
            if (Showing.HasValue || waiting.Count == 0) return null;
            Showing = waiting[0];
            waiting.RemoveAt(0);
            ShownAt = now;
            return Showing;
        }

        public void Clear()
        {
            Showing = null;
            waiting.Clear();
        }
    }
}
