using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > Block Armada > Play As New Player: starts the game from its loading screen as someone who has
// just installed it. When Play mode ends, the progress saved before comes back by itself.
[InitializeOnLoad]
public static class NewPlayerTrialMenu
{
    private const string PlayItem = "Tools/Block Armada/Play As New Player";
    private const string RestoreItem = "Tools/Block Armada/Bring My Progress Back";
    private const string FirstScene = "Assets/Scenes/Loading.unity";
    private const string StartingKey = "NewPlayerTrial.Starting";      // for this editor session only

    static NewPlayerTrialMenu()
    {
        EditorApplication.playModeStateChanged += HandleChange;
        // Unity closed or crashed in the middle of a trial.
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) BringBack();
        };
    }

    [MenuItem(PlayItem, false, 0)]
    private static void Play()
    {
        var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(FirstScene);
        if (scene == null || EditorUtility.scriptCompilationFailed)
        {
            Debug.LogError("[NewPlayerTrial] Not started: " + (scene == null ? FirstScene + " is missing." : "fix the compile errors first."));
            return;
        }
        if (!NewPlayerTrial.Begin())
        {
            Debug.LogError("[NewPlayerTrial] Not started: your progress could not be put aside, so nothing was changed.");
            return;
        }
        SessionState.SetBool(StartingKey, true);
        EditorSceneManager.playModeStartScene = scene;
        Debug.Log("[NewPlayerTrial] Playing as a new player. Your own progress comes back when you stop.");
        EditorApplication.EnterPlaymode();
    }

    [MenuItem(PlayItem, true)]
    private static bool CanPlay() => !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling;

    // Only for when it did not come back by itself.
    [MenuItem(RestoreItem, false, 1)]
    private static void RestoreNow() => BringBack();

    [MenuItem(RestoreItem, true)]
    private static bool CanRestore() => NewPlayerTrial.Active && !EditorApplication.isPlayingOrWillChangePlaymode;

    private static void HandleChange(PlayModeStateChange change)
    {
        // Back in the editor: the game has made its last save by now.
        if (change == PlayModeStateChange.EnteredEditMode) BringBack();
        // An ordinary Play never runs on a trial that was left over.
        else if (change == PlayModeStateChange.ExitingEditMode && !SessionState.GetBool(StartingKey, false)) BringBack();
    }

    private static void BringBack()
    {
        if (SessionState.GetBool(StartingKey, false))
        {
            SessionState.EraseBool(StartingKey);
            EditorSceneManager.playModeStartScene = null;
        }
        if (NewPlayerTrial.Restore()) Debug.Log("[NewPlayerTrial] Your own progress is back.");
    }
}
