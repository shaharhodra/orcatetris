using System;
using System.Threading.Tasks;
using UnityEngine;
#if FIREBASE_ENABLED
using Firebase;
using Firebase.Auth;
#endif

namespace GameCloud
{
    /// <summary>Outcome of an auth operation. Error is a short code (see FirebaseService.DescribeError), not UI text.</summary>
    public readonly struct AuthResult
    {
        public readonly bool Success;
        public readonly string Error;
        AuthResult(bool success, string error) { Success = success; Error = error; }
        public static AuthResult Ok() => new AuthResult(true, null);
        public static AuthResult Fail(string error) => new AuthResult(false, error);
    }

    /// <summary>
    /// Firebase bootstrap + auth. Compiles without the SDK (define FIREBASE_ENABLED is set
    /// automatically once the Firebase SDK is imported); the game then runs offline.
    ///
    /// Every player starts anonymous (InitAsync) so the game is playable instantly with no signup.
    /// SignUpWithEmailAsync links that anonymous account to an email/password, keeping the same uid and
    /// data. SignInWithEmailAsync switches to an existing account (e.g. on a new device) - the uid changes,
    /// so callers must reload/merge cloud data afterwards.
    ///
    /// All games sharing one Firebase project share this same signed-in account (same uid everywhere).
    /// </summary>
    public class FirebaseService
    {
        public bool IsReady { get; private set; }
        public string UserId { get; private set; }
        public bool IsAnonymous { get; private set; } = true;
        public string Email { get; private set; }
        /// <summary>True once the player clicked the link in the verification email (refresh with ReloadUserAsync).</summary>
        public bool IsEmailVerified { get; private set; }

#if FIREBASE_ENABLED
        FirebaseAuth auth;
#endif

        public async Task<bool> InitAsync(int timeoutMs = 8000)
        {
#if FIREBASE_ENABLED
            try
            {
                var depTask = FirebaseApp.CheckAndFixDependenciesAsync();
                var finished = await Task.WhenAny(depTask, Task.Delay(timeoutMs));
                if (finished != depTask)
                {
                    Debug.LogWarning("[Firebase] Dependency check timed out, running offline.");
                    return false;
                }
                if (depTask.Result != DependencyStatus.Available)
                {
                    Debug.LogWarning("[Firebase] Dependencies unavailable: " + depTask.Result);
                    return false;
                }

#if UNITY_EDITOR || UNITY_STANDALONE
                // Every game of the series shares one Firebase project, so on a PC they would share one
                // Firestore disk cache (%LOCALAPPDATA%\firestore\...\<project>). Its LevelDB file lock makes the
                // second game / Play session hard-crash Unity ("Failed to open LevelDB ... LOCK"). Games save
                // locally anyway, so skip the cache on desktop. Must run before the first Firestore use.
                Firebase.Firestore.FirebaseFirestore.DefaultInstance.Settings.PersistenceEnabled = false;
#endif
                auth = FirebaseAuth.DefaultInstance;
                if (auth.CurrentUser == null)
                    await auth.SignInAnonymouslyAsync();

                ApplyUser(auth.CurrentUser);
                IsReady = true;
                Debug.Log("[Firebase] Ready. uid=" + UserId + " anonymous=" + IsAnonymous);
                return true;
            }
            catch (Exception e)
            {
                // Includes DllNotFoundException (e.g. native plugin missing in the Editor).
                Debug.LogWarning("[Firebase] Init failed, running offline: " + e.Message);
                return false;
            }
#else
            await Task.Yield();
            Debug.Log("[Firebase] SDK not imported (FIREBASE_ENABLED not defined) - offline mode.");
            return false;
#endif
        }

        /// <summary>Upgrades the current anonymous player to a permanent email/password account. Same uid, no data loss.</summary>
        public async Task<AuthResult> SignUpWithEmailAsync(string email, string password)
        {
#if FIREBASE_ENABLED
            if (!IsReady || auth.CurrentUser == null) return AuthResult.Fail("not_ready");
            try
            {
                var credential = EmailAuthProvider.GetCredential(email, password);
                var user = (await auth.CurrentUser.LinkWithCredentialAsync(credential)).User;
                ApplyUser(user);
                return AuthResult.Ok();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Firebase] SignUp failed: " + e.Message);
                return AuthResult.Fail(DescribeError(e));
            }
#else
            await Task.Yield();
            return AuthResult.Fail("offline");
#endif
        }

        /// <summary>Signs into an existing account, e.g. on a new install/device. The uid changes - caller must reload cloud data.</summary>
        public async Task<AuthResult> SignInWithEmailAsync(string email, string password)
        {
#if FIREBASE_ENABLED
            if (auth == null) return AuthResult.Fail("not_ready");
            try
            {
                var user = (await auth.SignInWithEmailAndPasswordAsync(email, password)).User;
                ApplyUser(user);
                return AuthResult.Ok();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Firebase] SignIn failed: " + e.Message);
                return AuthResult.Fail(DescribeError(e));
            }
#else
            await Task.Yield();
            return AuthResult.Fail("offline");
#endif
        }

        /// <summary>
        /// Signs out of the email account and continues as a brand-new guest (the game stays playable).
        /// The uid changes - caller must flush its cloud data BEFORE calling this and reset account-bound data after.
        /// </summary>
        public async Task<AuthResult> SignOutAsync()
        {
#if FIREBASE_ENABLED
            if (auth == null) return AuthResult.Fail("not_ready");
            try
            {
                auth.SignOut();
                var user = (await auth.SignInAnonymouslyAsync()).User;
                ApplyUser(user);
                return AuthResult.Ok();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Firebase] SignOut failed: " + e.Message);
                ApplyUser(auth.CurrentUser);
                IsReady = auth.CurrentUser != null;
                return AuthResult.Fail(DescribeError(e));
            }
#else
            await Task.Yield();
            return AuthResult.Fail("offline");
#endif
        }

        public async Task<AuthResult> SendPasswordResetAsync(string email)
        {
#if FIREBASE_ENABLED
            if (auth == null) return AuthResult.Fail("not_ready");
            try
            {
                await auth.SendPasswordResetEmailAsync(email);
                return AuthResult.Ok();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Firebase] Password reset failed: " + e.Message);
                return AuthResult.Fail(DescribeError(e));
            }
#else
            await Task.Yield();
            return AuthResult.Fail("offline");
#endif
        }

        /// <summary>
        /// Emails the signed-in player a link that confirms the address is theirs (text/language: Firebase console >
        /// Authentication > Templates). Firebase throttles repeated sends ("TooManyRequests").
        /// </summary>
        public async Task<AuthResult> SendEmailVerificationAsync()
        {
#if FIREBASE_ENABLED
            var user = auth?.CurrentUser;
            if (user == null || user.IsAnonymous || string.IsNullOrEmpty(user.Email)) return AuthResult.Fail("not_signed_in");
            try
            {
                await user.SendEmailVerificationAsync();
                return AuthResult.Ok();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Firebase] Verification email failed: " + e.Message);
                return AuthResult.Fail(DescribeError(e));
            }
#else
            await Task.Yield();
            return AuthResult.Fail("offline");
#endif
        }

        /// <summary>Re-reads the user from Firebase so IsEmailVerified catches a link clicked meanwhile. Returns IsEmailVerified.</summary>
        public async Task<bool> ReloadUserAsync()
        {
#if FIREBASE_ENABLED
            var user = auth?.CurrentUser;
            if (user == null) return false;
            try
            {
                await user.ReloadAsync();
                ApplyUser(auth.CurrentUser);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Firebase] Reload user failed: " + e.Message);
            }
            return IsEmailVerified;
#else
            await Task.Yield();
            return false;
#endif
        }

#if FIREBASE_ENABLED
        void ApplyUser(FirebaseUser user)
        {
            UserId = user?.UserId;
            IsAnonymous = user == null || user.IsAnonymous;
            Email = user?.Email;
            IsEmailVerified = user != null && !user.IsAnonymous && user.IsEmailVerified;
        }

        static string DescribeError(Exception e)
        {
            if (e is FirebaseException fe)
            {
                switch ((AuthError)fe.ErrorCode)
                {
                    case AuthError.EmailAlreadyInUse: return "email_in_use";
                    case AuthError.WeakPassword: return "weak_password";
                    case AuthError.WrongPassword: return "wrong_password";
                    case AuthError.UserNotFound: return "user_not_found";
                    case AuthError.InvalidEmail: return "invalid_email";
                    case AuthError.CredentialAlreadyInUse: return "email_in_use";
                    default: return ((AuthError)fe.ErrorCode).ToString();
                }
            }
            return "unknown";
        }
#endif
    }
}
