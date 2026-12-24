using UnityEngine;

// Phones draw 30 frames a second unless a game asks for more, which makes a dragged piece move in
// steps behind the finger. Other platforms already follow the screen. Self-bootstrapping.
public static class FrameRate
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Set()
    {
        if (Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer)
            Application.targetFrameRate = GameSettings.GetInt(RemoteConfigKeys.MobileFrameRate);
    }
}
