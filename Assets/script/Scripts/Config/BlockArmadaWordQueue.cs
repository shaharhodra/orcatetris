using System;
using System.Collections.Generic;

/// <summary>
/// When Pirate mode's words show, kept free of Unity so it can be tested. One at a time, and never behind
/// the game: a move's word (COMBO n, GREAT!, AMAZING!) gives way to the next move's, and is left out when
/// it would come late. News (SHIP SUNK!, WAVE n, SHIP LEVEL n, CLEAN SWEEP!, NEW BEST!) waits its turn.
/// Times are in ms.
/// </summary>
public class BlockArmadaWordQueue
{
    public class Slot
    {
        public float at, duration;
        public bool news;
        public float End => at + duration;
    }

    /// <summary>The next word may start this long before the last one's end, while it blinks out.</summary>
    public const float Overlap = 200f;
    /// <summary>A move's word that would come later than this after its time is left out.</summary>
    public const float MostWait = 500f;

    private readonly List<Slot> slots = new List<Slot>();
    public IReadOnlyList<Slot> Slots => slots;

    /// <summary>Takes a word that wants to show at slot.at; false if it is left out.</summary>
    public bool Add(Slot slot, float now)
    {
        Tidy(now);
        if (!slot.news)
        {
            slots.RemoveAll(s => !s.news && s.at > now);
            foreach (Slot s in slots)
                if (!s.news) s.duration = Math.Min(s.duration, slot.at - s.at);
        }
        float at = slot.at;
        foreach (Slot s in slots)
            if (slot.news || s.news) at = Math.Max(at, s.End - Overlap);
        if (!slot.news && at - slot.at > MostWait) return false;
        slot.at = at;
        slots.Add(slot);
        return true;
    }

    /// <summary>Drops the words whose time is over.</summary>
    public void Tidy(float now) => slots.RemoveAll(s => now >= s.End);

    public void Clear() => slots.Clear();
}
