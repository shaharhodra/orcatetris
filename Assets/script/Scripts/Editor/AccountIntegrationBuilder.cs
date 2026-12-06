using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// One-off generator: builds Resources/Popups/LoginPopup.prefab from scratch (a self-contained
/// Canvas, via TMPro.TMP_DefaultControls - same approach as Surf Rush's LoginPopupBuilder, so the
/// result is a normal Unity-serialized prefab rather than hand-written YAML) and adds an
/// AccountManager component to the existing "AppManager" GameObject in the menu scene (the same
/// object PlayerManeger/AnalyticsManager/RemoteConfigManager already live on). Run via menu:
/// GameCloud > Build Account Integration. Safe to delete this file once it looks right.
/// </summary>
static class AccountIntegrationBuilder
{
    const string PopupPath = "Assets/script/Resources/Popups/LoginPopup.prefab";
    const string MenuScenePath = "Assets/Scenes/menu.unity";

    [MenuItem("GameCloud/Build Account Integration")]
    public static void Build()
    {
        BuildLoginPopupPrefab();
        WireAccountManagerIntoMenuScene();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    static void BuildLoginPopupPrefab()
    {
        var uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        var root = new GameObject("LoginPopup", typeof(RectTransform));
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(800, 600);
        scaler.matchWidthOrHeight = 0f;
        root.AddComponent<GraphicRaycaster>();
        var group = root.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        var dimmer = new GameObject("Dimmer", typeof(RectTransform));
        dimmer.transform.SetParent(root.transform, false);
        var dimmerRt = (RectTransform)dimmer.transform;
        dimmerRt.anchorMin = Vector2.zero; dimmerRt.anchorMax = Vector2.one; dimmerRt.sizeDelta = Vector2.zero;
        var dimmerImg = dimmer.AddComponent<Image>();
        dimmerImg.color = new Color(0f, 0f, 0f, 0.6f);

        var window = new GameObject("Window", typeof(RectTransform));
        window.transform.SetParent(root.transform, false);
        var windowRt = SetRect(window.transform, Vector2.zero, new Vector2(480, 380));
        var windowImg = window.AddComponent<Image>();
        windowImg.sprite = uiSprite;
        windowImg.type = Image.Type.Sliced;
        windowImg.color = new Color(0.08f, 0.09f, 0.14f, 0.97f);

        var title = MakeText(window.transform, "Title", "Save Your Progress", 26, FontStyles.Bold, Color.white,
            new Vector2(0, 140), new Vector2(440, 50));

        var status = MakeText(window.transform, "Status", "", 16, FontStyles.Normal, new Color(1, 1, 1, 0.85f),
            new Vector2(0, -20), new Vector2(440, 30));

        var emailGO = MakeInputField(window.transform, uiSprite, "Email", "Email", false, new Vector2(0, 65));
        var passwordGO = MakeInputField(window.transform, uiSprite, "Password", "Password", true, new Vector2(0, 15));

        var signUp = MakeButton(window.transform, uiSprite, "SignUp", "Sign Up",
            new Color(0.11f, 0.6f, 0.55f, 1f), new Vector2(-115, -85), new Vector2(150, 46));
        var signIn = MakeButton(window.transform, uiSprite, "SignIn", "Log In",
            new Color(0.16f, 0.45f, 0.75f, 1f), new Vector2(115, -85), new Vector2(150, 46));
        var close = MakeButton(window.transform, uiSprite, "CloseBtn", "Continue as Guest",
            new Color(1f, 1f, 1f, 0.15f), new Vector2(0, -145), new Vector2(240, 36));
        var closeLabel = close.transform.Find("Label").GetComponent<TextMeshProUGUI>();
        closeLabel.fontSize = 16;

        var controller = root.AddComponent<LoginPopupController>();
        var so = new SerializedObject(controller);
        so.FindProperty("window").objectReferenceValue = windowRt;
        so.FindProperty("titleLabel").objectReferenceValue = title;
        so.FindProperty("emailInput").objectReferenceValue = emailGO.GetComponent<TMP_InputField>();
        so.FindProperty("passwordInput").objectReferenceValue = passwordGO.GetComponent<TMP_InputField>();
        so.FindProperty("statusLabel").objectReferenceValue = status;
        so.FindProperty("signUpButton").objectReferenceValue = signUp.GetComponent<Button>();
        so.FindProperty("signInButton").objectReferenceValue = signIn.GetComponent<Button>();
        so.FindProperty("closeButton").objectReferenceValue = close.GetComponent<Button>();
        so.FindProperty("closeLabel").objectReferenceValue = closeLabel;
        so.ApplyModifiedPropertiesWithoutUndo();

        root.SetActive(false); // the controller activates itself on Show(); start hidden/inert as a prefab

        PrefabUtility.SaveAsPrefabAsset(root, PopupPath);
        Object.DestroyImmediate(root);
        Debug.Log("[AccountIntegrationBuilder] Saved " + PopupPath);
    }

    static void WireAccountManagerIntoMenuScene()
    {
        var scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        var managers = GameObject.Find("AppManager");
        if (managers == null)
        {
            Debug.LogError("[AccountIntegrationBuilder] Couldn't find the 'AppManager' GameObject in menu.unity.");
            return;
        }

        if (managers.GetComponent<AccountManager>() == null)
            managers.AddComponent<AccountManager>();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[AccountIntegrationBuilder] Added AccountManager to 'AppManager' in menu.unity.");
    }

    static RectTransform SetRect(Transform t, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        var rt = (RectTransform)t;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = anchoredPos;
        rt.sizeDelta = sizeDelta;
        return rt;
    }

    static TextMeshProUGUI MakeText(Transform parent, string name, string text, float fontSize, FontStyles style,
        Color color, Vector2 anchoredPos, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        SetRect(go.transform, anchoredPos, sizeDelta);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        return tmp;
    }

    static GameObject MakeButton(Transform parent, Sprite sprite, string name, string label, Color color,
        Vector2 anchoredPos, Vector2 sizeDelta)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        SetRect(go.transform, anchoredPos, sizeDelta);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        go.AddComponent<Button>();

        MakeText(go.transform, "Label", label, 18, FontStyles.Bold, Color.white, Vector2.zero, Vector2.zero);
        var labelRt = go.transform.Find("Label").GetComponent<RectTransform>();
        labelRt.anchorMin = Vector2.zero; labelRt.anchorMax = Vector2.one; labelRt.sizeDelta = Vector2.zero;

        return go;
    }

    static GameObject MakeInputField(Transform parent, Sprite sprite, string name, string placeholderText,
        bool password, Vector2 anchoredPos)
    {
        var resources = new TMP_DefaultControls.Resources { inputField = sprite };
        GameObject go = TMP_DefaultControls.CreateInputField(resources);
        go.name = name;
        go.transform.SetParent(parent, false);
        SetRect(go.transform, anchoredPos, new Vector2(400, 42));

        go.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);

        var field = go.GetComponent<TMP_InputField>();
        if (password) field.contentType = TMP_InputField.ContentType.Password;

        var text = field.textComponent;
        text.fontSize = 18;
        text.color = Color.white;

        var placeholder = (TextMeshProUGUI)field.placeholder;
        placeholder.text = placeholderText;
        placeholder.fontSize = 18;
        placeholder.fontStyle = FontStyles.Normal;
        placeholder.color = new Color(1f, 1f, 1f, 0.5f);

        return go;
    }
}
