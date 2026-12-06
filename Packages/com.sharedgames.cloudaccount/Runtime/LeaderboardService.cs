using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
#if FIREBASE_ENABLED
using Firebase.Firestore;
#endif

namespace GameCloud
{
    public struct LeaderboardEntry
    {
        public string Name;
        public int Score;
        public bool IsMe;
    }

    /// <summary>
    /// Firestore collection leaderboards/{gameId}/entries/{uid}: { name, score, updatedAt }.
    /// Namespaced per game (like CloudSaveService&lt;T&gt;) so a second game sharing this Firebase
    /// project doesn't overwrite this game's leaderboard entries with its own, unrelated scores.
    /// </summary>
    public class LeaderboardService
    {
        readonly FirebaseService firebase;
        readonly string gameId;

        public LeaderboardService(FirebaseService firebase, string gameId)
        {
            this.firebase = firebase;
            this.gameId = gameId;
        }

#if FIREBASE_ENABLED
        CollectionReference Entries()
        {
            return FirebaseFirestore.DefaultInstance.Collection("leaderboards").Document(gameId).Collection("entries");
        }
#endif

        public async Task SubmitAsync(string playerName, int score)
        {
#if FIREBASE_ENABLED
            if (!firebase.IsReady) return;
            try
            {
                var doc = new Dictionary<string, object>
                {
                    { "name", playerName ?? "Player" },
                    { "score", score },
                    { "updatedAt", FieldValue.ServerTimestamp },
                };
                await Entries().Document(firebase.UserId).SetAsync(doc);
            }
            catch (Exception e) { Debug.LogWarning("[Leaderboard:" + gameId + "] Submit failed: " + e.Message); }
#else
            await Task.Yield();
#endif
        }

        public async Task<List<LeaderboardEntry>> GetTopAsync(int count = 20)
        {
            var list = new List<LeaderboardEntry>();
#if FIREBASE_ENABLED
            if (!firebase.IsReady) return list;
            try
            {
                var snap = await Entries().OrderByDescending("score").Limit(count).GetSnapshotAsync();
                foreach (var d in snap.Documents)
                {
                    d.TryGetValue("name", out string n);
                    d.TryGetValue("score", out long s);
                    list.Add(new LeaderboardEntry { Name = n ?? "Player", Score = (int)s, IsMe = d.Id == firebase.UserId });
                }
            }
            catch (Exception e) { Debug.LogWarning("[Leaderboard:" + gameId + "] Fetch failed: " + e.Message); }
#else
            await Task.Yield();
#endif
            return list;
        }
    }
}
