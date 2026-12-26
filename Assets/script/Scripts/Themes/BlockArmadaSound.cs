using System.Collections.Generic;
using UnityEngine;

// Plays Block Armada's sounds (see BlockArmadaSounds), made once into clips and played through
// the game's own SoundManager, so they follow its volume like every other sound. Only the Block
// Armada features in Classic call it.
public static class BlockArmadaSound
{
    private const int Rate = 44100;
    private static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
    private static readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();

    // Sounds that have a fuller, recorded-like version in Resources/PirateAudio. "cannon" is not here:
    // SoundManager.PlayLineClear already fires the guns for the same clear.
    private static readonly Dictionary<string, string> full = new Dictionary<string, string>
    {
        { "bomb", "cannon_3" }, { "orcaStrike", "broadside" }, { "shotFire", "cannon_far" }, { "shotLand", "cannon_1" },
        { "gun0", "cannon_1" }, { "gun1", "cannon_2" }, { "gun2", "cannon_3" }, { "shipGrows", "next_level" },
        { "tide", "splash" }, { "orcaDive", "splash" }, { "chest", "coins" }, { "wave", "bell" },
        { "rise1", "combo_2" }, { "rise2", "combo_3" }, { "rise3", "combo_4" }, { "rise4", "combo_5" }, { "rise5", "combo_6" },
        { "rise6", "combo_7" }, { "rise7", "combo_8" }, { "rise8", "combo_top_1" }, { "rise9", "combo_top_2" }, { "rise10", "combo_top_3" },
    };

    /// <summary>Plays a sound by name. The same sound twice within <paramref name="minGap"/> seconds plays once.</summary>
    public static void Play(string name, float minGap = 0.03f)
    {
        if (SoundManager.instance == null) return;
        float now = Time.unscaledTime;
        if (lastPlayed.TryGetValue(name, out float last) && now - last < minGap) return;
        AudioClip clip = Clip(name);
        if (clip == null) return;
        lastPlayed[name] = now;
        SoundManager.instance.PlaySfx(clip);
    }

    private static AudioClip Clip(string name)
    {
        if (clips.TryGetValue(name, out AudioClip clip) && clip != null) return clip;
        if (full.TryGetValue(name, out string file))
        {
            clip = PirateAudio.Clip(file);
            if (clip != null) return clips[name] = clip;
        }
        if (!BlockArmadaSounds.All.TryGetValue(name, out BlockArmadaSounds.Tone[] tones)) return null;
        float[] data = BlockArmadaSounds.Render(tones, Rate);
        clip = AudioClip.Create("BA_" + name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        clips[name] = clip;
        return clip;
    }
}
