using System;
using UnityEngine;

namespace GameCloud
{
    /// <summary>
    /// The cross-game profile: Firestore users/{uid}, the SAME document every game on this
    /// Firebase project reads and writes. Keep this tiny and game-agnostic - anything specific to
    /// one game (its own coins, high score, settings) belongs in that game's own save data instead,
    /// stored at users/{uid}/games/{gameId} via CloudSaveService&lt;T&gt;.
    /// </summary>
    [Serializable]
    public class SharedProfile
    {
        public string displayName;
        public string avatar = "default";
        public int sharedPoints;
        public long updatedAtUtcTicks;

        public void Sanitize()
        {
            if (string.IsNullOrEmpty(avatar)) avatar = "default";
            sharedPoints = Mathf.Max(0, sharedPoints);
        }
    }
}
