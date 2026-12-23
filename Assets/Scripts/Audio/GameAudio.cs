// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Connects the game to its sounds. It listens to events the game already has
// (reactions, waves, run start...) and gives the witch, enemies and buttons their
// sound components (PlayerAudio, EnemyAudio, UIButtonSound) as they appear, so
// scenes and prefabs don't need any change. It also has the few helpers that
// other scripts call directly (spells, Scribe, menus).
//
// Which file plays when is written here and in PlayerAudio / EnemyAudio, so
// it's easy to find and change.
// 21 Dec (Tala: "this is the torch sound, add it but not too loud, and Morgana's voice humming, let her sing"):
//   SFX_Torch_Loop is Tala's new torch recording (made to loop smoothly), quieter (0.3, was 0.5);
//   Morgana (the Scribe) hums VO_Morgana_Hum_Loop, heard within about 10 m of her.
// 21 Dec (Tala recorded SFX_SoulInk_Gain herself with a penny): each gain that comes within 1.2 s of the last one
//   plays a little higher (up to 6 steps), so collecting a lot sounds like a rising jingle.
// 21 Dec (Tala): Morgana doesn't hum in a brand-new game, only after you have died at least once
//   (SaveSystem deaths > 0), and she stops humming while you talk to her (ScribeDialogue.IsOpen).
// 21 Dec (Tala: "add this as the abyss voice but not too loud"): SFX_Abyss_Voice_Loop. On floors with "Hole Lights"
//   (Floor 1, 2, 4) it comes from the nearest hole / empty edge, so it swells softly near the drop; on other floors
//   with an abyss (AbyssBackdrop) it is a very soft steady background.

using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HollowTower.Data;
using HollowTower.Enemies;
using HollowTower.Player;
using HollowTower.Run;
using HollowTower.Scribe;
using HollowTower.Spells;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HollowTower.Audio
{
    public class GameAudio : MonoBehaviour
    {
        /// <summary>Where loops are "heard" from: the witch, or the camera when she isn't there.</summary>
        public static Vector3 ListenerPosition
        {
            get
            {
                if (PlayerAudio.Current != null) return PlayerAudio.Current.transform.position;
                var cam = Camera.main;
                return cam != null ? cam.transform.position : Vector3.zero;
            }
        }

        private const float ScanInterval = 0.25f;
        private float scanTimer;

        private WaveSpawner boundSpawner;
        private RunManager boundRun;
        private int lastSoulInk = -1;
        private int inkStreak; private float lastInkTime = -10f; // 21 Dec
        private LoopEmitter morganaHum; // 21 Dec
        private Transform abyssVoice; private Transform[] abyssPoints; // 21 Dec
        private readonly Dictionary<LevelExit, bool> exits = new Dictionary<LevelExit, bool>();
        private readonly HashSet<Object> looped = new HashSet<Object>();
        private Coroutine ambience;

        private void OnEnable()
        {
            ElementalReactions.OnReaction += OnReaction;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void OnDisable()
        {
            ElementalReactions.OnReaction -= OnReaction;
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        // ---------- scenes ----------

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            exits.Clear();
            looped.Clear();
            boundSpawner = null;
            if (ambience != null) { StopCoroutine(ambience); ambience = null; }

            if (scene.name == "Cell")
            {
                StartCoroutine(CellArrival());
                ambience = StartCoroutine(DungeonAmbience(5f, 11f));
            }
            else if (scene.name == "Floor2") ambience = StartCoroutine(DungeonAmbience(7f, 15f));
            scanTimer = 0f;
        }

        // The cell door shuts behind the witch, then the lock turns.
        private static IEnumerator CellArrival()
        {
            yield return new WaitForSecondsRealtime(0.3f);
            Sound.Play("SFX_Door_Slam", 0.8f);
            yield return new WaitForSecondsRealtime(1.1f);
            Sound.Play("SFX_Lock_Turn", 0.7f);
        }

        // Drips and chains now and then, quiet, so the dungeon feels alive.
        private static IEnumerator DungeonAmbience(float minGap, float maxGap)
        {
            yield return new WaitForSecondsRealtime(3f);
            while (true)
            {
                if (Random.value < 0.75f) Sound.PlayAt(Around(), "SFX_Water_Drip", Random.Range(0.25f, 0.45f), 0.12f);
                else Sound.PlayAt(Around(), "SFX_Chains", 0.3f, 0.08f);
                yield return new WaitForSecondsRealtime(Random.Range(minGap, maxGap));
            }
        }

        // 23 Dec: somewhere in the dark around the witch, a different side each time (3D)
        private static Vector3 Around()
        {
            float a = Random.value * Mathf.PI * 2f;
            return ListenerPosition + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(4f, 9f);
        }

        // ---------- finding things that need sound ----------

        private void Update()
        {
            // 21 Dec: Morgana hums only after your first death, and not while you talk to her
            if (morganaHum != null)
                morganaHum.Gain = HollowTower.Core.SaveSystem.Data.deaths > 0 && !ScribeDialogue.IsOpen ? 1f : 0f;

            // 21 Dec: the abyss voice drifts to the nearest hole / edge (or stays on you if there are none)
            if (abyssVoice != null)
            {
                Vector3 ear = ListenerPosition, best = ear;
                if (abyssPoints != null && abyssPoints.Length > 0)
                {
                    float bd = float.MaxValue;
                    foreach (var p in abyssPoints)
                    {
                        if (p == null) continue;
                        float d = (p.position - ear).sqrMagnitude;
                        if (d < bd) { bd = d; best = p.position; }
                    }
                    abyssVoice.position = Vector3.Lerp(abyssVoice.position, best, Time.unscaledDeltaTime * 1.5f);
                }
                else abyssVoice.position = ear;
            }

            scanTimer -= Time.unscaledDeltaTime;
            if (scanTimer <= 0f)
            {
                scanTimer = ScanInterval;
                Scan();
            }

            // Exits: play once when they open.
            foreach (var kv in new List<KeyValuePair<LevelExit, bool>>(exits))
            {
                if (kv.Key == null) { exits.Remove(kv.Key); continue; }
                if (kv.Key.IsOpen && !kv.Value) Sound.PlayAt(kv.Key.transform.position, "SFX_Exit_Open");
                exits[kv.Key] = kv.Key.IsOpen;
            }

            // Soul Ink: a soft drop each time some is earned.
            if (RunManager.Exists)
            {
                int ink = RunManager.Instance.SoulInkThisRun;
                if (lastSoulInk >= 0 && ink > lastSoulInk)
                {
                    float now = Time.unscaledTime;
                    inkStreak = now - lastInkTime < 1.2f ? Mathf.Min(inkStreak + 1, 6) : 0;
                    lastInkTime = now;
                    Sound.PlayPitched("SFX_SoulInk_Gain", 0.5f, 1f + 0.06f * inkStreak, 0.1f); // 21 Dec: rising jingle
                }
                lastSoulInk = ink;
            }
        }

        private void Scan()
        {
            // 21 Dec: the abyss voice, once per scene that has an abyss
            if (abyssVoice == null)
            {
                var holes = GameObject.Find("Hole Lights");
                if (holes != null || FindAnyObjectByType<AbyssBackdrop>() != null)
                {
                    var go = new GameObject("Abyss Voice");
                    abyssVoice = go.transform;
                    abyssPoints = holes != null ? holes.GetComponentsInChildren<Light>(true).Select(l => l.transform).ToArray() : new Transform[0];
                    abyssVoice.position = ListenerPosition;
                    bool near = abyssPoints.Length > 0;
                    Sound.Loop("SFX_Abyss_Voice_Loop", abyssVoice, near ? 16f : 1000f, near ? 0.4f : 0.18f);
                }
            }

            foreach (var p in FindObjectsByType<PlayerController>())
                if (p.GetComponent<PlayerAudio>() == null) p.gameObject.AddComponent<PlayerAudio>();

            foreach (var e in FindObjectsByType<EnemyBase>())
                if (e.GetComponent<EnemyAudio>() == null) e.gameObject.AddComponent<EnemyAudio>();

            foreach (var b in FindObjectsByType<Button>())
                if (b.GetComponent<UIButtonSound>() == null) b.gameObject.AddComponent<UIButtonSound>();

            foreach (var x in FindObjectsByType<LevelExit>())
                if (!exits.ContainsKey(x)) exits[x] = x.IsOpen;

            foreach (var s in FindObjectsByType<ScribeNPC>())
                if (looped.Add(s))
                {
                    Sound.Loop("SFX_Scribe_Quill_Loop", s.transform, 7f, 0.45f);
                    morganaHum = Sound.Loop("VO_Morgana_Hum_Loop", s.transform, 10f, 0.55f); // 21 Dec: Morgana sings
                    if (morganaHum != null) morganaHum.Gain = 0f; // set every frame in Update
                }

            foreach (var t in FindObjectsByType<Light>())
                if (t.name.IndexOf("Torch", System.StringComparison.OrdinalIgnoreCase) >= 0 && looped.Add(t))
                    Sound.Loop("SFX_Torch_Loop", t.transform, 9f, 0.3f); // 21 Dec: was 0.5

            var spawner = FindAnyObjectByType<WaveSpawner>();
            if (spawner != null && spawner != boundSpawner)
            {
                boundSpawner = spawner;
                spawner.OnWaveStarted += _ => Sound.Play("SFX_Wave_Start", 0.9f);
                spawner.OnFloorCleared += () => Sound.Play("SFX_Wave_Clear", 0.9f);
            }

            if (RunManager.Exists && RunManager.Instance != boundRun)
            {
                boundRun = RunManager.Instance;
                boundRun.OnRunStarted += () => Sound.Play("SFX_RunStart_Light");
            }
        }

        // ---------- events ----------

        private static void OnReaction(ReactionType type, Vector3 pos)
        {
            switch (type)
            {
                case ReactionType.Shatter: Sound.PlayAt(pos, "SFX_Reaction_Shatter"); break;
                case ReactionType.Overload: Sound.PlayAt(pos, "SFX_Reaction_Overload"); break;
                case ReactionType.ChargedFreeze: Sound.PlayAt(pos, "SFX_Reaction_ChargedFreeze"); break;
            }
        }

        // ---------- helpers other scripts call ----------

        private static string ElementName(ElementType t) => t switch
        {
            ElementType.Fire => "Fire",
            ElementType.Ice => "Ice",
            _ => "Lightning",
        };

        /// <summary>A spell leaves the witch's hand (SpellCaster.OnCast).</summary>
        public static void SpellCast(SpellPayload p)
        {
            if (p == null || p.element == null || p.fusionElement != null) return; // Fusion Strike has its own sound
            if (p.delivery == DeliveryType.Orb) Sound.PlayAt(ListenerPosition, "SFX_Orb_Cast", 0.9f);
            else Sound.PlayAt(ListenerPosition, $"SFX_{ElementName(p.element.type)}_Cast", p.delivery == null ? 0.55f : 0.9f, 0.06f, 0.07f);
        }

        /// <summary>The flying hum of a big spell (E abilities and Fusion Strike). Normal shots stay quiet.</summary>
        public static void SpellFlying(SpellPayload p, Transform projectile)
        {
            if (p == null || p.element == null || p.delivery == null || p.casterTeam != Core.Team.Player) return;
            Sound.Loop($"SFX_{ElementName(p.element.type)}_Projectile_Loop", projectile, 16f, 0.4f);
        }

        /// <summary>A spell hits something. explode = Nova / area spells.</summary>
        public static void SpellImpact(SpellPayload p, bool explode, Vector3 at)
        {
            if (p == null || p.element == null) return;
            if (explode) Sound.PlayAt(at, "SFX_Nova_Explosion", 0.9f);
            else Sound.PlayAt(at, $"SFX_{ElementName(p.element.type)}_Impact", p.delivery == null ? 0.45f : 0.85f, 0.08f, 0.06f);
        }
    }
}
