#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Editor only: puts this computer's saved progress aside, so that the game can be played as someone
// who has just installed it, and brings it back afterwards. See NewPlayerTrialMenu. While a trial is on, AccountManager stays
// off the cloud: the signed-in account would bring its levels and coins back, and the trial's empty
// save would be written over the account's.
public static class NewPlayerTrial
{
    [Serializable]
    private class Saved
    {
        public List<string> intKeys = new List<string>();
        public List<int> ints = new List<int>();
        public List<string> textKeys = new List<string>();
        public List<string> texts = new List<string>();
        public bool hadProgress;
        public string progress = "";
        public bool complete;
    }

    // All that the game keeps in PlayerPrefs. A new key belongs here too.
    private static readonly string[] IntKeys =
    {
        "selected_game_mode", "classic_pirate_mode", "settings_sound_enabled", "settings_music_enabled", "settings_vibration_enabled",
        ScoreManager.HIGH_SCORE, ScoreManager.HIGH_SCORE_BLOCK_ARMADA,
        BlockArmadaFirstMove.SeenPref, BlockArmadaFirstMove.OldTutorialPref,
        BlockArmadaSpecialBlock.TestEveryTrayPref, BlockArmadaEnemies.TestEarlyPref, OtherMusic.CheckWorksPref
    };
    private static readonly string[] TextKeys =
    {
        ScoreManager.PLAYER_DATA, BlockArmadaTutorial.SeenPref,
        SavedGameKeeper.ClassicKey, SavedGameKeeper.PirateKey, SavedGameKeeper.AdventureKey
    };

    private static string BackupPath => Path.Combine(Application.persistentDataPath, "before_new_player_trial.json");
    private static string ProgressPath => Path.Combine(Application.persistentDataPath, "player_progress.json");

    /// <summary>The saved progress is put aside.</summary>
    public static bool Active => File.Exists(BackupPath);

    /// <summary>Puts the progress aside and leaves the game as just installed. False if it could not be kept safe; then nothing changed.</summary>
    public static bool Begin()
    {
        if (!Active && !Keep()) return false;      // a trial that is still on must not become the backup
        foreach (string key in IntKeys) PlayerPrefs.DeleteKey(key);
        foreach (string key in TextKeys) PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
        File.Delete(ProgressPath);
        return true;
    }

    /// <summary>Brings the progress back, and drops what the trial saved.</summary>
    public static bool Restore()
    {
        if (!Active) return false;
        Saved saved = Read(BackupPath);
        if (saved == null)
        {
            Debug.LogError("[NewPlayerTrial] Could not read the backup; it is left at " + BackupPath);
            return false;
        }
        foreach (string key in IntKeys) PlayerPrefs.DeleteKey(key);
        foreach (string key in TextKeys) PlayerPrefs.DeleteKey(key);
        for (int i = 0; i < saved.intKeys.Count; i++) PlayerPrefs.SetInt(saved.intKeys[i], saved.ints[i]);
        for (int i = 0; i < saved.textKeys.Count; i++) PlayerPrefs.SetString(saved.textKeys[i], saved.texts[i]);
        PlayerPrefs.Save();
        if (saved.hadProgress) File.WriteAllText(ProgressPath, saved.progress);
        else File.Delete(ProgressPath);

        // The last backup stays beside it, just in case.
        string last = BackupPath + ".last";
        File.Delete(last);
        File.Move(BackupPath, last);
        return true;
    }

    private static bool Keep()
    {
        try
        {
            var saved = new Saved { complete = true, hadProgress = File.Exists(ProgressPath) };
            if (saved.hadProgress) saved.progress = File.ReadAllText(ProgressPath);
            foreach (string key in IntKeys)
                if (PlayerPrefs.HasKey(key))
                {
                    saved.intKeys.Add(key);
                    saved.ints.Add(PlayerPrefs.GetInt(key));
                }
            foreach (string key in TextKeys)
                if (PlayerPrefs.HasKey(key))
                {
                    saved.textKeys.Add(key);
                    saved.texts.Add(PlayerPrefs.GetString(key));
                }

            // Written under another name and read back first: a half-written backup never counts.
            string draft = BackupPath + ".tmp", json = JsonUtility.ToJson(saved);
            File.WriteAllText(draft, json);
            Saved check = Read(draft);
            if (check == null || JsonUtility.ToJson(check) != json) return false;
            File.Move(draft, BackupPath);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("[NewPlayerTrial] The progress could not be put aside: " + e.Message);
            return false;
        }
    }

    private static Saved Read(string path)
    {
        try
        {
            var saved = JsonUtility.FromJson<Saved>(File.ReadAllText(path));
            return saved != null && saved.complete && saved.intKeys.Count == saved.ints.Count && saved.textKeys.Count == saved.texts.Count ? saved : null;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
#endif
