using System;

namespace GameCloud
{
    /// <summary>
    /// Where a game keeps its view of the shared wallet (usually fields in its own save file).
    /// Balance = what the player sees; Pending = local earnings/spending not yet applied to the cloud
    /// wallet; AccountId = the Firebase uid the balance belongs to ("" / null = never synced).
    /// </summary>
    public interface IWalletStore
    {
        long Balance { get; set; }
        long Pending { get; set; }
        string AccountId { get; set; }
    }

    /// <summary>
    /// Pure bookkeeping for the cross-game coin wallet (no Firebase, unit-tested).
    /// The cloud wallet (users/{uid}.walletCoins) is only ever changed by "add delta" in a transaction,
    /// so two games earning at the same time never overwrite each other.
    /// </summary>
    public static class WalletLedger
    {
        public static void Earn(IWalletStore s, long amount)
        {
            if (amount <= 0) return;
            s.Balance += amount;
            s.Pending += amount;
        }

        public static bool TrySpend(IWalletStore s, long amount)
        {
            if (amount < 0 || s.Balance < amount) return false;
            s.Balance -= amount;
            s.Pending -= amount;
            return true;
        }

        /// <summary>
        /// Call before every sync with the signed-in uid. The first sync ever (existing coins from before the
        /// shared wallet) and a switch to another account (guest -> signed in) both deposit everything this
        /// game holds into that account's wallet, so no coins are lost.
        /// </summary>
        /// <returns>true if the store changed.</returns>
        public static bool BindAccount(IWalletStore s, string uid)
        {
            if (string.IsNullOrEmpty(uid) || s.AccountId == uid) return false;
            s.Pending = Math.Max(0, s.Balance);
            s.AccountId = uid;
            return true;
        }

        /// <summary>
        /// After signing out: the coins belong to the account that was signed in (already flushed to its cloud
        /// wallet), so the new guest starts from zero. Binding to the guest uid keeps them from being deposited again.
        /// </summary>
        public static void ResetForAccount(IWalletStore s, string uid)
        {
            s.Balance = 0;
            s.Pending = 0;
            s.AccountId = uid ?? "";
        }

        /// <summary>
        /// The cloud accepted <paramref name="sentDelta"/> and now holds <paramref name="serverBalance"/>.
        /// Anything earned/spent locally while the request was in flight stays pending.
        /// </summary>
        public static void ApplySynced(IWalletStore s, long sentDelta, long serverBalance)
        {
            s.Pending -= sentDelta;
            s.Balance = Math.Max(0, serverBalance + s.Pending);
        }

        /// <summary>The value the cloud wallet ends up with after applying a delta (never negative).</summary>
        public static long ApplyToCloud(long current, long delta) => Math.Max(0, current + delta);
    }
}
