// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Player settings (separate from the save, so "New Game" keeps them).
//   File: Application.persistentDataPath/settings.json
// Audio: master / music / effects volume. Video: fullscreen, resolution,
// quality, vsync. Gameplay: damage numbers, camera distance.
// Controls: key rebinding overrides (see GameInput).
// Loaded and applied automatically when the game starts.

using System;
using System.IO;
using UnityEngine;

namespace HollowTower.Core
{
    [Serializable]
    public class SettingsData
    {
        [Range(0f, 1f)] public float masterVolume = 1f;
        [Range(0f, 1f)] public float musicVolume = 0.7f;
        [Range(0f, 1f)] public float sfxVolume = 1f;

        public bool fullscreen = true;
        public int resolutionWidth;   // 0 = leave as is
        public int resolutionHeight;
        public int qualityLevel = -1; // -1 = leave as is
        public bool vSync = true;

        public bool showDamageNumbers = true;
        public float cameraDistance = 12f;

        public string bindingOverrides = "";
    }

    public static class GameSettings
    {
        private static SettingsData current;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "settings.json");

        public static SettingsData Current
        {
            get
            {
                if (current == null) Load();
                return current;
            }
        }

        /// <summary>Volume to use for music sources (already includes master).</summary>
        public static float MusicVolume => Current.musicVolume;
        /// <summary>Volume to use for sound-effect sources (already includes master).</summary>
        public static float SfxVolume => Current.sfxVolume;

        public static event Action OnChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void LoadAtStartup()
        {
            Load();
            Apply(applyScreen: true);
        }

        public static void Load()
        {
            current = null;
            try
            {
                if (File.Exists(FilePath)) current = JsonUtility.FromJson<SettingsData>(File.ReadAllText(FilePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[GameSettings] Settings file is broken, using defaults: " + e.Message);
            }
            current ??= new SettingsData();
        }

        public static void Save()
        {
            try { File.WriteAllText(FilePath, JsonUtility.ToJson(Current, true)); }
            catch (Exception e) { Debug.LogError("[GameSettings] Could not save settings: " + e.Message); }
        }

        /// <summary>Pushes the settings into Unity. Call after changing a value.</summary>
        public static void Apply(bool applyScreen = false)
        {
            var s = Current;
            AudioListener.volume = s.masterVolume;
            QualitySettings.vSyncCount = s.vSync ? 1 : 0;
            if (s.qualityLevel >= 0 && s.qualityLevel < QualitySettings.names.Length)
                QualitySettings.SetQualityLevel(s.qualityLevel, true);

            if (applyScreen && !Application.isEditor)
            {
                var mode = s.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
                if (s.resolutionWidth > 0 && s.resolutionHeight > 0) Screen.SetResolution(s.resolutionWidth, s.resolutionHeight, mode);
                else Screen.fullScreenMode = mode;
            }
            OnChanged?.Invoke();
        }
    }
}
