// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 14 Dec (Kerem): the Warden's voice lines (Assets/Audio/Voice/Warden, Tala's IDs like VO_Warden_Intro_01).
// The sound library treats "_01/_02" as takes of one sound, so VO_Warden_Intro_01..04 all live under
// "VO_Warden_Intro". This picks the exact file by name, or a random one when only the group is given
// ("VO_Warden_Beam" = Beam_01 or Beam_02).
//   Talk()   the talk before the fight: every line is spoken, a new line cuts the old one.
//   Say()    must-hear lines (phase 2, his death, your death): cuts whatever he was saying.
//   Fight()  battle barks: only sometimes (chance), never over another line, at most one every few seconds.
// Only one line at a time, from one 2D source that ignores the pause (the talk runs while the game is paused).
// The voice is pitched down with an echo and a stone-room reverb (numbers at the top), and the music dips
// a little while he talks.

using System.Collections;
using HollowTower.Core;
using HollowTower.Enemies.Boss;
using UnityEngine;

namespace HollowTower.Audio
{
    public class WardenVoice : MonoBehaviour
    {
        private const float BarkGap = 7f;      // seconds of quiet between two battle barks
        private const float Volume = 1f;

        // 14 Dec (Kerem: "yankılı ve canavarımsı"): deeper and in a big stone hall.
        private const float Pitch = 0.88f;     // lower = deeper and slower, more monster (1 = his real voice)
        private const float EchoDelay = 170f;  // ms between the voice and its echo
        private const float EchoDecay = 0.3f;  // how much each echo fades (0..1)
        private const float EchoWet = 0.35f;   // how loud the echo is
        // Kerem: music a little quieter while he talks.
        private const float MusicWhileTalking = 0.33f; // 1 = no change; not 0.35, that is the death screen (14 Dec: 0.6 -> 0.33, Kerem: he got lost under the music)

        private static WardenVoice instance;
        private AudioSource source;
        private SoundLibrary library;
        private float nextBark;
        private bool playerWasLow;
        private bool ducking;

        private static WardenVoice Get()
        {
            if (instance != null) return instance;
            var go = new GameObject("Warden Voice");
            instance = go.AddComponent<WardenVoice>();
            instance.source = go.AddComponent<AudioSource>();
            instance.source.playOnAwake = false;
            instance.source.spatialBlend = 0f;
            instance.source.outputAudioMixerGroup = SoundManager.Group("Voice"); // 23 Dec
            instance.source.ignoreListenerPause = true;
            instance.source.pitch = Pitch;
            var reverb = go.AddComponent<AudioReverbFilter>();
            reverb.reverbPreset = AudioReverbPreset.Stoneroom;
            var echo = go.AddComponent<AudioEchoFilter>();
            echo.delay = EchoDelay;
            echo.decayRatio = EchoDecay;
            echo.wetMix = EchoWet;
            echo.dryMix = 1f;
            instance.library = Resources.Load<SoundLibrary>(SoundLibrary.ResourcePath);
            return instance;
        }

        private void OnDestroy()
        {
            if (ducking) SetDuck(false);
            if (instance == this) instance = null;
        }

        // Music dips while he talks and comes back after. Leaves it alone if something else
        // (the death screen) has lowered it meanwhile.
        private void Update()
        {
            bool talking = source != null && source.isPlaying;
            if (talking != ducking) SetDuck(talking);
        }

        private void SetDuck(bool on)
        {
            var sm = SoundManager.Instance;
            if (sm == null) { ducking = false; return; }
            if (on && sm.musicDuck >= 0.999f) { sm.musicDuck = MusicWhileTalking; ducking = true; }
            else if (!on)
            {
                if (Mathf.Approximately(sm.musicDuck, MusicWhileTalking)) sm.musicDuck = 1f;
                ducking = false;
            }
        }

        // ---------- what the other scripts call ----------

        /// <summary>The talk before the fight: speaks the line that matches this text.</summary>
        public static void Talk(WardenScript script, string text)
        {
            if (script == null || string.IsNullOrEmpty(text)) return;
            string id = null;
            for (int i = 0; i < script.lines.Length; i++)
                if (script.lines[i] == text) id = "VO_Warden_Intro_" + (i + 1).ToString("00");
            if (text == script.replyA) id = "VO_Warden_ReplyA";
            else if (text == script.replyB) id = "VO_Warden_ReplyB";
            else if (text == script.lastLine) id = "VO_Warden_Intro_Last";
            if (id != null) Say(id);
        }

        /// <summary>Always heard: stops whatever he was saying.</summary>
        public static void Say(string id, float delay = 0f)
        {
            var v = Get();
            if (delay > 0f) v.StartCoroutine(v.Later(id, delay));
            else v.Speak(id);
        }

        /// <summary>A battle bark: only with this chance, never over another line, and not too often.</summary>
        public static void Fight(string id, float chance = 0.5f)
        {
            var v = Get();
            if (v.source.isPlaying || Time.unscaledTime < v.nextBark || Random.value > chance) return;
            v.Speak(id);
        }

        /// <summary>Called every frame during the fight: "I can hear your heart slowing." once when she drops low.</summary>
        public static void WatchPlayer(Health player)
        {
            if (player == null || player.IsDead || player.Max <= 0f) return;
            var v = Get();
            float k = player.Current / player.Max;
            if (k < 0.25f && !v.playerWasLow) { v.playerWasLow = true; Fight("VO_Warden_PlayerLow_01", 1f); }
            else if (k > 0.5f) v.playerWasLow = false;
        }

        /// <summary>Stop talking (the boss is gone, the scene ends).</summary>
        public static void Stop() { if (instance != null) { instance.StopAllCoroutines(); instance.source.Stop(); } }

        // ---------- inside ----------

        private IEnumerator Later(string id, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            Speak(id);
        }

        private void Speak(string id)
        {
            var clip = Find(id, out float clipVolume);
            if (clip == null) { Debug.LogWarning($"[Sound] No Warden line called '{id}' yet (Assets/Audio/Voice/Warden). It stays silent."); return; }
            source.Stop();
            source.clip = clip;
            source.volume = Mathf.Clamp01(Volume * clipVolume * GameSettings.SfxVolume);
            source.Play();
            nextBark = Time.unscaledTime + clip.length + BarkGap;
        }

        /// <summary>The exact file (VO_Warden_Intro_01), else a random take of the group (VO_Warden_Beam).</summary>
        private AudioClip Find(string id, out float volume)
        {
            volume = 1f;
            if (library == null) library = Resources.Load<SoundLibrary>(SoundLibrary.ResourcePath);
            if (library == null) return null;
            var direct = library.Find(id);
            if (direct != null && direct.clips != null && direct.clips.Length > 0)
            {
                volume = direct.volume;
                return direct.clips[Random.Range(0, direct.clips.Length)];
            }
            // "VO_Warden_Intro_01" is stored as a take of "VO_Warden_Intro": pick that exact file.
            int cut = id.LastIndexOf('_');
            if (cut <= 0) return null;
            var group = library.Find(id.Substring(0, cut));
            if (group == null || group.clips == null) return null;
            volume = group.volume;
            foreach (var c in group.clips) if (c != null && c.name == id) return c;
            return null;
        }
    }
}
