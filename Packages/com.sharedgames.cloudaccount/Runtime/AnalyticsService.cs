#if FIREBASE_ENABLED
using Firebase.Analytics;
#endif

namespace GameCloud
{
    public class AnalyticsService
    {
        readonly FirebaseService firebase;
        public AnalyticsService(FirebaseService firebase) { this.firebase = firebase; }

        public void Log(string eventName)
        {
#if FIREBASE_ENABLED
            if (firebase.IsReady) FirebaseAnalytics.LogEvent(eventName);
#endif
        }

        public void Log(string eventName, string param, long value)
        {
#if FIREBASE_ENABLED
            if (firebase.IsReady) FirebaseAnalytics.LogEvent(eventName, param, value);
#endif
        }

        public void Log(string eventName, string param, string value)
        {
#if FIREBASE_ENABLED
            if (firebase.IsReady) FirebaseAnalytics.LogEvent(eventName, param, value);
#endif
        }
    }
}
