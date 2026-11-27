// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Saves the player's progress to a JSON file (GDD: Soul Ink and unlocks are kept
// between runs; the Scribe will also keep her memory here).
//   File: Application.persistentDataPath/save.json
//   - Missing file  -> a fresh save is created.
//   - Broken file   -> it's kept as save.broken.json and a fresh save is used
//                      (GDD 5.6 fallback: the game never crashes on a bad save).
// Writes go to a temp file first, so a crash mid-save can't corrupt the save.

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HollowTower.Core
{
    [Serializable]
    public class KillCount
    {
        public string id;
        public int count;
    }

    /// <summary>A run in progress, so "Continue" can put the player back where she was.</summary>
    [Serializable]
    public class ActiveRunData
    {
        public bool inRun;
        public List<string> order = new List<string>();
        public int floorIndex;
        public float health = -1f;
        public List<string> rewardIds = new List<string>();
        public int soulInkThisRun;
    }

    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public string lastPlayed;

        [Header("Meta progress")]
        public int soulInk;
        public List<string> unlocks = new List<string>();

        [Header("Stats (the Scribe will read these)")]
        public int totalRuns;
        public int wins;
        public int deaths;
        public int furthestFloor;
        public string lastKiller;
        public List<KillCount> deathsByEnemy = new List<KillCount>();

        public ActiveRunData activeRun = new ActiveRunData();

        public void AddDeathBy(string enemyId)
        {
            if (string.IsNullOrEmpty(enemyId)) enemyId = "unknown";
            var entry = deathsByEnemy.Find(k => k.id == enemyId);
            if (entry == null) deathsByEnemy.Add(entry = new KillCount { id = enemyId });
            entry.count++;
        }
    }

    public static class SaveSystem
    {
        private static SaveData data;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");
        public static bool HasSave => File.Exists(FilePath);

        /// <summary>The current save (loaded the first time it's used).</summary>
        public static SaveData Data
        {
            get
            {
                if (data == null) Load();
                return data;
            }
        }

        public static void Load()
        {
            data = null;
            if (File.Exists(FilePath))
            {
                try
                {
                    data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
                }
                catch (Exception e)
                {
                    Debug.LogWarning($"[SaveSystem] Save file is broken ({e.Message}). Keeping it as save.broken.json and starting fresh.");
                    try { File.Copy(FilePath, Path.Combine(Application.persistentDataPath, "save.broken.json"), true); }
                    catch { /* best effort */ }
                }
            }
            data ??= new SaveData();
            data.activeRun ??= new ActiveRunData();
            data.unlocks ??= new List<string>();
            data.deathsByEnemy ??= new List<KillCount>();
        }

        public static void Save()
        {
            if (data == null) return;
            data.lastPlayed = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e)
            {
                Debug.LogError("[SaveSystem] Could not save: " + e.Message);
            }
        }

        /// <summary>Erases all progress and starts a new save.</summary>
        public static void NewGame()
        {
            try { if (File.Exists(FilePath)) File.Delete(FilePath); }
            catch (Exception e) { Debug.LogWarning("[SaveSystem] Could not delete old save: " + e.Message); }
            data = new SaveData();
            Save();
        }
    }
}
