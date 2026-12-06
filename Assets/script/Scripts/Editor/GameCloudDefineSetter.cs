using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;

/// <summary>
/// Adds/removes the FIREBASE_ENABLED scripting define the GameCloud package (com.sharedgames.cloudaccount)
/// is written against. Unlike Surf Rush's project, this one already ships Firebase.App/Analytics/
/// RemoteConfig/Crashlytics, so checking for "Firebase.App present" alone would turn this on before
/// Auth and Firestore (which GameCloud also needs) are actually imported - requiring BOTH here
/// avoids compiling GameCloud's Auth/Firestore calls against assemblies that don't exist yet.
/// </summary>
[InitializeOnLoad]
static class GameCloudDefineSetter
{
    const string Define = "FIREBASE_ENABLED";

    static GameCloudDefineSetter()
    {
        EditorApplication.delayCall += Refresh;
    }

    [MenuItem("GameCloud/Refresh Firebase Define")]
    static void Refresh()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

        var assemblies = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetName().Name).ToHashSet();
        bool sdkPresent = assemblies.Contains("Firebase.Auth") && assemblies.Contains("Firebase.Firestore");
        Apply(NamedBuildTarget.Android, sdkPresent);
        Apply(NamedBuildTarget.iOS, sdkPresent);
        Apply(NamedBuildTarget.Standalone, sdkPresent);
    }

    static void Apply(NamedBuildTarget target, bool enable)
    {
        string current = PlayerSettings.GetScriptingDefineSymbols(target);
        var list = current.Split(';').Where(s => !string.IsNullOrWhiteSpace(s)).ToList();
        bool has = list.Contains(Define);

        if (enable && !has) list.Add(Define);
        else if (!enable && has) list.Remove(Define);
        else return;

        PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", list));
    }
}
