using System;
using System.Collections.Generic;

/// <summary>
/// Block Armada's sounds, kept free of Unity so they can be tested. The HTML game makes every
/// sound on the fly from short tones (an oscillator whose pitch slides from one frequency to
/// another, with a fast attack and an exponential fade); this holds the same tones and renders
/// them into samples. Used only by the Block Armada features in Classic.
/// </summary>
public static class BlockArmadaSounds
{
    public enum Wave { Sine, Triangle, Square, Sawtooth }

    public struct Tone
    {
        public float From, To, Duration, Volume, Delay;
        public Wave Wave;
        public Tone(float from, float to, float duration, Wave wave, float volume, float delay = 0f)
        {
            From = from; To = to; Duration = duration; Wave = wave; Volume = volume; Delay = delay;
        }
    }

    /// <summary>How much louder than the web version the tones are made (before the soft limit).</summary>
    public const float Drive = 5f;

    private const Wave Sin =Wave.Sine, Tri = Wave.Triangle, Sq = Wave.Square, Saw = Wave.Sawtooth;

    private static Tone T(float f0, float f1, float d, Wave w, float v, float delay = 0f) => new Tone(f0, f1, d, w, v, delay);

    private static Tone[] Notes(float[] notes, float d, Wave w, float v, float step, float bend = 1f, float delay = 0f)
    {
        var list = new Tone[notes.Length];
        for (int i = 0; i < notes.Length; i++) list[i] = T(notes[i], notes[i] * bend, d, w, v, delay + i * step);
        return list;
    }

    // It sounds as the first gem bursts (BlockArmadaClearRules.FirstPopMs).
    private static Tone[] Rise(float note) => new[] { T(note, note, .22f, Tri, .06f, .2f), T(note * 2f, note * 2f, .14f, Sin, .02f, .2f) };

    /// <summary>Every sound, by name, as in the HTML game.</summary>
    public static readonly Dictionary<string, Tone[]> All = new Dictionary<string, Tone[]>
    {
        // Our ship's guns, clearing a line.
        { "cannon", new[] { T(110, 40, .28f, Saw, .07f), T(70, 30, .32f, Sq, .05f, .02f) } },

        { "gun0", new[] { T(110, 40, .28f, Saw, .07f), T(70, 30, .32f, Sq, .05f, .02f) } },
        { "gun1", new[] { T(120, 44, .28f, Saw, .07f), T(76, 32, .32f, Sq, .05f, .02f) } },
        { "gun2", new[] { T(100, 36, .28f, Saw, .07f), T(64, 28, .32f, Sq, .05f, .02f) } },
        { "shipGrows", Notes(new[] { 523f, 659f, 784f, 1047f }, .2f, Tri, .08f, .09f) },

        // Special tiles going off.
        { "bomb", new[] { T(140, 34, .5f, Saw, .18f), T(70, 28, .6f, Sin, .34f), T(2400, 300, .15f, Sq, .03f) } },
        { "anchorDrop", new[] { T(900, 140, .25f, Tri, .09f) } },
        { "anchorLand", new[] { T(120, 40, .4f, Sin, .34f), T(260, 90, .2f, Sq, .05f) } },
        { "tide", new[] { T(200, 900, .45f, Sin, .12f), T(400, 1500, .45f, Tri, .04f, .05f), T(3000, 800, .3f, Saw, .015f, .1f) } },
        { "hourglass", Notes(new[] { 784f, 988f, 1175f }, .12f, Tri, .06f, .07f, 1.5f) },
        { "star", new[] { T(1047, 1047, .1f, Tri, .07f), T(1319, 1319, .1f, Tri, .07f, .08f), T(1568, 1568, .25f, Tri, .07f, .16f) } },
        { "starLand", new[] { T(1568, 2093, .15f, Tri, .07f) } },
        { "chest", Notes(new[] { 659f, 880f, 1047f, 1319f }, .12f, Tri, .07f, .06f, 1.01f) },
        { "letter0", new[] { T(660, 880, .14f, Tri, .08f) } },
        { "letter1", new[] { T(880, 1100, .14f, Tri, .08f) } },
        { "letter2", new[] { T(1100, 1320, .14f, Tri, .08f) } },
        { "fullTime", Notes(new[] { 523f, 659f, 784f, 1047f, 1319f }, .18f, Tri, .07f, .06f, 1f, .05f) },

        // A combo's steps (ComboLadder.StepSound): higher with each clearing move in a row, then three that take turns.
        { "rise0", Rise(523f) }, { "rise1", Rise(587f) }, { "rise2", Rise(659f) }, { "rise3", Rise(784f) },
        { "rise4", Rise(880f) }, { "rise5", Rise(1047f) }, { "rise6", Rise(1175f) }, { "rise7", Rise(1319f) },
        { "rise8", Rise(1397f) }, { "rise9", Rise(1568f) }, { "rise10", Rise(1760f) },

        // The save box.
        { "stash", new[] { T(700, 400, .15f, Tri, .06f) } },
        { "boxPoof", new[] { T(900, 500, .12f, Tri, .06f) } },

        // The orca.
        { "orcaArrive", Notes(new[] { 523f, 659f, 784f, 1047f }, .35f, Tri, .06f, .05f) },
        { "orcaAim", new[] { T(660, 990, .1f, Tri, .07f), T(990, 1320, .12f, Tri, .06f, .08f) } },
        { "orcaCancel", new[] { T(600, 400, .08f, Tri, .05f) } },
        { "orcaStrike", new[] { T(140, 34, .5f, Saw, .18f), T(70, 28, .6f, Sin, .34f), T(200, 900, .45f, Sin, .1f, .05f) } },
        { "orcaDive", new[] { T(1400, 200, .2f, Saw, .07f) } },
        // The cut, her rise, the seven letters landing, the shout, and off she goes.
        { "orcaCall", new[] { T(120, 60, .3f, Saw, .16f), T(900, 200, .16f, Sq, .05f), T(180, 420, .3f, Tri, .1f, .12f),
            T(110, 50, .09f, Sq, .09f, .43f), T(392, 392, .1f, Tri, .08f, .43f), T(110, 50, .09f, Sq, .09f, .508f), T(440, 440, .1f, Tri, .08f, .508f),
            T(110, 50, .09f, Sq, .09f, .586f), T(494, 494, .1f, Tri, .08f, .586f), T(110, 50, .09f, Sq, .09f, .664f), T(587, 587, .1f, Tri, .08f, .664f),
            T(110, 50, .09f, Sq, .09f, .742f), T(659, 659, .1f, Tri, .08f, .742f), T(110, 50, .09f, Sq, .09f, .82f), T(784, 784, .1f, Tri, .08f, .82f),
            T(110, 50, .09f, Sq, .09f, .898f), T(1047, 1047, .3f, Tri, .08f, .898f),
            T(260, 620, .22f, Saw, .08f, 1f), T(620, 440, .3f, Saw, .07f, 1.2f), T(200, 1400, .2f, Tri, .08f, 1.3f) } },

        // The pirates and the shark.
        { "shotFire", new[] { T(220, 50, .25f, Saw, .14f), T(90, 40, .3f, Sin, .2f) } },
        { "jaws", new[] { T(90, 300, .16f, Saw, .06f) } },
        { "sharkHere", new[] { T(140, 70, .3f, Saw, .1f) } },
        { "pirates", new[] { T(196, 196, .12f, Sq, .05f), T(233, 233, .12f, Sq, .05f, .14f), T(294, 294, .2f, Sq, .05f, .28f) } },
        { "aim", new[] { T(330, 330, .08f, Sq, .05f), T(330, 330, .08f, Sq, .05f, .14f), T(262, 262, .16f, Sq, .05f, .28f) } },
        { "shotLand", new[] { T(150, 40, .35f, Sin, .34f), T(500, 150, .1f, Sq, .05f) } },
        { "blocked", new[] { T(900, 1400, .08f, Sq, .05f), T(1400, 2000, .08f, Sq, .04f, .08f) } },
        { "chainLock", new[] { T(600, 300, .1f, Sq, .06f), T(300, 200, .12f, Tri, .1f, .06f), T(1200, 1200, .04f, Sq, .03f, .18f) } },
        { "chainBreak", new[] { T(1600, 400, .14f, Sq, .06f), T(800, 200, .12f, Tri, .1f, .03f), T(2200, 2200, .05f, Sq, .03f, .1f) } },
        { "sharkArrive", new[] { T(110, 220, .25f, Saw, .1f), T(220, 110, .25f, Saw, .08f, .2f) } },
        { "sharkBite", new[] { T(150, 40, .4f, Saw, .18f), T(80, 40, .35f, Sq, .1f, .04f), T(1800, 200, .08f, Sq, .04f) } },

        // Alert banners (the others use "hurry", "pirates" and "wave").
        { "alertShark", new[] { T(520, 520, .11f, Saw, .05f), T(390, 390, .11f, Saw, .05f, .13f), T(520, 520, .11f, Saw, .05f, .26f),
            T(390, 390, .11f, Saw, .05f, .39f), T(520, 520, .11f, Saw, .05f, .52f), T(390, 390, .11f, Saw, .05f, .65f) } },
        { "alertFull", new[] { T(300, 240, .14f, Sq, .05f), T(300, 220, .18f, Sq, .05f, .18f) } },
        { "alertSafe", new[] { T(523, 523, .08f, Tri, .07f), T(659, 659, .08f, Tri, .07f, .08f), T(784, 784, .14f, Tri, .07f, .16f) } },

        // The last seconds before the pirates fire, waves and the end.
        { "tick", new[] { T(980, 980, .03f, Sq, .03f) } },
        { "tickLast", new[] { T(980, 980, .03f, Sq, .03f), T(660, 660, .08f, Sq, .05f) } },
        { "hurry", new[] { T(880, 880, .09f, Sq, .05f), T(880, 880, .09f, Sq, .05f, .16f) } },
        { "wave", new[] { T(220, 440, .3f, Saw, .05f), T(330, 660, .3f, Tri, .05f, .1f), T(440, 880, .35f, Tri, .05f, .2f) } },
        { "over", new[] { T(392, 196, .35f, Tri, .1f), T(294, 98, .7f, Sin, .14f, .25f) } },

        // Cards and screens.
        { "card", new[] { T(660, 990, .12f, Tri, .07f), T(990, 1320, .16f, Tri, .06f, .1f) } },
        { "cardClose", new[] { T(880, 660, .06f, Tri, .05f) } },
        { "pause", new[] { T(600, 500, .05f, Tri, .05f) } },
        { "press", new[] { T(700, 600, .04f, Sq, .04f), T(900, 1300, .06f, Tri, .06f, .1f) } },
        { "endRow0", new[] { T(520, 700, .07f, Tri, .07f) } },
        { "endRow1", new[] { T(640, 820, .07f, Tri, .07f) } },
        { "endRow2", new[] { T(760, 940, .07f, Tri, .07f) } },
        { "endRow3", new[] { T(880, 1060, .07f, Tri, .07f) } },
        { "countTick", new[] { T(1200, 1300, .025f, Sq, .02f) } },
        { "scoreDone", new[] { T(784, 1568, .2f, Tri, .08f) } },
        { "coin", new[] { T(1500, 1900, .05f, Sin, .05f) } },
        { "newBest", new[] { T(523, 523, .14f, Tri, .08f), T(659, 659, .14f, Tri, .08f, .09f), T(784, 784, .14f, Tri, .08f, .18f),
            T(1047, 1047, .14f, Tri, .08f, .27f), T(784, 784, .14f, Tri, .08f, .36f), T(1047, 1047, .14f, Tri, .08f, .45f), T(1319, 1319, .5f, Tri, .08f, .54f) } },
        { "buttons", new[] { T(660, 990, .1f, Tri, .07f) } },
    };

    /// <summary>How long a sound lasts, in seconds: its last tone's end, plus a short tail.</summary>
    public static float Length(Tone[] tones)
    {
        float end = 0f;
        foreach (Tone t in tones) end = Math.Max(end, t.Delay + t.Duration);
        return end + 0.03f;
    }

    /// <summary>Renders a sound into mono samples in -1..1.</summary>
    public static float[] Render(Tone[] tones, int sampleRate)
    {
        var buf = new float[Math.Max(1, (int)Math.Ceiling(Length(tones) * sampleRate))];
        foreach (Tone t in tones) Add(buf, sampleRate, t);
        // The web version's tones are quiet (volumes 0.02-0.34) because they are the only
        // sounds it has. Here they play next to the game's own clips, which peak around 0.6-0.75,
        // so they are driven up to sit near them, and a soft limit keeps loud ones (the bomb)
        // from clipping once they are mixed.
        for (int i = 0; i < buf.Length; i++) buf[i] = (float)Math.Tanh(buf[i] * Drive);
        return buf;
    }

    private static void Add(float[] buf, int rate, Tone t)
    {
        int start = (int)(t.Delay * rate), n = (int)(t.Duration * rate);
        double f0 = Math.Max(1.0, t.From), f1 = Math.Max(30.0, t.To), phase = 0.0;
        const double floor = 0.0001, attack = 0.008;
        for (int i = 0; i < n && start + i < buf.Length; i++)
        {
            double time = (double)i / rate, k = time / t.Duration;
            double freq = f0 * Math.Pow(f1 / f0, k);                         // exponential slide, as in the web version
            phase += freq / rate;
            phase -= Math.Floor(phase);
            double gain = time < attack
                ? floor * Math.Pow(t.Volume / floor, time / attack)              // fast exponential attack
                : t.Volume * Math.Pow(floor / t.Volume, (time - attack) / Math.Max(1e-4, t.Duration - attack));
            buf[start + i] += (float)(gain * Sample(t.Wave, phase));
        }
    }

    /// <summary>One cycle of a wave at a phase in 0..1.</summary>
    public static double Sample(Wave w, double phase)
    {
        switch (w)
        {
            case Wave.Triangle: return 1.0 - 4.0 * Math.Abs(phase - 0.5);
            case Wave.Square: return phase < 0.5 ? 1.0 : -1.0;
            case Wave.Sawtooth: return 2.0 * phase - 1.0;
            default: return Math.Sin(phase * 2.0 * Math.PI);
        }
    }
}
