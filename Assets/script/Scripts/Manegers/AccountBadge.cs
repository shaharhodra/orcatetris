using GameCloud;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Lobby badge: the signed-in player's name (so you know the account is registered), or LOGIN for a
/// guest - tapping it opens the login popup. Builds its own small overlay canvas at runtime (no scene
/// edits) and only shows in the menu scene. Created by AccountManager.
/// </summary>
public class AccountBadge : MonoBehaviour
{
    const string MenuSceneName = "menu";
    static readonly Color SignedInColor = new Color(0.11f, 0.6f, 0.55f, 1f);
    static readonly Color GuestColor = new Color(0.95f, 0.42f, 0.34f, 1f);

    static AccountBadge instance;

    Canvas canvas;
    Image background;
    TextMeshProUGUI label;
    string profileName;
    bool loadingName;

    public static void Ensure(Vector2 anchor, Vector2 offset, Vector2 size)
    {
        if (instance != null) return;
        var go = new GameObject("AccountBadge");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<AccountBadge>();
        instance.Build(anchor, offset, size);
    }

    /// <summary>Call after sign-up / sign-in so the name is fetched again.</summary>
    public static void Refresh()
    {
        if (instance == null) return;
        instance.profileName = null;
        instance.UpdateView();
    }

    /// <summary>After a rename: show the new name right away (no reload).</summary>
    public static void SetName(string name)
    {
        if (instance == null) return;
        instance.profileName = name;
        instance.UpdateView();
    }

    /// <summary>Name shown for the signed-in account ("" for a guest / not loaded yet).</summary>
    public static string CurrentName
    {
        get
        {
            var firebase = AccountManager.Firebase;
            if (AccountManager.IsAnonymousAccount) return "";
            return AccountNames.Pick(instance != null ? instance.profileName : null, firebase != null ? firebase.Email : null);
        }
    }

    void Build(Vector2 anchor, Vector2 offset, Vector2 size)
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50; // above the menu, under the login popup (1000)
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        PhoneFrame.Add(canvas);
        gameObject.AddComponent<GraphicRaycaster>();

        var buttonGo = new GameObject("Button", typeof(RectTransform));
        buttonGo.transform.SetParent(transform, false);
        var rt = (RectTransform)buttonGo.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
        rt.anchoredPosition = offset;
        rt.sizeDelta = size;
        background = buttonGo.AddComponent<Image>();
        background.color = GuestColor;
        var button = buttonGo.AddComponent<Button>();
        button.onClick.AddListener(LoginPopupController.Show);

        var labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(buttonGo.transform, false);
        var lrt = (RectTransform)labelGo.transform;
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.sizeDelta = Vector2.zero;
        label = labelGo.AddComponent<TextMeshProUGUI>();
        label.alignment = TextAlignmentOptions.Center;
        BlockArmadaPixelFont.Use(label);
        label.color = Color.white;
        label.enableAutoSizing = true;
        label.fontSizeMin = 20;
        label.fontSizeMax = 44;
        label.margin = new Vector4(16, 0, 16, 0);
        label.text = "LOGIN";
    }

    void Update()
    {
        bool inMenu = SceneManager.GetActiveScene().name == MenuSceneName;
        if (canvas.enabled != inMenu) canvas.enabled = inMenu;
        if (!inMenu) return;
        BlockArmadaMenu.PlaceBadge((RectTransform)background.transform);
        UpdateView();
    }

    void UpdateView()
    {
        var firebase = AccountManager.Firebase;
        bool signedIn = AccountManager.IsReady && !AccountManager.IsAnonymousAccount;
        if (signedIn && profileName == null && !loadingName) LoadName(firebase);

        string text = signedIn ? AccountNames.Pick(profileName, firebase != null ? firebase.Email : null) : "LOGIN";
        if (label.text != text) label.text = text;
        background.color = signedIn ? SignedInColor : GuestColor;
    }

    async void LoadName(FirebaseService firebase)
    {
        loadingName = true;
        try { profileName = await AccountNames.LoadProfileNameAsync(firebase) ?? ""; }
        finally { loadingName = false; }
    }
}
