// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// The one place that plays sounds and music. Call it from anywhere:
//
//   Sound.Play("SFX_Fire_Cast");                 // one-shot sound effect
//   Sound.Loop("SFX_Torch_Loop", transform, 10f); // loop that follows an object, heard within 10 m of the witch
//   Sound.Music("Music_Tutorial");                // crossfade to another music track
//
// Names are the file names in Assets/Audio (without _01/_02 for variants).
// A missing sound is simply silent (with one warning in the Console), so the
// game never breaks because a file isn't made yet.
// Volumes follow the Music / Effects sliders in Settings (Master is global).
// The manager creates itself before the first scene loads; nothing to place in scenes.
// 14 Dec (Tala): the Boss level starts with a normal fight track (Knights' Hall); the Warden's music only starts
//   when his fight begins (WardenEncounter.Begin).
// 21 Dec (Tala's audio design): Sound.PlayPitched() plays a one-shot at a chosen pitch (Soul Ink climbs in pitch
//   when several come in quickly).

using System.Collections.Generic;
using HollowTower.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowTower.Audio
{
    public static class Sound
    {
        /// <summary>Plays a sound effect once. Returns false if it was skipped (missing or just played).</summary>
        public static bool Play(string id, float volume = 1f, float pitchJitter = 0.04f, float minInterval = 0.05f)
            => SoundManager.Instance != null && SoundManager.Instance.PlayOneShot(id, volume, pitchJitter, minInterval);

        /// <summary>21 Dec: a one-shot at a set pitch (1 = normal), with a tiny random wobble.</summary>
        public static bool PlayPitched(string id, float volume, float pitch, float minInterval = 0.05f)
            => SoundManager.Instance != null && SoundManager.Instance.PlayOneShot(id, volume, 0.015f, minInterval, pitch);

        /// <summary>A looping sound that follows <paramref name="owner"/> and fades with distance to the witch. Destroy the returned object (or the owner) to stop it.</summary>
        public static LoopEmitter Loop(string id, Transform owner, float hearRange = 12f, float volume = 1f)
            => SoundManager.Instance != null ? SoundManager.Instance.StartLoop(id, owner, hearRange, volume) : null;

        /// <summary>Crossfades to a music track (it loops). Same track again = nothing happens.</summary>
        public static void Music(string id, float fade = 1.5f) => SoundManager.Instance?.PlayMusic(id, fade);

        public static void StopMusic(float fade = 1.5f) => SoundManager.Instance?.PlayMusic(null, fade);

        /// <summary>Makes the music quieter (0..1) without changing the track, e.g. under the death screen.</summary>
        public static void DuckMusic(float multiplier) { if (SoundManager.Instance != null) SoundManager.Instance.musicDuck = Mathf.Clamp01(multiplier); }
    }

    public class SoundManager : MonoBehaviour
    {
        public static SoundManager Instance { get; private set; }

        /// <summary>Which music plays in which scene. A scene that isn't listed keeps the current music.</summary>
        private static readonly Dictionary<string, string> SceneMusic = new Dictionary<string, string>
        {
            { "MainMenu", "Music_MainMenu" },
            { "Cell", "Music_Cell_Ambience" },
            { "Tutorial", "Music_Tutorial" },
            { "Floor1", "Music_Floor1_GoblinWarrens" },
            { "Floor2", "Music_Floor2_HauntedCells" },
            { "Floor3", "Music_Floor3_KnightsHall" },
            { "Floor4", "Music_Floor4_TortureChambers" },
            { "Boss", "Music_Floor3_KnightsHall" }, // 14 Dec: the waves first; Music_Boss_Warden starts with his fight
        };

        private const int VoiceCount = 24;
        private const float MusicBaseVolume = 0.55f; // music sits under the effects

        private SoundLibrary library;
        private readonly List<AudioSource> voices = new List<AudioSource>();
        private int nextVoice;
        private readonly Dictionary<string, float> lastPlayed = new Dictionary<string, float>();
        private readonly HashSet<string> warned = new HashSet<string>();

        private AudioSource musicA, musicB, musicCurrent;
        private string musicId;
        private float musicFade = 1.5f;
        internal float musicDuck = 1f;
        private float currentDuck = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Create()
        {
            if (Instance != null) return;
            var go = new GameObject("SoundManager");
            DontDestroyOnLoad(go);
            go.AddComponent<SoundManager>();
            go.AddComponent<GameAudio>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            library = Resources.Load<SoundLibrary>(SoundLibrary.ResourcePath);
            if (library == null) Debug.LogWarning("[Sound] No SoundLibrary found. Use Hollow Tower > Audio > Rebuild Sound Library.");

            for (int i = 0; i < VoiceCount; i++) voices.Add(NewSource("Voice " + i));
            musicA = NewSource("Music A"); musicA.loop = true;
            musicB = NewSource("Music B"); musicB.loop = true;

            SceneManager.activeSceneChanged += OnSceneChanged;
        }

        // The first scene doesn't always send activeSceneChanged (e.g. pressing Play in the editor).
        private void Start() => OnSceneChanged(default, SceneManager.GetActiveScene());

        private void OnDestroy()
        {
            if (Instance == this) SceneManager.activeSceneChanged -= OnSceneChanged;
        }

        private AudioSource NewSource(string sourceName)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f; // top-down camera: everything is heard "on screen"
            return s;
        }

        private void OnSceneChanged(Scene from, Scene to)
        {
            musicDuck = 1f;
            if (SceneMusic.TryGetValue(to.name, out string id)) PlayMusic(id, 1.5f);
        }

        // ---------- sound effects ----------

        internal AudioClip Clip(string id, out float volume)
        {
            volume = 1f;
            if (string.IsNullOrEmpty(id)) return null;
            var clip = library != null ? library.Pick(id, out volume) : null;
            if (clip == null && warned.Add(id)) Debug.LogWarning($"[Sound] No sound called '{id}' yet (Assets/Audio). It stays silent.");
            return clip;
        }

        internal bool PlayOneShot(string id, float volume, float pitchJitter, float minInterval, float basePitch = 1f)
        {
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(id, out float last) && now - last < minInterval) return false;

            var clip = Clip(id, out float clipVolume);
            if (clip == null) return false;
            lastPlayed[id] = now;

            // Use a free voice; if all are busy, take the next one in turn.
            AudioSource s = null;
            for (int i = 0; i < voices.Count; i++)
            {
                var v = voices[(nextVoice + i) % voices.Count];
                if (!v.isPlaying) { s = v; break; }
            }
            if (s == null) s = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Count;

            s.clip = clip;
            s.volume = Mathf.Clamp01(volume * clipVolume * GameSettings.SfxVolume);
            s.pitch = basePitch + Random.Range(-pitchJitter, pitchJitter);
            s.Play();
            return true;
        }

        internal LoopEmitter StartLoop(string id, Transform owner, float hearRange, float volume)
        {
            if (owner == null) return null;
            var clip = Clip(id, out float clipVolume);
            if (clip == null) return null;
            var go = new GameObject("Loop " + id);
            go.transform.SetParent(owner, false);
            var e = go.AddComponent<LoopEmitter>();
            e.Begin(clip, volume * clipVolume, hearRange);
            return e;
        }

        // ---------- music ----------

        internal void PlayMusic(string id, float fade)
        {
            if (id == musicId) return;
            musicId = id;
            musicFade = Mathf.Max(0.05f, fade);

            AudioClip clip = string.IsNullOrEmpty(id) ? null : Clip(id, out _);
            AudioSource next = musicCurrent == musicA ? musicB : musicA;
            if (clip != null)
            {
                next.clip = clip;
                next.volume = 0f;
                next.Play();
                musicCurrent = next;
            }
            else musicCurrent = null; // fade the old one out to silence
        }

        private void Update()
        {
            float target = MusicBaseVolume * GameSettings.MusicVolume;
            currentDuck = Mathf.MoveTowards(currentDuck, musicDuck, Time.unscaledDeltaTime);
            float step = Time.unscaledDeltaTime / musicFade;

            FadeMusic(musicA, musicA == musicCurrent ? target * currentDuck : 0f, step * target);
            FadeMusic(musicB, musicB == musicCurrent ? target * currentDuck : 0f, step * target);
        }

        private static void FadeMusic(AudioSource s, float target, float step)
        {
            if (!s.isPlaying) return;
            s.volume = Mathf.MoveTowards(s.volume, target, Mathf.Max(step, 0.0001f));
            if (target <= 0f && s.volume <= 0.0001f) s.Stop();
        }
    }
}
