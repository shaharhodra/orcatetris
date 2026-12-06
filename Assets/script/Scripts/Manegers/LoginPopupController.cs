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
            instance = go.GetComponent<LoginPopupController>();
        }
        instance.Open();
    }

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        signUpButton.onClick.AddListener(() => _ = OnSignUpClicked());
        signInButton.onClick.AddListener(() => _ = OnSignInClicked());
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
        emailInput.gameObject.SetActive(!signedIn);
        passwordInput.gameObject.SetActive(!signedIn);
        signUpButton.gameObject.SetActive(!signedIn);
        signInButton.gameObject.SetActive(!signedIn);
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
