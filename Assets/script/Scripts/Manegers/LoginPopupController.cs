using System.Collections;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using GameCloud;

/// <summary>
/// Lets a guest upgrade to a permanent email/password account (same account, no progress lost),
/// or sign into an existing one on a new device (pulls that account's cloud progress in).
/// Shared by every game on the same Firebase project, so one account works everywhere - see
/// AccountManager, and Surf Rush's equivalent LoginPopup/AppRoot.
///
/// Fully self-contained (own Canvas, instantiated from Resources at runtime) rather than wired
/// into the menu scene, so it needs no changes to existing UI: AccountManager calls
/// LoginPopupController.Show() directly, or nudges it automatically once per session while the
/// account is still a guest.
/// </summary>
public class LoginPopupController : MonoBehaviour
{
    [SerializeField] RectTransform window;
    [SerializeField] TMP_Text titleLabel;
    [SerializeField] TMP_InputField emailInput;
    [SerializeField] TMP_InputField passwordInput;
    [SerializeField] TMP_Text statusLabel;
    [SerializeField] Button signUpButton;
    [SerializeField] Button signInButton;
    [SerializeField] Button closeButton;
    [SerializeField] TMP_Text closeLabel;
    [SerializeField] float openTime = 0.2f;
    [SerializeField] float closeTime = 0.15f;

    static LoginPopupController instance;
    CanvasGroup group;
    bool closing;
    TMP_Text signUpLabel, signInLabel, emailPlaceholder;
    TMP_InputField.ContentType emailContentType;
    int emailLimit;
    string emailHint;

    public static void Show()
    {
        if (instance == null)
        {
            var prefab = Resources.Load<GameObject>("Popups/LoginPopup");
            if (prefab == null)
            {
                Debug.LogError("[LoginPopup] Resources/Popups/LoginPopup.prefab not found.");
                return;
            }
            var go = Instantiate(prefab);
            go.name = "LoginPopup";
            DontDestroyOnLoad(go);
            BlockArmadaPixelFont.Dress(go);
            instance = go.GetComponent<LoginPopupController>();
        }
        instance.Open();
    }

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        // Signed in, the same two buttons become SAVE NAME / LOG OUT and the email field edits the player name.
        signUpButton.onClick.AddListener(() => { if (AccountManager.IsAnonymousAccount) _ = OnSignUpClicked(); else _ = OnSaveNameClicked(); });
        signInButton.onClick.AddListener(() => { if (AccountManager.IsAnonymousAccount) _ = OnSignInClicked(); else _ = OnSignOutClicked(); });
        signUpLabel = signUpButton.GetComponentInChildren<TMP_Text>(true);
        signInLabel = signInButton.GetComponentInChildren<TMP_Text>(true);
        emailPlaceholder = emailInput.placeholder as TMP_Text;
        emailHint = emailPlaceholder != null ? emailPlaceholder.text : "Email";
        emailContentType = emailInput.contentType;
        emailLimit = emailInput.characterLimit;
        closeButton.onClick.AddListener(Close);
    }

    void Open()
    {
        gameObject.SetActive(true);
        closing = false;
        statusLabel.text = "";
        RefreshMode();
        StopAllCoroutines();
        StartCoroutine(Animate(true));
    }

    void Close()
    {
        if (closing) return;
        closing = true;
        StopAllCoroutines();
        StartCoroutine(Animate(false));
    }

    IEnumerator Animate(bool opening)
    {
        float duration = opening ? openTime : closeTime;
        group.blocksRaycasts = true;
        group.interactable = false;

        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.Clamp01(t / duration);
            group.alpha = opening ? k : 1f - k;
            if (window != null) window.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, opening ? k : 1f - k);
            yield return null;
        }

        group.alpha = opening ? 1f : 0f;
        if (window != null) window.localScale = Vector3.one;

        if (opening)
        {
            group.interactable = true;
        }
        else
        {
            group.blocksRaycasts = false;
            gameObject.SetActive(false);
        }
    }

    void RefreshMode()
    {
        bool signedIn = !AccountManager.IsAnonymousAccount;

        titleLabel.text = signedIn ? "Account" : "Save Your Progress";
        passwordInput.gameObject.SetActive(!signedIn);
        if (signUpLabel != null) signUpLabel.text = signedIn ? "Save Name" : "Sign Up";
        if (signInLabel != null) signInLabel.text = signedIn ? "Log Out" : "Log In";
        emailInput.contentType = signedIn ? TMP_InputField.ContentType.Standard : emailContentType;
        emailInput.characterLimit = signedIn ? AccountNames.MaxNameLength : emailLimit;
        if (emailPlaceholder != null) emailPlaceholder.text = signedIn ? "Player name" : emailHint;
        emailInput.text = signedIn ? AccountBadge.CurrentName : "";
        emailInput.ForceLabelUpdate();
        closeLabel.text = signedIn ? "Close" : "Continue as Guest";

        if (signedIn)
        {
            string email = AccountManager.Firebase != null ? AccountManager.Firebase.Email : null;
            statusLabel.text = string.IsNullOrEmpty(email) ? "Signed in." : "Signed in as " + email;
        }
    }

    async Task OnSignUpClicked()
    {
        string email = emailInput.text.Trim();
        string password = passwordInput.text;
        string invalid = Validate(email, password);
        if (invalid != null) { statusLabel.text = invalid; return; }

        SetBusy(true);
        statusLabel.text = "Creating account...";
        var result = await AccountManager.SignUpWithEmailAsync(email, password);
        SetBusy(false);

        statusLabel.text = result.Success ? "Account created - progress saved." : Describe(result.Error);
        if (result.Success) RefreshMode();
    }

    async Task OnSignInClicked()
    {
        string email = emailInput.text.Trim();
        string password = passwordInput.text;
        string invalid = Validate(email, password);
        if (invalid != null) { statusLabel.text = invalid; return; }

        SetBusy(true);
        statusLabel.text = "Signing in...";
        var result = await AccountManager.SignInWithEmailAsync(email, password);
        SetBusy(false);

        statusLabel.text = result.Success ? "Signed in - progress synced." : Describe(result.Error);
        if (result.Success) RefreshMode();
    }

    async Task OnSaveNameClicked()
    {
        if (!AccountNames.IsValidName(emailInput.text, out var name, out var invalid)) { statusLabel.text = invalid; return; }

        SetBusy(true);
        statusLabel.text = "Saving name...";
        string error = await AccountManager.RenameAsync(name);
        SetBusy(false);

        statusLabel.text = error ?? "Name saved - it shows in every game.";
        if (error == null) emailInput.text = name;
    }

    async Task OnSignOutClicked()
    {
        SetBusy(true);
        statusLabel.text = "Logging out...";
        var result = await AccountManager.SignOutAsync();
        SetBusy(false);

        if (result.Success)
        {
            passwordInput.text = "";
            RefreshMode();
            statusLabel.text = "Logged out. You're playing as a guest.";
        }
        else
        {
            statusLabel.text = Describe(result.Error);
        }
    }

    static string Validate(string email, string password)
    {
        if (string.IsNullOrEmpty(email) || !email.Contains("@")) return "Enter a valid email.";
        if (string.IsNullOrEmpty(password) || password.Length < 6) return "Password must be at least 6 characters.";
        return null;
    }

    static string Describe(string code)
    {
        switch (code)
        {
            case "email_in_use": return "That email is already registered. Try logging in instead.";
            case "weak_password": return "Password must be at least 6 characters.";
            case "wrong_password": return "Wrong password.";
            case "user_not_found": return "No account with that email.";
            case "invalid_email": return "That doesn't look like a valid email.";
            case "coins_unsynced": return "Connect to the internet first so your coins are saved.";
            case "offline": return "Cloud sign-in isn't set up yet.";
            case "not_ready": return "Not connected yet - try again in a moment.";
            default: return "Something went wrong. Please try again.";
        }
    }

    void SetBusy(bool busy)
    {
        signUpButton.interactable = !busy;
        signInButton.interactable = !busy;
        emailInput.interactable = !busy;
        passwordInput.interactable = !busy;
    }
}
