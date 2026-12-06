using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
#if FIREBASE_ENABLED
using Firebase.Firestore;
#endif

namespace GameCloud
{
    /// <summary>
    /// Firestore document users/{uid}: the cross-game profile (avatar, shared currency, display
    /// name). Every game on this Firebase project reads and writes this same document, so it's
    /// how "the same account, the same avatar, coins that carry over" works across games.
    /// Per-game data (a game's own coins/high score/settings) lives separately - see
    /// CloudSaveService&lt;T&gt;, which writes to users/{uid}/games/{gameId} instead.
    /// </summary>
    public class SharedProfileService
    {
        const string Collection = "users";
        readonly FirebaseService firebase;

        public SharedProfileService(FirebaseService firebase) { this.firebase = firebase; }

        public async Task<SharedProfile> LoadAsync()
        {
#if FIREBASE_ENABLED
            if (!firebase.IsReady) return null;
            try
            {
                var snap = await FirebaseFirestore.DefaultInstance
                    .Collection(Collection).Document(firebase.UserId).GetSnapshotAsync();
                if (!snap.Exists) return null;
                if (snap.TryGetValue("json", out string json) && !string.IsNullOrEmpty(json))
                    return JsonUtility.FromJson<SharedProfile>(json);
            }
            catch (Exception e) { Debug.LogWarning("[SharedProfile] Load failed: " + e.Message); }
            return null;
#else
            await Task.Yield();
            return null;
#endif
        }

        public async Task<bool> SaveAsync(SharedProfile data)
        {
#if FIREBASE_ENABLED
            if (!firebase.IsReady || data == null) return false;
            try
            {
                var doc = new Dictionary<string, object>
                {
                    { "json", JsonUtility.ToJson(data) },
                    { "displayName", data.displayName },
                    { "avatar", data.avatar },
                    { "sharedPoints", data.sharedPoints },
                    { "updatedAt", FieldValue.ServerTimestamp },
                };
                await FirebaseFirestore.DefaultInstance
                    .Collection(Collection).Document(firebase.UserId)
                    .SetAsync(doc, SetOptions.MergeAll);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("[SharedProfile] Save failed: " + e.Message); return false; }
#else
            await Task.Yield();
            return false;
#endif
        }
    }
}
