using System;
using System.Threading.Tasks;
using UnityEngine;
#if FIREBASE_ENABLED
using Firebase.Firestore;
#endif

namespace GameCloud
{
    /// <summary>
    /// What to show as "who is signed in" in a game's lobby. The series-wide player name lives in
    /// profiles/{uid}.name (written by the game that has the profile editor); the email is the fallback.
    /// </summary>
    public static class AccountNames
    {
        /// <summary>"dana.k@gmail.com" -> "dana.k". Empty for null/invalid.</summary>
        public static string FromEmail(string email)
        {
            if (string.IsNullOrEmpty(email)) return "";
            int at = email.IndexOf('@');
            return at > 0 ? email.Substring(0, at) : email;
        }

        /// <summary>Best name for a signed-in account: the series profile name, else the email's local part.</summary>
        public static string Pick(string profileName, string email)
        {
            return !string.IsNullOrWhiteSpace(profileName) ? profileName.Trim() : FromEmail(email);
        }

        // Same rules as Shared.Profiles.ProfileNames (Surf Rush's profile editor), duplicated so this module stays standalone.
        public const int MinNameLength = 2;
        public const int MaxNameLength = 16;

        static bool IsAllowedChar(char c) =>
            (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == ' ' || c == '_' || c == '-' || c == '.';

        /// <summary>Trims, collapses spaces and checks the name rules. error is user-facing text.</summary>
        public static bool IsValidName(string raw, out string cleaned, out string error)
        {
            cleaned = System.Text.RegularExpressions.Regex.Replace((raw ?? "").Trim(), @"\s+", " ");
            error = null;
            if (cleaned.Length < MinNameLength) error = "Name must be at least " + MinNameLength + " characters.";
            else if (cleaned.Length > MaxNameLength) error = "Name can be up to " + MaxNameLength + " characters.";
            else
                foreach (char c in cleaned)
                    if (!IsAllowedChar(c)) { error = "Use English letters, digits, space, _ - . only."; break; }
            return error == null;
        }

        /// <summary>
        /// Sets displayName + updatedAtUtcTicks inside the profile json (profiles/{uid}.json, written by Surf Rush's
        /// ProfileStore) without touching the avatar fields, so the newer name wins in every game's merge.
        /// No json yet = a minimal created profile.
        /// </summary>
        public static string PatchProfileJson(string json, string name, long ticks)
        {
            string quoted = "\"" + name.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
            if (string.IsNullOrEmpty(json) || !json.TrimStart().StartsWith("{"))
                return "{\"version\":1,\"created\":true,\"displayName\":" + quoted +
                       ",\"createdAtUtcTicks\":" + ticks + ",\"updatedAtUtcTicks\":" + ticks + "}";

            json = SetField(json, "displayName", quoted, @"""(?:[^""\\]|\\.)*""");
            json = SetField(json, "updatedAtUtcTicks", ticks.ToString(), @"-?\d+");
            json = SetField(json, "created", "true", @"true|false");
            return json;
        }

        static string SetField(string json, string key, string value, string valuePattern)
        {
            var re = new System.Text.RegularExpressions.Regex("\"" + key + "\"\\s*:\\s*(?:" + valuePattern + ")");
            if (re.IsMatch(json)) return re.Replace(json, "\"" + key + "\":" + value.Replace("$", "$$"), 1);
            int open = json.IndexOf('{');
            bool empty = json.Substring(open + 1).TrimStart().StartsWith("}");
            return json.Insert(open + 1, "\"" + key + "\":" + value + (empty ? "" : ","));
        }

        /// <summary>
        /// Renames the player series-wide: profiles/{uid}.name + the name inside .json. Returns null on success,
        /// else a user-facing error.
        /// </summary>
        public static async Task<string> SaveProfileNameAsync(FirebaseService firebase, string raw)
        {
            if (!IsValidName(raw, out var name, out var error)) return error;
#if FIREBASE_ENABLED
            if (firebase == null || !firebase.IsReady || string.IsNullOrEmpty(firebase.UserId)) return "Not connected - try again.";
            try
            {
                var doc = FirebaseFirestore.DefaultInstance.Collection("profiles").Document(firebase.UserId);
                var snap = await doc.GetSnapshotAsync();
                string json = snap.Exists && snap.TryGetValue("json", out string j) ? j : null;
                await doc.SetAsync(new System.Collections.Generic.Dictionary<string, object>
                {
                    { "json", PatchProfileJson(json, name, DateTime.UtcNow.Ticks) },
                    { "name", name },
                    { "updatedAt", FieldValue.ServerTimestamp },
                }, SetOptions.MergeAll);
                return null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AccountNames] Rename failed: " + e.Message);
                return "Couldn't save - check your internet.";
            }
#else
            await Task.Yield();
            return "Cloud isn't set up.";
#endif
        }

        /// <summary>Reads the series-wide player name (profiles/{uid}.name). Null when missing/offline.</summary>
        public static async Task<string> LoadProfileNameAsync(FirebaseService firebase)
        {
#if FIREBASE_ENABLED
            if (firebase == null || !firebase.IsReady || string.IsNullOrEmpty(firebase.UserId)) return null;
            try
            {
                var snap = await FirebaseFirestore.DefaultInstance.Collection("profiles").Document(firebase.UserId).GetSnapshotAsync();
                return snap.Exists && snap.TryGetValue("name", out string name) ? name : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AccountNames] Profile name load failed: " + e.Message);
                return null;
            }
#else
            await Task.Yield();
            return null;
#endif
        }
    }
}
