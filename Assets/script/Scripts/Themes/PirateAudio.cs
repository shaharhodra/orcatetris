using System.Collections.Generic;
using UnityEngine;

// The pirate sounds, voice and music, in Resources/PirateAudio (see SOURCES.md there). They stand in
// for the clips set on SoundManager in every mode; a name without a file leaves the old clip.
public static class PirateAudio
{
    private const string Folder = "PirateAudio/";
    private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();

    /// <summary>The pirate clip of this name, or null when there is none.</summary>
    public static AudioClip Clip(string name)
    {
        if (!clips.TryGetValue(name, out AudioClip clip))
            clips[name] = clip = Resources.Load<AudioClip>(Folder + name);
        return clip;
    }

    /// <summary>The gun sound for clearing this many lines at once.</summary>
    public static string GunsFor(int lines) =>
        lines >= 4 ? "broadside" : lines == 3 ? "cannon_3" : lines == 2 ? "cannon_2" : "cannon_1";

    private static string lastCall;

    // One of a combo's calls, never the same one twice running.
    private static string CallFor(int combo)
    {
        string[] calls = ComboLadder.CallsFor(combo);
        if (calls == null) return null;
        int i = Random.Range(0, calls.Length);
        if (calls[i] == lastCall) i = (i + 1) % calls.Length;
        return lastCall = calls[i];
    }

    /// <summary>The voice line for a big word, such as "COMBO 3" or "GREAT!"; null when nothing is said.</summary>
    public static string VoiceFor(string word)
    {
        if (string.IsNullOrEmpty(word)) return null;
        if (ComboLadder.NumberIn(word) > 0) return CallFor(ComboLadder.NumberIn(word));
        switch (word)
        {
            case "GREAT!": return "voice_great";
            case "AMAZING!": return "voice_amazing";
            case "CLEAN SWEEP!": return "voice_clean_sweep";
            case "NEW BEST!": return "voice_new_best";
            default: return null;
        }
    }
}
