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
        if (!BlockArmadaSounds.All.TryGetValue(name, out BlockArmadaSounds.Tone[] tones)) return null;
        float[] data = BlockArmadaSounds.Render(tones, Rate);
        clip = AudioClip.Create("BA_" + name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        clips[name] = clip;
        return clip;
    }
}
