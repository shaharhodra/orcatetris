using System.Collections;
using UnityEngine;

/// <summary>
/// Whether another app, such as Spotify, is playing music. The game never stops it (Player Settings:
/// Mute Other Audio Sources is off); it only keeps its own music down.
///
/// Android says whether anything is playing, the game included, so the game's own output is stopped for
/// a moment to ask. A phone that still says yes while nothing plays would silence the game's music for
/// good, so its yes counts only once it has also been heard to say no.
/// Elsewhere (Web, iOS, Editor) nobody is asked, and the player turns MUSIC off in the settings.
/// </summary>
public static class OtherMusic
{
    public const string CheckWorksPref = "other_music_check_works";
    private const float LongestWait = 0.4f;

    public static bool Playing { get; private set; }
    /// <summary>The phone has been asked since the game was opened.</summary>
    public static bool Asked { get; private set; }

    public static IEnumerator Check()
    {
        Asked = true;
        Playing = false;
#if UNITY_ANDROID && !UNITY_EDITOR
        AudioSettings.Mobile.StopAudioOutput();
        bool active = true;
        // The phone may take a moment to notice that the game went quiet.
        for (float end = Time.realtimeSinceStartup + LongestWait; active && Time.realtimeSinceStartup < end;)
        {
            yield return null;
            active = MusicActive();
        }
        EndCheck();

        if (!active && PlayerPrefs.GetInt(CheckWorksPref, 0) == 0)
        {
            PlayerPrefs.SetInt(CheckWorksPref, 1);
            PlayerPrefs.Save();
        }
        Playing = active && PlayerPrefs.GetInt(CheckWorksPref, 0) == 1;
#else
        yield break;
#endif
    }

    /// <summary>Gives the game its sound back; also for a check that was cut short.</summary>
    public static void EndCheck()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        AudioSettings.Mobile.StartAudioOutput();
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static bool MusicActive()
    {
        try
        {
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var audio = activity.Call<AndroidJavaObject>("getSystemService", "audio"))
                return audio.Call<bool>("isMusicActive");
        }
        catch (AndroidJavaException e)
        {
            Debug.LogWarning("[OtherMusic] " + e.Message);
            return false;
        }
    }
#endif
}
