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
    /// One coin balance shared by every game of the series: Firestore users/{uid}.walletCoins.
    /// Games keep earning/spending locally (WalletLedger on their own save, works offline) and call
    /// SyncAsync() now and then (startup, sign-in, app resume/pause, after a run). Sync sends the
    /// pending delta in a transaction and pulls back the real balance, which includes what the other
    /// games earned. Coins are shared only between games signed into the same account.
    /// </summary>
    public class SharedWallet
    {
        public const string Collection = "users";
        public const string Field = "walletCoins";

        readonly FirebaseService firebase;
        readonly IWalletStore store;
        bool syncing;
#if FIREBASE_ENABLED
        ListenerRegistration listener;
        string listeningUid;
#endif

        /// <summary>Raised after a sync changed the store (game should save + refresh its coin UI).</summary>
        public event Action<long> Synced;

        public SharedWallet(FirebaseService firebase, IWalletStore store)
        {
            this.firebase = firebase;
            this.store = store;
        }

        public async Task<bool> SyncAsync()
        {
            if (syncing || firebase == null || !firebase.IsReady || string.IsNullOrEmpty(firebase.UserId)) return false;
            syncing = true;
            try
            {
                WalletLedger.BindAccount(store, firebase.UserId);
                long delta = store.Pending;
                long? server = await ApplyRemoteAsync(firebase.UserId, delta);
                if (server == null) return false;
                WalletLedger.ApplySynced(store, delta, server.Value);
                Synced?.Invoke(store.Balance);
                Listen(firebase.UserId);
                return true;
            }
            finally { syncing = false; }
        }

        /// <summary>
        /// Before signing out: waits for a sync in flight, then pushes everything pending.
        /// False = coins still unsent (offline) - don't sign out, they would be lost.
        /// </summary>
        public async Task<bool> FlushAsync(int timeoutMs = 8000)
        {
            var start = DateTime.UtcNow;
            while (syncing && (DateTime.UtcNow - start).TotalMilliseconds < timeoutMs) await Task.Delay(100);
            bool ok = await SyncAsync();
            return ok && store.Pending == 0;
        }

        /// <summary>After FirebaseService.SignOutAsync: the new guest starts with an empty wallet.</summary>
        public void ResetAfterSignOut()
        {
            StopListening();
            WalletLedger.ResetForAccount(store, firebase != null ? firebase.UserId : "");
            Synced?.Invoke(store.Balance);
        }

        /// <summary>
        /// Live updates: while a game runs, coins earned in another game (same account) show up right away.
        /// Re-subscribes when the account changes (sign-in).
        /// </summary>
        void Listen(string uid)
        {
#if FIREBASE_ENABLED
            if (uid == listeningUid) return;
            StopListening();
            try
            {
                listeningUid = uid;
                listener = FirebaseFirestore.DefaultInstance.Collection(Collection).Document(uid).Listen(snap =>
                {
                    // Our own sync is in flight: its result (ApplySynced) is authoritative, skip the race.
                    if (syncing || uid != firebase.UserId || snap.Metadata.HasPendingWrites) return;
                    long server = snap.Exists && snap.TryGetValue(Field, out long v) ? v : 0;
                    long next = Math.Max(0, server + store.Pending);
                    if (next == store.Balance) return;
                    store.Balance = next;
                    Synced?.Invoke(next);
                });
            }
            catch (Exception e)
            {
                listeningUid = null;
                Debug.LogWarning("[Wallet] Live updates unavailable: " + e.Message);
            }
#endif
        }

        public void StopListening()
        {
#if FIREBASE_ENABLED
            listener?.Stop();
            listener = null;
            listeningUid = null;
#endif
        }

        static async Task<long?> ApplyRemoteAsync(string uid, long delta)
        {
#if FIREBASE_ENABLED
            try
            {
                var db = FirebaseFirestore.DefaultInstance;
                var doc = db.Collection(Collection).Document(uid);
                if (delta == 0)
                {
                    var snap = await doc.GetSnapshotAsync(Source.Server);
                    return snap.Exists && snap.TryGetValue(Field, out long v) ? v : 0;
                }
                return await db.RunTransactionAsync(async tx =>
                {
                    var snap = await tx.GetSnapshotAsync(doc);
                    long current = snap.Exists && snap.TryGetValue(Field, out long v) ? v : 0;
                    long next = WalletLedger.ApplyToCloud(current, delta);
                    tx.Set(doc, new Dictionary<string, object> { { Field, next } }, SetOptions.MergeAll);
                    return (long?)next;
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Wallet] Sync failed (will retry): " + e.Message);
                return null;
            }
#else
            await Task.Yield();
            return null;
#endif
        }
    }
}
