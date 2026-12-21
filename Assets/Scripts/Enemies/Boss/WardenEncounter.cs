// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: The Warden fight in the Boss scene (idea by Tala).
//   1. The WaveSpawner calls Begin() after the last wave instead of opening the exit.
//   2. The room darkens; a 3D cutscene (black bars, the camera in front of him) as he comes down from above.
//   3. He talks (WardenDialogue); you answer.
//   4. The boss bar appears and the fight starts (WardenBoss).
//   5. When he dies the room brightens again and the Victory exit opens.
// Put this object where he should land. The yellow circle (Scene view) is the arena:
// attacks, the beam and the rising ink stay inside it.
// Test: in Play mode, Hollow Tower > Debug > Start Warden Fight Now (skips the waves), or press K to kill waves.
// 10 Dec: when the fight starts it adds WardenHealthDrops (Soul Hearts that heal the player, Tala).
// 13 Dec (Kerem, sound only): his landing plays SFX_Warden_Arrive (line marked "// sound").
// 18 Dec (Tala: "we see his side, not his face"): during the talk the camera follows the way his chest really
//   faces (WardenAnimator.VisualForward, smoothed) and aims at his real head, so it stays in front of his face even
//   when his talking animation turns him.
// 14 Dec (Tala): the level plays normal fight music; his boss music starts here, when his fight begins.
// 21 Dec (Tala): when he lands, his name card shows (BossTitleCard); the talk opens after it fades.
// 14 Dec (Tala): when he dies, the souls-like "WARDEN FELLED" screen plays, then you wake in the Cell (HollowTower.UI.WinScreen).

using System;
using System.Collections;
using HollowTower.Player;
using HollowTower.Spells;
using UnityEngine;

namespace HollowTower.Enemies.Boss
{
    public class WardenEncounter : MonoBehaviour
    {
        [Tooltip("The Warden prefab (Prefabs/Made Models/Warden).")]
        public GameObject wardenPrefab;
        [Tooltip("Arena size around this object. The ink fills it; the beam reaches across it.")]
        public float arenaRadius = 13f;
        [Tooltip("Optional: the arena's middle, if it isn't where he lands.")]
        public Transform arenaCenter;
        [Tooltip("Stone pillar that rises for cover during his beam. Empty = a plain pillar.")]
        public GameObject coverPillarPrefab;
        [Tooltip("How much darker the room gets while he is here (0 = no change).")]
        [Range(0f, 1f)] public float darken = 0.45f;
        [Tooltip("While he is here the fog, light and abyss turn this colour (Tala: red), then back when he dies.")]
        public Color bossFog = new Color(0.28f, 0.03f, 0.05f);
        public Color bossAmbient = new Color(0.45f, 0.18f, 0.2f);
        public Color bossGlow = new Color(1f, 0.15f, 0.08f);
        [Tooltip("What he says.")]
        public WardenScript script = new WardenScript();

        public bool Done { get; private set; }
        public bool Started { get; private set; }
        public WardenBoss Boss { get; private set; }

        private Color ambient0, fog0, camBg0;
        private readonly System.Collections.Generic.List<(Light l, Color c)> abyssLights = new System.Collections.Generic.List<(Light, Color)>();
        private float fogDensity0;

        public void Begin(Action onDefeated)
        {
            if (Started) return;
            Started = true;
            HollowTower.Audio.Sound.Music("Music_Boss_Warden", 2f); // 14 Dec: the boss music starts with his fight
            StartCoroutine(Run(onDefeated));
        }

        private IEnumerator Run(Action onDefeated)
        {
            if (wardenPrefab == null)
            {
                Debug.LogWarning("[Warden] No Warden prefab on the Warden Encounter. Run Hollow Tower > Make Warden Boss.", this);
                Done = true; onDefeated?.Invoke(); yield break;
            }

            Vector3 center = arenaCenter != null ? arenaCenter.position : transform.position;
            Vector3 land = FloorNear(transform.position); // 10 Dec: never land over the void

            // The room darkens and rumbles.
            // 10 Dec (Tala): the fog turns red while he is here.
            ambient0 = RenderSettings.ambientLight; fog0 = RenderSettings.fogColor; fogDensity0 = RenderSettings.fogDensity;
            var mainCam = Camera.main;
            camBg0 = mainCam != null ? mainCam.backgroundColor : Color.black;
            abyssLights.Clear();
            var abyssRoot = GameObject.Find("Abyss (outside the map)");
            if (abyssRoot != null) foreach (var l in abyssRoot.GetComponentsInChildren<Light>()) abyssLights.Add((l, l.color));
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                float k = t / 1.5f;
                SetRed(k);
                if (UnityEngine.Random.value < 0.1f) SpellFX.Shake(0.08f);
                yield return null;
            }

            // 3D entrance cutscene (Tala): black bars, the camera stays in front of him (no circling) looking up as he
            // comes down, then moves in face to face while he talks.
            var player = FindAnyObjectByType<PlayerController>();
            if (player != null) player.ControlEnabled = false;
            var cam = Camera.main;
            Behaviour camRig = cam != null ? cam.GetComponentInParent<HollowTower.CameraSystem.TopDownCamera>() : null;
            Vector3 camPos0 = cam != null ? cam.transform.position : Vector3.zero;
            Quaternion camRot0 = cam != null ? cam.transform.rotation : Quaternion.identity;
            float fov0 = cam != null ? cam.fieldOfView : 60f;
            if (camRig != null) camRig.enabled = false;
            var bars = CinematicBars.Show();

            Vector3 face = player != null ? player.transform.position - land : -transform.forward;
            face.y = 0f;
            if (face.sqrMagnitude < 0.01f) face = Vector3.back;
            face.Normalize();
            var go = Instantiate(wardenPrefab, land + Vector3.up * 16f, Quaternion.LookRotation(face));
            Boss = go.GetComponent<WardenBoss>();
            if (Boss == null) { Debug.LogWarning("[Warden] The prefab has no WardenBoss.", this); EndCutscene(cam, camRig, camPos0, camRot0, fov0, bars, player); Done = true; onDefeated?.Invoke(); yield break; }
            if (coverPillarPrefab != null) Boss.coverPillarPrefab = coverPillarPrefab;
            Boss.enabled = false; // don't snap to the floor while he descends
            Color c = WardenBoss.ColorOf(WardenElement.Fire);
            Vector3 side = Vector3.Cross(Vector3.up, face);

            // Shot 1: from the witch's side, low, looking up at the sky where he appears.
            
            const float descend = 3.6f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / descend)
            {
                float k = 1f - (1f - t) * (1f - t);
                go.transform.position = Vector3.Lerp(land + Vector3.up * 16f, land, k);
                if (UnityEngine.Random.value < 0.5f) SpellFX.Sparks(go.transform.position + Vector3.up * 2.5f, c, 8, 4f, 0.25f, 0.7f);
                if (cam != null)
                {
                    // Glide from the game view into the low shot, then slowly circle around him.
                    float blend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 3f));
                    // In front of him, never circling: the camera pushes in, rises and slides a little sideways.
                    float e = Mathf.SmoothStep(0f, 1f, t);
                    Vector3 shot = land + face * Mathf.Lerp(13f, 9f, e) + side * Mathf.Lerp(-1.8f, 1.8f, e)
                                 + Vector3.up * Mathf.Lerp(0.8f, 2.6f, e)
                                 + new Vector3(Mathf.Sin(Time.time * 1.7f), Mathf.Sin(Time.time * 2.3f), 0f) * 0.06f; // slight handheld feel
                    cam.transform.position = Vector3.Lerp(camPos0, shot, blend);
                    Vector3 look = go.transform.position + Vector3.up * 3f;
                    cam.transform.rotation = Quaternion.Slerp(camRot0, Quaternion.LookRotation(look - cam.transform.position), blend);
                    cam.fieldOfView = Mathf.Lerp(fov0, 50f, blend);
                }
                yield return null;
            }
            go.transform.position = land;
            SpellVisuals.Ring(land, c, 6f);
            SpellFX.Flash(land + Vector3.up, c, 14f, 24f, 1f);
            SpellFX.Sparks(land + Vector3.up * 0.5f, c, 90, 12f, 0.35f, 1.2f, 0.5f);
            WardenVfx.Shockwave(land, c, 9f, 0.7f);
            HollowTower.Audio.Sound.Play("SFX_Warden_Arrive", 1f, 0f, 1f); // sound
            SpellFX.Shake(0.7f);
            Boss.enabled = true;
            Boss.Init(center, arenaRadius);
            BossTitleCard.Show("THE WARDEN", "Keeper of the Hollow Tower"); // 21 Dec

            // He keeps breathing, swaying and glowing while the game is paused for the talk.
            var bossAnim = Boss.GetComponent<WardenAnimator>();
            if (bossAnim != null) { bossAnim.SetUnscaled(true); bossAnim.SetTalking(true); }

            // Shot 2: push in on his face for the talk (keeps moving while the game is paused).
            bool talked = false;
            float talkTime = 0f;
            Vector3 closeFrom = cam != null ? cam.transform.position : Vector3.zero;
            Quaternion closeRot = cam != null ? cam.transform.rotation : Quaternion.identity;
            bool opened = false;
            Vector3 faceCam = face; // 18 Dec: smoothed direction his face really points
            while (!talked)
            {
                float dt = Time.unscaledDeltaTime;
                talkTime += dt;
                if (cam != null)
                {
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(talkTime / 1.2f));
                    // 18 Dec: follow his real facing (his talking animation can turn him) and his real head.
                    if (bossAnim != null)
                    {
                        faceCam = Vector3.Slerp(faceCam, bossAnim.VisualForward, Mathf.Clamp01(dt * 4f));
                        faceCam.y = 0f;
                        if (faceCam.sqrMagnitude < 0.0001f) faceCam = face;
                        faceCam.Normalize();
                    }
                    Vector3 sideCam = Vector3.Cross(Vector3.up, faceCam);
                    // Face to face: right in front of him, looking at his head.
                    // Aim a bit below his head so his face sits in the top half, above the dialogue box.
                    Vector3 head = bossAnim != null ? bossAnim.HeadPosition - Vector3.up * 0.4f : land + Vector3.up * 3.2f;
                    // Slow push-in with a gentle sideways sway and a little rise and fall (no circling).
                    float push = Mathf.Min(2f, talkTime * 0.12f);
                    Vector3 close = land + faceCam * (9.5f - push) + sideCam * Mathf.Sin(talkTime * 0.35f) * 1.2f
                                  + Vector3.up * (4.2f + Mathf.Sin(talkTime * 0.5f) * 0.25f);
                    cam.transform.position = Vector3.Lerp(closeFrom, close, k);
                    cam.transform.rotation = Quaternion.Slerp(closeRot, Quaternion.LookRotation(head - cam.transform.position), k);
                    cam.fieldOfView = Mathf.Lerp(50f, 42f, k);
                }
                if (!opened && talkTime > BossTitleCard.Duration + 0.2f)
                {
                    opened = true;
                    WardenDialogue.Open(script, () => talked = true);
                }
                yield return null;
            }

            if (bossAnim != null) { bossAnim.SetUnscaled(false); bossAnim.SetTalking(false); }

            // Back to the game camera, then the fight starts.
            Vector3 fromPos = cam != null ? cam.transform.position : Vector3.zero;
            Quaternion fromRot = cam != null ? cam.transform.rotation : Quaternion.identity;
            float fromFov = cam != null ? cam.fieldOfView : fov0;
            for (float t = 0f; t < 1f && cam != null; t += Time.unscaledDeltaTime / 0.9f)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                cam.transform.position = Vector3.Lerp(fromPos, camPos0, k);
                cam.transform.rotation = Quaternion.Slerp(fromRot, camRot0, k);
                cam.fieldOfView = Mathf.Lerp(fromFov, fov0, k);
                yield return null;
            }
            EndCutscene(cam, camRig, camPos0, camRot0, fov0, bars, player);

            // Fight!
            BossHealthBar.Show(Boss);
            Boss.BeginFight();
            gameObject.AddComponent<WardenHealthDrops>().Init(Boss); // 10 Dec: Soul Hearts that heal during the fight
            bool dead = false;
            Boss.OnDefeated += () => dead = true;
            while (!dead && Boss != null) yield return null;

            // Victory: light comes back, the exit opens.
            for (float t = 0f; t < 1.5f; t += Time.deltaTime)
            {
                float k = t / 1.5f;
                SetRed(1f - k);
                yield return null;
            }
            SetRed(0f);
            RenderSettings.fogDensity = fogDensity0;
            Done = true;
            onDefeated?.Invoke();
            HollowTower.UI.WinScreen.ShowFelled(); // 14 Dec: win screen, then the Cell
        }

        /// <summary>0 = the level's own colours, 1 = his red (fog, light, background, abyss lights).</summary>
        private void SetRed(float k)
        {
            k = Mathf.Clamp01(k);
            RenderSettings.ambientLight = Color.Lerp(ambient0, Color.Lerp(ambient0, bossAmbient, 0.7f) * (1f - darken * 0.5f), k);
            if (RenderSettings.fog) RenderSettings.fogColor = Color.Lerp(fog0, bossFog, k);
            var cam = Camera.main;
            if (cam != null) cam.backgroundColor = Color.Lerp(camBg0, bossFog * 0.7f, k);
            foreach (var (l, c) in abyssLights) if (l != null) l.color = Color.Lerp(c, bossGlow, k);
            // The painted abyss behind everything gets a red tint too.
            if (backdrop == null) { var bd = GameObject.Find("Abyss Backdrop"); if (bd != null) backdrop = bd.GetComponent<Renderer>(); }
            if (backdrop != null) backdrop.material.color = Color.Lerp(Color.white, new Color(1f, 0.4f, 0.45f), k);
        }

        private Renderer backdrop;

        private void OnDestroy()
        {
            if (Started && !Done) SetRed(0f); // leaving mid-fight (death): put the level's colours back
        }

        /// <summary>The nearest point with floor under it (the plaza has a hole in the middle).</summary>
        private static Vector3 FloorNear(Vector3 p)
        {
            for (float r = 0f; r <= 16f; r += 1f)
                for (int i = 0; i < (r == 0f ? 1 : 16); i++)
                {
                    float a = i * Mathf.PI * 2f / 16f;
                    Vector3 q = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r + Vector3.up * 2.5f;
                    if (Physics.Raycast(q, Vector3.down, out RaycastHit hit, 5f, ~0, QueryTriggerInteraction.Ignore)
                        && hit.collider.GetComponentInParent<HollowTower.Core.Health>() == null)
                        return hit.point;
                }
            return p;
        }

        private static void EndCutscene(Camera cam, Behaviour camRig, Vector3 pos, Quaternion rot, float fov, CinematicBars bars, PlayerController player)
        {
            if (cam != null) { cam.transform.SetPositionAndRotation(pos, rot); cam.fieldOfView = fov; }
            if (camRig != null) camRig.enabled = true;
            if (bars != null) bars.Hide();
            if (player != null) player.ControlEnabled = true;
        }

        private void OnDrawGizmos()
        {
            Vector3 c = arenaCenter != null ? arenaCenter.position : transform.position;
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.9f);
            const int seg = 64;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i * Mathf.PI * 2f / seg, a1 = (i + 1) * Mathf.PI * 2f / seg;
                Gizmos.DrawLine(c + Vector3.up * 0.1f + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * arenaRadius, c + Vector3.up * 0.1f + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * arenaRadius);
            }
            Gizmos.color = new Color(1f, 0.3f, 0.2f, 0.9f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 2.5f, 1.2f);
        }
    }
}
