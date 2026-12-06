using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
#if FIREBASE_ENABLED
using Firebase.RemoteConfig;
#endif

namespace GameCloud
{
    /// <summary>Generic Firebase Remote Config wrapper. Each game defines its own tunable keys/defaults.</summary>
    public class RemoteConfigService
    {
        public bool IsReady { get; private set; }

        public async Task FetchAsync(Dictionary<string, object> defaults)
        {
#if FIREBASE_ENABLED
            try
            {
                var rc = FirebaseRemoteConfig.DefaultInstance;
                await rc.SetDefaultsAsync(defaults);
                var cache = (Debug.isDebugBuild || Application.isEditor) ? TimeSpan.Zero : TimeSpan.FromHours(12);
                await rc.FetchAsync(cache);
                await rc.ActivateAsync();
                IsReady = true;
            }
            catch (Exception e) { Debug.LogWarning("[RemoteConfig] Fetch failed: " + e.Message); }
#else
            await Task.Yield();
#endif
        }

        public float GetFloat(string key, float fallback)
        {
#if FIREBASE_ENABLED
            if (!IsReady) return fallback;
            try { return (float)FirebaseRemoteConfig.DefaultInstance.GetValue(key).DoubleValue; }
            catch { return fallback; }
#else
            return fallback;
#endif
        }
    }
}
