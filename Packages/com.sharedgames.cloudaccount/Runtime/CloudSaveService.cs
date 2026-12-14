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
    /// Firestore document users/{uid}/games/{gameId}: { json, updatedAt, ...extraFields }.
    /// One instance per game, each with its own gameId and its own save-data type TData (anything
    /// JsonUtility can serialize). Namespaced under a per-game subcollection - rather than directly
    /// on users/{uid} - so other games sharing the same Firebase project/account don't overwrite
    /// each other's save. See SharedWallet for the one value that IS shared by design (users/{uid}.walletCoins).
    /// </summary>
    public class CloudSaveService<TData>
    {
        readonly FirebaseService firebase;
        readonly string gameId;

        public CloudSaveService(FirebaseService firebase, string gameId)
        {
            this.firebase = firebase;
            this.gameId = gameId;
        }

#if FIREBASE_ENABLED
        DocumentReference Doc()
        {
            return FirebaseFirestore.DefaultInstance
                .Collection("users").Document(firebase.UserId).Collection("games").Document(gameId);
        }
#endif

        public async Task<TData> LoadAsync()
        {
#if FIREBASE_ENABLED
            if (!firebase.IsReady) return default;
            try
            {
                var snap = await Doc().GetSnapshotAsync();
                if (!snap.Exists) return default;
                if (snap.TryGetValue("json", out string json) && !string.IsNullOrEmpty(json))
                    return JsonUtility.FromJson<TData>(json);
            }
            catch (Exception e) { Debug.LogWarning("[CloudSave:" + gameId + "] Load failed: " + e.Message); }
            return default;
#else
            await Task.Yield();
            return default;
#endif
        }

        /// <param name="extraFields">Optional extra top-level fields to mirror alongside json (e.g. for Firestore-console queries/leaderboards).</param>
        public async Task<bool> SaveAsync(TData data, Dictionary<string, object> extraFields = null)
        {
#if FIREBASE_ENABLED
            if (!firebase.IsReady || data == null) return false;
            try
            {
                var doc = extraFields != null ? new Dictionary<string, object>(extraFields) : new Dictionary<string, object>();
                doc["json"] = JsonUtility.ToJson(data);
                doc["updatedAt"] = FieldValue.ServerTimestamp;
                await Doc().SetAsync(doc, SetOptions.MergeAll);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("[CloudSave:" + gameId + "] Save failed: " + e.Message); return false; }
#else
            await Task.Yield();
            return false;
#endif
        }
    }
}
