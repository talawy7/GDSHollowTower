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
// 23 Dec (Kerem, sound course): every source goes through Resources/Audio/HollowTowerMixer (Music, SFX, Ambience, UI, Voice).
//   Sound.PlayAt() plays a sound in the world: a 3D source at that place. The "ear" (AudioListener) stands on the witch and
//   looks the way the camera looks, so left and right on the screen are left and right in the headphones.
//   World sounds get quieter with distance but never silent, so attack warnings off-screen are still heard.

using System.Collections.Generic;
using HollowTower.Core;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace HollowTower.Audio
{
    public static class Sound
    {
        /// <summary>Plays a sound effect once. Returns false if it was skipped (missing or just played).</summary>
        public static bool Play(string id, float volume = 1f, float pitchJitter = 0.04f, float minInterval = 0.05f)
            => SoundManager.Instance != null && SoundManager.Instance.PlayOneShot(id, volume, pitchJitter, minInterval);

        /// <summary>23 Dec: a one-shot in the world (3D), heard from where it happens.</summary>
        public static bool PlayAt(Vector3 position, string id, float volume = 1f, float pitchJitter = 0.04f, float minInterval = 0.05f)
            => SoundManager.Instance != null && SoundManager.Instance.PlayOneShot(id, volume, pitchJitter, minInterval, 1f, position);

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
        private AudioListener ear; // 23 Dec
        private static AudioMixer mixer;
        private static readonly Dictionary<string, AudioMixerGroup> groups = new Dictionary<string, AudioMixerGroup>();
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

            var earObject = new GameObject("Ear");
            earObject.transform.SetParent(transform, false);
            ear = earObject.AddComponent<AudioListener>();
            UseOwnEar();

            for (int i = 0; i < VoiceCount; i++) voices.Add(NewSource("Voice " + i));
            musicA = NewSource("Music A"); musicA.loop = true; musicA.priority = 0; musicA.outputAudioMixerGroup = Group("Music");
            musicB = NewSource("Music B"); musicB.loop = true; musicB.priority = 0; musicB.outputAudioMixerGroup = Group("Music");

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
            s.spatialBlend = 0f; // 2D until PlayAt makes it a world sound
            s.outputAudioMixerGroup = Group("SFX"); // each sound sets its own group when it plays
            SetWorldRolloff(s);
            return s;
        }

        private void OnSceneChanged(Scene from, Scene to)
        {
            UseOwnEar();
            musicDuck = 1f;
            if (SceneMusic.TryGetValue(to.name, out string id)) PlayMusic(id, 1.5f);
        }

        // ---------- 23 Dec: mixer and 3D ----------

        /// <summary>Unity plays a 3D source about 2.7 dB louder than the same one in 2D (measured): this keeps the old balance.</summary>
        internal const float WorldLevel = 0.73f;

        /// <summary>The mixer group of a sound, from its name.</summary>
        internal static AudioMixerGroup GroupFor(string id)
        {
            string g = "SFX";
            if (id.StartsWith("Music_Cell_Ambience") || id.StartsWith("Ambience_") || id.StartsWith("SFX_Torch") || id.StartsWith("SFX_Water_Drip")
                || id.StartsWith("SFX_Chains") || id.StartsWith("SFX_Abyss")) g = "Ambience";
            else if (id.StartsWith("Music_")) g = "Music";
            else if (id.StartsWith("VO_") || id == "SFX_Player_Hurt") g = "Voice";
            else if (id.StartsWith("SFX_UI_") || id.StartsWith("SFX_Menu_") || id.StartsWith("SFX_Reward_") || id.StartsWith("SFX_Upgrade_")
                || id == "SFX_ElementSwitch" || id == "SFX_Skill_Ready" || id == "SFX_Q_Charged" || id == "SFX_SoulInk_Gain"
                || id == "SFX_Scribe_TextBlip" || id == "SFX_Tutorial_TaskDone" || id == "SFX_DeathScreen") g = "UI";
            return Group(g);
        }

        internal static AudioMixerGroup Group(string groupName)
        {
            if (groups.TryGetValue(groupName, out var found) && found != null) return found;
            if (mixer == null) mixer = Resources.Load<AudioMixer>("Audio/HollowTowerMixer");
            if (mixer == null) return null; // no mixer: sounds still play, straight to the speakers
            foreach (var m in mixer.FindMatchingGroups(groupName))
                if (m.name == groupName) return groups[groupName] = m;
            return null;
        }

        // One-shots in the world: full volume within 6 m, down to 45 % at 40 m, never silent.
        private static void SetWorldRolloff(AudioSource s)
        {
            s.rolloffMode = AudioRolloffMode.Custom;
            s.maxDistance = 40f;
            s.SetCustomCurve(AudioSourceCurveType.CustomRolloff, new AnimationCurve(new Keyframe(0f, 1f, 0f, 0f), new Keyframe(0.15f, 1f, 0f, 0f), new Keyframe(1f, 0.45f, 0f, 0f)));
            Soften(s);
        }

        /// <summary>No pitch bending when things move fast, and close sounds don't jump hard from ear to ear.</summary>
        internal static void Soften(AudioSource s)
        {
            s.dopplerLevel = 0f;
            s.spread = 70f;
        }

        /// <summary>Height doesn't count, only the distance on the floor.</summary>
        internal static Vector3 OnEarHeight(Vector3 p)
        {
            p.y = GameAudio.ListenerPosition.y;
            return p;
        }

        // Unity allows one listener: ours. The ones on the scene cameras are switched off.
        private void UseOwnEar()
        {
            foreach (var l in FindObjectsByType<AudioListener>())
                if (l != ear) l.enabled = false;
        }

        private void LateUpdate()
        {
            ear.transform.position = GameAudio.ListenerPosition;
            var cam = Camera.main;
            if (cam != null) ear.transform.rotation = Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f);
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

        internal bool PlayOneShot(string id, float volume, float pitchJitter, float minInterval, float basePitch = 1f, Vector3? at = null)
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
            s.outputAudioMixerGroup = GroupFor(id);
            s.spatialBlend = at.HasValue ? 1f : 0f;
            if (at.HasValue) { s.transform.position = OnEarHeight(at.Value); s.volume *= WorldLevel; }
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
            e.Begin(clip, volume * clipVolume, hearRange, GroupFor(id));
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
                next.outputAudioMixerGroup = GroupFor(id);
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
