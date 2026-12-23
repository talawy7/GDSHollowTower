// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: The Warden, the boss of the Hollow Tower (GDD: final floor). Idea by Tala:
// after the last wave he arrives, talks, then fights with attacks that keep you running.
//
// He floats (no NavMesh) and cycles through attacks. Every two attacks he switches element:
//   Fire      : slams leave burning ground, bolts in fans, the beam burns.
//   Ice       : bigger slams that slow you, rings of slow bolts, the beam slows you.
//   Lightning : fast strikes that follow you, quick bolts, the beam turns faster.
// Attacks:
//   Slams      red circles on the floor that explode after a moment (move out!).
//   Bolts      element bolts.
//   Beam       he goes to the middle and sweeps a beam around; stone pillars rise, hide behind them.
//   Rising Ink the floor floods with ink except a few glowing safe circles; stand in one.
// Phase 2 (half health): he roars, gets faster, uses two beams and more ink.
// 10 Dec: he uses every Star Circle of the level (Tala): beam and ink happen on the circle nearest her,
// random moves pick any circle. He also keeps moving while he talks (WardenAnimator.SetUnscaled).
// 10 Dec: he follows her anywhere (no leash) and teleports after her as soon as she gets far away.
// 10 Dec: he only floats, follows and teleports where there is floor under him (the plaza has a hole in the
// middle), and the beam / ink / roar use the nearest floor to the arena's middle.
// 9 Dec (v3, Tala: "make him follow and teleport after the player, make him so OP, add VFX"):
//   he follows you between attacks and teleports next to you when you run; more health, harder hits, faster;
//   his bolts and slams use the game's element effects, plus WardenVfx (magic circle, staff orb, shockwaves,
//   teleport trails).
// 9 Dec (v2): he teleports (Tala): between attacks, to the middle before the beam, away when you stand too
// close, and in phase 2 right next to you with a blast (a red circle shows where he will appear).
// Freeze and stun don't stop him (he is the boss); burn and shock still hurt him.
// 10 Dec: FloorPointNear() (public) gives a floor spot near a point, for the Soul Hearts (WardenHealthDrops).
// 13 Dec (Kerem, sound only - nothing else changed): hover loop, hurt, roar, slams, bolts, beam, pillars,
// teleport, ink and death play their sounds (lines marked "// sound").
// 14 Dec (Kerem, sound only): his voice lines (WardenVoice): a bark now and then on slams, beam, ink, teleport
// and hits, always on phase 2, his death and yours, and once when the witch is low (lines marked "// voice").
// 18 Dec (Tala, Hovl "Acid Laser" look): each beam gets WardenBeamFx (swirling flame body, core, twisting
//   ribbons, an orb with claw spikes at his staff), coloured by his element. The old glow line is hidden.
//   Aiming, hit checks and damage are unchanged.
// 18 Dec (Tala: "for the boss teleport animation make him take one step back"): Teleport() first glides him
//   one step backward (about 1.4 m, away from where his chest faces, with a small rise and dip) and he fades
//   out during the second half of that step. No floor behind him = no step. The vanish is ~0.1 s longer.
//   While he teleports, the follow/glide in Update leaves his position alone.

using System;
using System.Collections;
using System.Collections.Generic;
using HollowTower.Core;
using HollowTower.Player;
using HollowTower.Spells;
using UnityEngine;

namespace HollowTower.Enemies.Boss
{
    public enum WardenElement { Fire, Ice, Lightning }

    [RequireComponent(typeof(Health))]
    public class WardenBoss : MonoBehaviour
    {
        [Header("Health")]
        public float maxHealth = 3500f;

        [Header("Damage")]
        public float slamDamage = 24f;
        public float boltDamage = 12f;
        [Tooltip("Damage per second while the beam touches you.")]
        public float beamDps = 42f;
        [Tooltip("Damage per second while standing in the ink outside a safe circle.")]
        public float inkDps = 22f;
        [Tooltip("Damage per second on burning ground (Fire slams).")]
        public float burnDps = 12f;

        [Header("Movement")]
        public float moveSpeed = 6.5f;
        [Tooltip("He keeps about this far from you while following.")]
        public float followDistance = 3.5f;
        [Tooltip("If you get farther than this, he teleports next to you.")]
        public float teleportChaseDistance = 8f;

        [Header("Beam cover")]
        [Tooltip("Pillar that rises from the floor during the beam, to hide behind. Empty = a simple stone pillar.")]
        public GameObject coverPillarPrefab;

        [Header("Element effects (set by Make Warden Boss from the game's Fire/Ice/Lightning)")]
        [Tooltip("Index 0 Fire, 1 Ice, 2 Lightning.")]
        public GameObject[] boltVfx = new GameObject[3];
        public GameObject[] hitVfx = new GameObject[3];
        public GameObject[] castVfx = new GameObject[3];

        public Health Health { get; private set; }
        public WardenElement Element { get; private set; } = WardenElement.Fire;
        public bool PhaseTwo { get; private set; }
        public bool Fighting { get; private set; }
        public bool Defeated { get; private set; }

        public event Action<WardenElement> OnElementChanged;
        public event Action OnPhaseTwo;
        public event Action OnDefeated;

        public static Color ColorOf(WardenElement e) => e switch
        {
            WardenElement.Ice => new Color(0.45f, 0.85f, 1f),
            WardenElement.Lightning => new Color(0.78f, 0.6f, 1f),
            _ => new Color(1f, 0.35f, 0.08f),
        };

        public static string NameOf(WardenElement e) => e switch
        {
            WardenElement.Ice => "Ice",
            WardenElement.Lightning => "Lightning",
            _ => "Fire",
        };

        private Vector3 arenaCenter;
        private float arenaRadius = 12f, groundY;
        private Transform player;
        private Health playerHealth;
        private PlayerController playerController;
        private WardenAnimator anim;
        private Vector3? moveTarget;
        private Vector3? faceOverride;
        private StatusEffects status;
        private bool following = true;
        private Vector3 middle; // the floor point nearest the arena's middle
        private readonly List<Vector3> circleCenters = new List<Vector3>();
        private readonly List<float> circleRadii = new List<float>();
        private Vector3 inkCenter; private float inkRadius;
        private Vector3 beamCenter; private float beamRadius = 8f;
        private WardenVfx vfx;
        private int attacksSinceSwitch;
        private readonly List<GameObject> hazards = new List<GameObject>();
        private float Tempo => PhaseTwo ? 0.6f : 0.85f; // faster than before; phase 2 even faster

        private void Awake()
        {
            Health = GetComponent<Health>();
            Health.SetTeam(Team.Enemy);
            Health.SetMax(maxHealth, refill: true);
            Health.Invulnerable = true; // until the talk is over
            anim = GetComponent<WardenAnimator>();
            Health.OnDied += _ => Die();
            Health.OnDamaged += (a, s) => { if (anim != null) anim.Hit(); };
            Health.OnDamaged += (a, s) => { if (!Health.IsDead) HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Warden_Hurt", 0.6f, 0.06f, 1.5f); }; // sound
            Health.OnDamaged += (a, s) => { if (Fighting && !Health.IsDead) HollowTower.Audio.WardenVoice.Fight("VO_Warden_Hurt", 0.15f); }; // voice
        }

        /// <summary>Called by the WardenEncounter when he arrives.</summary>
        public void Init(Vector3 center, float radius)
        {
            arenaCenter = center;
            arenaRadius = Mathf.Max(5f, radius);
            groundY = SpellVisuals.GroundBelow(new Vector3(center.x, center.y + 2f, center.z)).y;
            if (Mathf.Abs(groundY - center.y) > 1.5f) groundY = transform.position.y; // middle over the void: use where he landed
            middle = NearestFloor(arenaCenter);
            FindCircles();
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc != null)
            {
                playerController = pc;
                player = pc.transform;
                playerHealth = pc.GetComponent<Health>();
            }
            vfx = GetComponent<WardenVfx>();
            if (vfx == null)
            {
                vfx = gameObject.AddComponent<WardenVfx>();
                Transform eye = null;
                foreach (var t in GetComponentsInChildren<Transform>()) if (t.name.ToLowerInvariant().Contains("eyestaff")) eye = t;
                vfx.Init(eye);
            }
            SetElement(WardenElement.Fire, announce: false);
            HollowTower.Audio.Sound.Loop("SFX_Warden_Float_Loop", transform, 25f, 0.35f); // sound
            if (playerHealth != null) playerHealth.OnDied += _ => { if (this != null && Fighting) HollowTower.Audio.WardenVoice.Say("VO_Warden_PlayerDeath", 0.8f); }; // voice
        }

        public void BeginFight()
        {
            if (Fighting || Defeated) return;
            Fighting = true;
            Health.Invulnerable = false;
            StartCoroutine(Brain());
        }

        // ---------- every frame ----------

        private void Update()
        {
            if (Defeated) return;

            if (status == null) status = GetComponent<StatusEffects>();
            var st = status;
            if (st != null && (st.IsFrozen || st.IsStunned)) st.BreakFreeze(); // the boss shrugs it off

            // Glide toward the move target, always on the arena floor.
            Vector3 p = transform.position;
            if (teleporting) { } // 18 Dec: Teleport() moves him itself (the step back)
            else if (moveTarget.HasValue)
            {
                Vector3 t = moveTarget.Value; t.y = groundY;
                Vector3 next = Vector3.MoveTowards(p, t, moveSpeed / Tempo * Time.deltaTime);
                if (HasFloor(next)) p = next; else moveTarget = null;
                if ((p - t).sqrMagnitude < 0.01f) moveTarget = null;
            }
            else if (Fighting && following && player != null && faceOverride == null)
            {
                // Follow the witch, keeping a little distance.
                Vector3 toMe = Flat(p - player.position);
                if (toMe.sqrMagnitude < 0.01f) toMe = transform.forward;
                Vector3 want = ClampToArena(player.position + toMe.normalized * followDistance);
                want.y = groundY;
                float far = Mathf.Clamp01((Flat(player.position - p).magnitude - followDistance) / 6f);
                Vector3 next = Vector3.MoveTowards(p, want, moveSpeed * (1f + far) / Tempo * Time.deltaTime);
                if (HasFloor(next)) p = next; // never drift out over the void
                else if (Flat(player.position - p).magnitude > followDistance + 3f) StartCoroutine(BlinkToPlayer());
            }
            p.y = groundY;
            transform.position = p;

            // Face the player (or the beam).
            Vector3 look = faceOverride ?? (player != null ? player.position - transform.position : transform.forward);
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(look), 200f * Time.deltaTime);

            if (Fighting && !PhaseTwo && Health.Current <= Health.Max * 0.5f) PhaseTwo = true;
            if (Fighting) HollowTower.Audio.WardenVoice.WatchPlayer(playerHealth); // voice

            // She ran far away? Teleport after her right away, even in the middle of an attack.
            if (Fighting && following && player != null && playerHealth != null && !playerHealth.IsDead
                && Flat(player.position - transform.position).magnitude > teleportChaseDistance + 2f)
                StartCoroutine(BlinkToPlayer());
        }

        // ---------- the fight ----------

        private IEnumerator Brain()
        {
            yield return new WaitForSeconds(0.6f);
            bool announcedPhase2 = false;
            int step = 0;
            // Phase 1 order; phase 2 picks with more beams and ink.
            string[] p1 = { "Slam", "Bolts", "Slam", "Beam", "Bolts", "Slam", "Ink" };
            string[] p2 = { "Slam", "Ink", "Bolts", "Beam", "Slam", "Bolts", "Ink", "Beam" };

            while (Fighting)
            {
                if (playerHealth == null || playerHealth.IsDead) { yield return new WaitForSeconds(0.5f); continue; }

                if (PhaseTwo && !announcedPhase2)
                {
                    announcedPhase2 = true;
                    yield return Roar();
                    step = 0;
                }

                // Ran away? He teleports right after you.
                if (player != null && Flat(player.position - transform.position).magnitude > teleportChaseDistance)
                    yield return Teleport(BesidePlayer(4.5f), blast: PhaseTwo);

                // Too close for too long? He blinks away.
                if (player != null && Flat(player.position - transform.position).magnitude < 3.5f)
                    yield return Teleport(FarFromPlayer(), blast: false);

                string attack = PhaseTwo ? p2[step % p2.Length] : p1[step % p1.Length];
                step++;
                switch (attack)
                {
                    case "Slam": yield return Slams(); break;
                    case "Bolts": yield return Bolts(); break;
                    case "Beam": yield return Beam(); break;
                    case "Ink": yield return RisingInk(); break;
                }
                if (!Fighting) yield break;

                // Every two attacks: a new element.
                attacksSinceSwitch++;
                if (attacksSinceSwitch >= 2)
                {
                    attacksSinceSwitch = 0;
                    if (anim != null) anim.BigCast();
                    SetElement((WardenElement)(((int)Element + 1) % 3), announce: true);
                    yield return new WaitForSeconds(0.6f * Tempo);
                }

                // Between attacks: teleport (more often in phase 2) or drift somewhere new.
                float roll = UnityEngine.Random.value;
                if (PhaseTwo && roll < 0.3f)
                    yield return Teleport(PlayerPos(), blast: true); // he lands on you: get out of the red circle
                else if (roll < (PhaseTwo ? 0.7f : 0.5f))
                    yield return Teleport(roll < 0.35f ? BesidePlayer(4f) : RandomArenaPoint(0.35f, 0.8f), blast: false);
                else
                {
                    // Chase: he keeps closing in on her (Update moves him) before the next attack.
                    moveTarget = null;
                    yield return new WaitForSeconds(UnityEngine.Random.Range(0.6f, 1f) * Tempo);
                }
            }
        }

        private IEnumerator Roar()
        {
            Health.Invulnerable = true;
            if (anim != null) anim.Stagger();
            yield return new WaitForSeconds(1.2f);
            yield return Teleport(middle, blast: false);
            Health.Invulnerable = true;
            if (anim != null) { anim.BigCast(); anim.Channel(2.2f); }
            HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Warden_Roar", 1f, 0f, 1f); // sound
            HollowTower.Audio.WardenVoice.Say("VO_Warden_Phase2", 2f); // voice (after the roar)
            Color c = ColorOf(Element);
            for (int i = 0; i < 4; i++)
            {
                SpellFX.Shake(0.25f);
                SpellFX.Sparks(transform.position + Vector3.up * 3f, c, 40, 9f, 0.25f, 0.8f);
                SpellVisuals.Ring(Ground(transform.position), c, 3f + i * 2.5f);
                yield return new WaitForSeconds(0.45f);
            }
            SpellFX.Flash(transform.position + Vector3.up * 3f, c, 12f, 25f, 0.8f);
            // Shockwave pushes the witch away a little and hurts if very close.
            if (player != null && playerHealth != null && Flat(player.position - transform.position).magnitude < 4f)
                playerHealth.TakeDamage(slamDamage * 0.5f, gameObject);
            Health.Invulnerable = false;
            OnPhaseTwo?.Invoke();
            yield return new WaitForSeconds(0.5f);
        }

        // ---------- Slams ----------

        private IEnumerator Slams()
        {
            if (anim != null) anim.RaiseArms(1.2f * Tempo);
            HollowTower.Audio.WardenVoice.Fight(Element == WardenElement.Fire ? "VO_Warden_Attack_01" : Element == WardenElement.Ice ? "VO_Warden_Attack_02" : "VO_Warden_Attack_03", 0.5f); // voice
            Color c = ColorOf(Element);
            switch (Element)
            {
                case WardenElement.Fire:
                {
                    // Several circles around the witch at once; each leaves burning ground.
                    int n = PhaseTwo ? 6 : 4;
                    float windup = 1.15f * Tempo, r = 2.6f;
                    var spots = new List<Vector3>();
                    for (int i = 0; i < n; i++)
                        spots.Add(ClampToArena(PlayerPos() + (i == 0 ? Vector3.zero : Flat(UnityEngine.Random.insideUnitSphere) * 5f)));
                    foreach (var s in spots) AttackTelegraph.Show(s, r, windup, transform);
                    yield return new WaitForSeconds(windup);
                    if (anim != null) anim.Slam();
                    HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Warden_Slam_Fire", 0.9f, 0.05f, 0.2f); // sound
                    foreach (var s in spots) { Explode(s, r, c); hazards.Add(BurningGround(s, r * 0.85f, PhaseTwo ? 5f : 4f)); }
                    break;
                }
                case WardenElement.Ice:
                {
                    // Fewer, bigger circles; getting hit also slows you.
                    int n = PhaseTwo ? 4 : 3;
                    float windup = 1.3f * Tempo, r = 3.4f;
                    var spots = new List<Vector3>();
                    for (int i = 0; i < n; i++)
                        spots.Add(ClampToArena(PlayerPos() + (i == 0 ? Vector3.zero : Flat(UnityEngine.Random.insideUnitSphere) * 6f)));
                    foreach (var s in spots) AttackTelegraph.Show(s, r, windup, transform);
                    yield return new WaitForSeconds(windup);
                    if (anim != null) anim.Slam();
                    HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Warden_Slam_Ice", 0.9f, 0.05f, 0.2f); // sound
                    foreach (var s in spots)
                    {
                        bool hit = Explode(s, r, c);
                        SpellFX.Shards(Ground(s) + Vector3.up * 0.3f, c, 10, 7f, 0.5f);
                        if (hit && playerController != null) playerController.Slow(0.5f, 2.5f);
                    }
                    break;
                }
                default:
                {
                    // Lightning: quick strikes one after another, each aimed where you are now.
                    int n = PhaseTwo ? 7 : 5;
                    float windup = 0.65f * Tempo, r = 2f;
                    for (int i = 0; i < n && Fighting; i++)
                    {
                        Vector3 s = ClampToArena(PlayerPos() + Flat(PlayerVelocityGuess()) * 0.35f);
                        AttackTelegraph.Show(s, r, windup, transform);
                        StartCoroutine(DelayedStrike(s, r, windup, c));
                        yield return new WaitForSeconds(0.38f * Tempo);
                    }
                    yield return new WaitForSeconds(windup);
                    if (anim != null) anim.Slam();
                    break;
                }
            }
            yield return new WaitForSeconds(0.5f * Tempo);
        }

        private IEnumerator DelayedStrike(Vector3 at, float r, float delay, Color c)
        {
            yield return new WaitForSeconds(delay);
            if (!Fighting) yield break;
            Vector3 g = Ground(at);
            SpellVisuals.ChainArc(g + Vector3.up * 12f, g, c);
            SpellVisuals.ChainArc(g + Vector3.up * 12f + UnityEngine.Random.insideUnitSphere, g, Color.white);
            HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Warden_Slam_Lightning", 0.8f, 0.08f, 0.15f); // sound
            Explode(at, r, c);
        }

        /// <summary>Explosion on the floor. Returns true if it hit the witch.</summary>
        private bool Explode(Vector3 at, float r, Color c)
        {
            Vector3 g = Ground(at);
            SpellVisuals.Ring(g, c, r);
            WardenVfx.Shockwave(g, c, r * 1.25f);
            var hv = hitVfx != null && hitVfx.Length > (int)Element ? hitVfx[(int)Element] : null;
            if (hv != null) SpellVfx.Spawn(hv, g + Vector3.up * 0.4f, Quaternion.identity, 2.2f);
            SpellFX.Sparks(g + Vector3.up * 0.3f, c, 26, 8f, 0.22f, 0.6f, 0.6f);
            SpellFX.Flash(g, c, 6f, r * 3f, 0.35f);
            SpellFX.Shake(0.12f);
            if (player == null || playerHealth == null) return false;
            if (Flat(player.position - g).magnitude > r) return false;
            if (playerHealth.Invulnerable || playerHealth.IsDead) return false;
            playerHealth.TakeDamage(slamDamage, gameObject);
            return true;
        }

        private GameObject BurningGround(Vector3 at, float r, float seconds)
        {
            var go = new GameObject("Warden Burning Ground");
            go.transform.position = Ground(at);
            var z = go.AddComponent<WardenHazardZone>();
            z.Init(this, r, seconds, burnDps, new Color(1f, 0.3f, 0.05f), WardenHazardZone.Kind.Burn);
            return go;
        }

        // ---------- Bolts ----------

        private IEnumerator Bolts()
        {
            if (anim != null) anim.Cast(0.5f * Tempo);
            var cv = castVfx != null && castVfx.Length > (int)Element ? castVfx[(int)Element] : null;
            if (cv != null) SpellVfx.Spawn(cv, transform.position + Vector3.up * 3f + transform.forward * 1.5f, transform.rotation, 2f);
            yield return new WaitForSeconds(0.45f * Tempo);
            Color c = ColorOf(Element);
            switch (Element)
            {
                case WardenElement.Fire:
                    // Three fans of five aimed at the witch.
                    for (int v = 0; v < 3 && Fighting; v++)
                    {
                        Vector3 dir = Flat(PlayerPos() - transform.position);
                        for (int i = -2; i <= 2; i++) Bolt(Quaternion.Euler(0f, i * 12f, 0f) * dir, 11f, c);
                        if (anim != null) anim.Cast(0.3f);
                        yield return new WaitForSeconds(0.55f * Tempo);
                    }
                    break;
                case WardenElement.Ice:
                    // Slow rings of bolts all around him; walk through the gaps.
                    for (int v = 0; v < (PhaseTwo ? 3 : 2) && Fighting; v++)
                    {
                        float offset = v * 15f;
                        for (int i = 0; i < 16; i++) Bolt(Quaternion.Euler(0f, offset + i * 22.5f, 0f) * Vector3.forward, 6.5f, c);
                        if (anim != null) anim.Cast(0.3f);
                        yield return new WaitForSeconds(0.9f * Tempo);
                    }
                    break;
                default:
                    // Lightning: a quick stream of fast bolts that track you.
                    for (int i = 0; i < (PhaseTwo ? 12 : 9) && Fighting; i++)
                    {
                        Vector3 dir = Flat(PlayerPos() - transform.position);
                        Bolt(Quaternion.Euler(0f, UnityEngine.Random.Range(-6f, 6f), 0f) * dir, 17f, c);
                        yield return new WaitForSeconds(0.16f * Tempo);
                    }
                    break;
            }
            yield return new WaitForSeconds(0.4f * Tempo);
        }

        private void Bolt(Vector3 dir, float speed, Color c)
        {
            Vector3 origin = transform.position + Vector3.up * 1.1f + Flat(dir).normalized * 1.6f;
            int e = (int)Element;
            var v = boltVfx != null && boltVfx.Length > e ? boltVfx[e] : null;
            var h = hitVfx != null && hitVfx.Length > e ? hitVfx[e] : null;
            EnemyProjectile.Spawn(origin, dir, speed, 0.35f, boltDamage, c, gameObject, v, h, 1.5f);
            HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Warden_Bolt_Cast", 0.6f, 0.08f, 0.12f); // sound (a fan of bolts = one sound)
        }

        // ---------- Beam ----------

        private IEnumerator Beam()
        {
            // Teleport to the middle of the circle she is on while stone pillars rise there for cover.
            int ci = CircleNearest(PlayerPos());
            beamCenter = NearestFloor(circleCenters[ci]); beamRadius = circleRadii[ci];
            var pillars = RaisePillars(PhaseTwo ? 3 : 4);
            yield return Teleport(beamCenter, blast: false);
            if (anim != null) anim.Channel(6.5f * Tempo + 1.2f);

            Color c = ColorOf(Element);
            int beams = PhaseTwo ? 2 : 1;
            float startAngle = Mathf.Atan2(Flat(PlayerPos() - transform.position).x, Flat(PlayerPos() - transform.position).z) * Mathf.Rad2Deg + 70f;
            float sweep = (Element == WardenElement.Lightning ? 420f : 300f) * (PhaseTwo ? 1.15f : 1f);
            float duration = 5.5f * Tempo;
            float dir = UnityEngine.Random.value < 0.5f ? 1f : -1f;

            // Warning lines first.
            var lines = new List<LineRenderer>();
            var glows = new List<LineRenderer>();
            following = false;
            for (int b = 0; b < beams; b++)
            {
                var go = new GameObject("Warden Beam");
                hazards.Add(go);
                lines.Add(SpellVisuals.CreateLine(go, c, 0.08f));
                lines[b].positionCount = 2;
                go.AddComponent<WardenBeamFx>().Init(lines[b], c); // 18 Dec: Hovl "Acid Laser" style look
                var glowGo = new GameObject("Beam Glow");
                glowGo.transform.SetParent(go.transform, false);
                var glow = glowGo.AddComponent<LineRenderer>();
                glow.sharedMaterial = SpellFX.Additive();
                glow.startColor = glow.endColor = new Color(c.r, c.g, c.b, 0.6f);
                glow.positionCount = 2; glow.useWorldSpace = true;
                glow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                glow.enabled = false; // 18 Dec: WardenBeamFx draws the glow now
                glows.Add(glow);
            }
            float warn = 1.1f * Tempo;
            HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Warden_Beam_Charge", 0.85f, 0f, 0.5f); // sound
            HollowTower.Audio.WardenVoice.Fight("VO_Warden_Beam", 0.7f); // voice
            for (float t = 0f; t < warn && Fighting; t += Time.deltaTime)
            {
                for (int b = 0; b < beams; b++) DrawBeam(lines[b], startAngle + b * 180f, 0.06f + 0.05f * Mathf.PingPong(t * 6f, 1f), out _);
                yield return null;
            }

            // The sweep.
            var beamSound = HollowTower.Audio.Sound.Loop("SFX_Warden_Beam_Loop", transform, 30f, 0.6f); // sound
            for (float t = 0f; t < duration && Fighting; t += Time.deltaTime)
            {
                float a = startAngle + dir * sweep * (t / duration);
                faceOverride = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                for (int b = 0; b < beams; b++)
                {
                    DrawBeam(lines[b], a + b * 180f, 0.9f + 0.15f * Mathf.Sin(t * 30f), out bool hitsPlayer);
                    if (b < glows.Count && glows[b] != null)
                    {
                        glows[b].SetPosition(0, lines[b].GetPosition(0));
                        glows[b].SetPosition(1, lines[b].GetPosition(1));
                        glows[b].widthMultiplier = 2.6f + 0.4f * Mathf.Sin(t * 22f);
                        if (UnityEngine.Random.value < 0.5f) SpellFX.Sparks(lines[b].GetPosition(1), c, 5, 6f, 0.2f, 0.35f);
                    }
                    if (hitsPlayer && playerHealth != null && !playerHealth.Invulnerable)
                    {
                        playerHealth.TakeDamage(beamDps * Time.deltaTime, gameObject);
                        if (Element == WardenElement.Ice && playerController != null) playerController.Slow(0.45f, 1.2f);
                        if (Element == WardenElement.Fire) playerHealth.TakeDamage(burnDps * 0.5f * Time.deltaTime, gameObject);
                    }
                }
                if (UnityEngine.Random.value < 0.3f) SpellFX.Sparks(transform.position + Vector3.up * 1.2f, c, 4, 5f, 0.18f, 0.4f);
                yield return null;
            }
            faceOverride = null;
            following = true;
            if (beamSound != null) Destroy(beamSound.gameObject); // sound
            foreach (var l in lines) if (l != null) Destroy(l.gameObject);
            foreach (var p in pillars) if (p != null) StartCoroutine(SinkPillar(p));
            yield return new WaitForSeconds(0.6f * Tempo);
        }

        private void DrawBeam(LineRenderer lr, float angle, float width, out bool hitsPlayer)
        {
            hitsPlayer = false;
            if (lr == null) return;
            Vector3 d = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
            Vector3 o = transform.position + Vector3.up * 1.2f + d * 1.2f;
            float len = Mathf.Max(beamRadius, arenaRadius) * 2.2f;
            // Stops at the first wall or pillar; the witch is only hit if she is in front of it.
            var hits = Physics.SphereCastAll(o, 0.45f, d, len, ~0, QueryTriggerInteraction.Ignore);
            float block = len, playerDist = float.MaxValue;
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (HollowTower.Run.PlayerOnlyWall.ShotsPassThrough(h.collider)) continue;
                var hp = h.collider.GetComponentInParent<Health>();
                if (hp != null)
                {
                    if (hp == playerHealth) playerDist = Mathf.Min(playerDist, h.distance);
                    continue;
                }
                if (h.distance < block && h.distance > 0f) block = h.distance;
            }
            hitsPlayer = playerDist < block;
            lr.widthMultiplier = width;
            lr.SetPosition(0, o);
            lr.SetPosition(1, o + d * block);
        }

        private List<GameObject> RaisePillars(int count)
        {
            var list = new List<GameObject>();
            for (int i = 0; i < count; i++)
            {
                float a = (i / (float)count) * 360f + UnityEngine.Random.Range(-20f, 20f);
                Vector3 pos = beamCenter + Quaternion.Euler(0f, a, 0f) * Vector3.forward * beamRadius * UnityEngine.Random.Range(0.5f, 0.7f);
                if (!HasFloor(pos)) pos = NearestFloor(pos);
                pos = Ground(pos);
                GameObject p;
                if (coverPillarPrefab != null) p = Instantiate(coverPillarPrefab, pos, Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f));
                else
                {
                    p = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    p.transform.position = pos;
                    p.transform.localScale = new Vector3(1.4f, 2.2f, 1.4f);
                    p.GetComponent<Renderer>().sharedMaterial = SpellVisuals.UnlitMaterial(new Color(0.22f, 0.2f, 0.25f));
                }
                p.name = "Warden Cover Pillar";
                if (p.GetComponentInChildren<Collider>() == null)
                {
                    var b = p.AddComponent<BoxCollider>();
                    var rb = Bounds(p);
                    b.center = p.transform.InverseTransformPoint(rb.center);
                    b.size = new Vector3(rb.size.x / Mathf.Max(0.01f, p.transform.lossyScale.x), rb.size.y / Mathf.Max(0.01f, p.transform.lossyScale.y), rb.size.z / Mathf.Max(0.01f, p.transform.lossyScale.z));
                }
                hazards.Add(p);
                list.Add(p);
                StartCoroutine(RisePillar(p));
            }
            return list;
        }

        private IEnumerator RisePillar(GameObject p)
        {
            float h = Mathf.Max(2f, Bounds(p).size.y);
            Vector3 top = p.transform.position;
            Vector3 low = top - Vector3.up * h;
            HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Warden_Pillar_Rise", 0.8f, 0.06f, 0.4f); // sound (several pillars = one sound)
            SpellFX.Sparks(top + Vector3.up * 0.2f, new Color(0.6f, 0.55f, 0.5f), 20, 4f, 0.25f, 0.7f, 1f, false);
            SpellFX.Shake(0.08f);
            for (float t = 0f; t < 1f && p != null; t += Time.deltaTime / 0.8f)
            {
                p.transform.position = Vector3.Lerp(low, top, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            if (p != null) p.transform.position = top;
        }

        private IEnumerator SinkPillar(GameObject p)
        {
            float h = Mathf.Max(2f, Bounds(p).size.y);
            Vector3 top = p.transform.position;
            for (float t = 0f; t < 1f && p != null; t += Time.deltaTime / 0.9f)
            {
                p.transform.position = top - Vector3.up * h * Mathf.SmoothStep(0f, 1f, t);
                yield return null;
            }
            if (p != null) { hazards.Remove(p); Destroy(p); }
        }

        // ---------- Teleport ----------

        private IEnumerator Teleport(Vector3 dest, bool blast)
        {
            Color c = ColorOf(Element);
            dest = NearestFloor(ClampToArena(dest));
            Vector3 g = Ground(dest);
            teleporting = true;
            float vanishTime = 0.48f * Tempo, appearTime = 0.3f; // 18 Dec: a bit longer for the step back
            if (blast) AttackTelegraph.Show(g, 2.6f, vanishTime + 0.45f, transform);
            else SpellVisuals.Ring(g, c, 1.5f);

            Health.Invulnerable = true;
            var cols = GetComponents<Collider>();
            foreach (var col in cols) col.enabled = false;
            Vector3 from = transform.position;
            SpellFX.Sparks(from + Vector3.up * 2.5f, c, 40, 7f, 0.25f, 0.7f);
            HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Warden_Teleport", 0.8f, 0.05f, 0.2f); // sound
            if (Fighting) HollowTower.Audio.WardenVoice.Fight("VO_Warden_Teleport", blast ? 0.6f : 0.15f); // voice
            // 18 Dec: one step back, fading out during the second half of it
            Vector3 back = -(anim != null ? anim.VisualForward : transform.forward); back.y = 0f;
            back = back.sqrMagnitude > 0.001f ? back.normalized : -transform.forward;
            Vector3 stepTo = from + back * 1.4f;
            if (!HasFloor(stepTo)) stepTo = from; // nothing to step onto
            for (float t = 0f; t < 1f; t += Time.deltaTime / vanishTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.75f));
                transform.position = Vector3.Lerp(from, stepTo, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.18f);
                float v = Mathf.Clamp01((t - 0.4f) / 0.6f);
                if (anim != null) anim.SetVanish(v);
                if (vfx != null) vfx.SetHidden(v);
                yield return null;
            }
            transform.position = stepTo;
            if (anim != null) anim.SetVanish(1f);
            from = stepTo;
            SpellFX.Flash(from + Vector3.up * 2.5f, c, 8f, 12f, 0.35f);
            moveTarget = null;
            transform.position = new Vector3(dest.x, groundY, dest.z);
            WardenVfx.TeleportTrail(from, transform.position, c);
            WardenVfx.Shockwave(Ground(transform.position), c, 3.5f);
            if (blast) yield return new WaitForSeconds(0.45f);

            SpellFX.Flash(transform.position + Vector3.up * 2.5f, c, 10f, 14f, 0.4f);
            SpellFX.Sparks(transform.position + Vector3.up * 2.5f, c, 50, 8f, 0.25f, 0.7f);
            if (blast) Explode(transform.position, 2.6f, c);
            for (float t = 0f; t < 1f; t += Time.deltaTime / appearTime)
            {
                if (anim != null) anim.SetVanish(1f - t);
                if (vfx != null) vfx.SetHidden(1f - t);
                yield return null;
            }
            if (anim != null) anim.SetVanish(0f);
            if (vfx != null) vfx.SetHidden(0f);
            foreach (var col in cols) if (col != null) col.enabled = !Defeated;
            if (!Defeated) Health.Invulnerable = false;
            teleporting = false;
        }

        private bool teleporting, blinkQueued;
        private IEnumerator BlinkToPlayer()
        {
            if (teleporting || blinkQueued || !Fighting) yield break;
            blinkQueued = true;
            yield return Teleport(BesidePlayer(4.5f), blast: false);
            blinkQueued = false;
        }

        private Vector3 FarFromPlayer()
        {
            Vector3 best = RandomArenaPoint(0.4f, 0.85f);
            float bestD = 0f;
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = RandomArenaPoint(0.4f, 0.85f);
                float d = Flat(p - PlayerPos()).magnitude;
                if (d > bestD) { bestD = d; best = p; }
            }
            return best;
        }

        // ---------- Rising Ink ----------

        private IEnumerator RisingInk()
        {
            following = false;
            int ci = CircleNearest(PlayerPos());
            inkCenter = circleCenters[ci]; inkRadius = circleRadii[ci] + 1f;
            moveTarget = NearestFloor(inkCenter);
            if (anim != null) anim.Channel(2.5f * Tempo);
            int safeCount = PhaseTwo ? 2 : 3;
            var spots = new List<Vector3>();
            for (int i = 0; i < safeCount; i++)
            {
                Vector3 s = Vector3.zero;
                for (int tries = 0; tries < 12; tries++)
                {
                    s = PointInCircle(ci, 0.3f, 0.7f);
                    bool far = true;
                    foreach (var o in spots) if (Flat(o - s).magnitude < 4f) far = false;
                    if (far) break;
                }
                spots.Add(s);
            }
            var go = new GameObject("Warden Rising Ink");
            go.transform.position = new Vector3(inkCenter.x, groundY, inkCenter.z);
            hazards.Add(go);
            var ink = go.AddComponent<WardenInkFlood>();
            HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Warden_Ink_Rise", 0.8f, 0.04f, 0.5f); // sound
            HollowTower.Audio.WardenVoice.Fight("VO_Warden_Ink", 0.7f); // voice
            ink.Init(this, inkRadius, spots, 2.2f, ColorOf(Element), warn: 2.8f * Tempo, flood: (PhaseTwo ? 5.5f : 4.5f));
            // He keeps attacking a little while the ink is up (phase 2 only).
            yield return new WaitForSeconds(2.8f * Tempo);
            if (PhaseTwo && Fighting) yield return Bolts();
            while (ink != null && !ink.Finished) yield return null;
            following = true;
        }

        /// <summary>Used by the ink: damage the witch if she is outside every safe circle.</summary>
        internal void InkTick(List<Vector3> safeSpots, float safeRadius, float dt)
        {
            if (player == null || playerHealth == null || playerHealth.IsDead || playerHealth.Invulnerable) return;
            if (Flat(player.position - inkCenter).magnitude > inkRadius + 0.5f) return; // off the flooded circle: safe
            foreach (var s in safeSpots) if (Flat(player.position - s).magnitude <= safeRadius) return;
            playerHealth.TakeDamage(inkDps * dt, gameObject);
        }

        /// <summary>Used by burning ground.</summary>
        internal void ZoneTick(Vector3 center, float radius, float dps, float dt)
        {
            if (player == null || playerHealth == null || playerHealth.IsDead || playerHealth.Invulnerable) return;
            if (Flat(player.position - center).magnitude > radius) return;
            playerHealth.TakeDamage(dps * dt, gameObject);
        }

        // ---------- element ----------

        private void SetElement(WardenElement e, bool announce)
        {
            Element = e;
            Color c = ColorOf(e);
            if (anim != null) anim.SetElementColor(c);
            if (vfx != null) vfx.SetColor(c);
            if (announce)
            {
                SpellFX.Flash(transform.position + Vector3.up * 3f, c, 8f, 14f, 0.6f);
                SpellFX.Sparks(transform.position + Vector3.up * 3f, c, 50, 7f, 0.25f, 0.9f);
                SpellVisuals.Ring(Ground(transform.position), c, 4f);
            }
            OnElementChanged?.Invoke(e);
        }

        // ---------- death ----------

        private void Die()
        {
            if (Defeated) return;
            Defeated = true;
            Fighting = false;
            StopAllCoroutines();
            foreach (var h in hazards) if (h != null) Destroy(h);
            hazards.Clear();
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
            if (anim != null) anim.Die();
            if (vfx != null) vfx.SetHidden(1f);
            Color col = ColorOf(Element);
            SpellFX.Flash(transform.position + Vector3.up * 3f, col, 16f, 30f, 1.5f);
            foreach (var loop in GetComponentsInChildren<HollowTower.Audio.LoopEmitter>()) Destroy(loop.gameObject); // sound: hover/beam stop
            HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Warden_Death", 0.7f, 0f, 1f); // sound (a bit quieter so his last words are heard)
            HollowTower.Audio.WardenVoice.Say("VO_Warden_Death_01", 0.3f); // voice
            SpellFX.Shake(0.6f);
            StartCoroutine(DeathBursts(col));
        }

        private IEnumerator DeathBursts(Color col)
        {
            for (int i = 0; i < 6; i++)
            {
                SpellFX.Sparks(transform.position + Vector3.up * UnityEngine.Random.Range(1f, 4f), Color.Lerp(col, Color.white, i / 6f), 40, 9f, 0.3f, 1f);
                SpellFX.Shake(0.15f);
                yield return new WaitForSeconds(0.35f);
            }
            OnDefeated?.Invoke();
            yield return new WaitForSeconds(2f);
            Destroy(gameObject);
        }

        // ---------- helpers ----------

        private Vector3 PlayerPos() => player != null ? player.position : arenaCenter;

        private Vector3 lastPlayerPos, playerVelocity;
        private Vector3 PlayerVelocityGuess() => playerVelocity;

        private void LateUpdate()
        {
            if (player == null) return;
            Vector3 v = (player.position - lastPlayerPos) / Mathf.Max(0.005f, Time.deltaTime);
            lastPlayerPos = player.position;
            playerVelocity = Vector3.Lerp(playerVelocity, Vector3.ClampMagnitude(Flat(v), 8f), 0.2f);
        }

        /// <summary>Every Star Circle floor near the arena at his height: the places he fights on.</summary>
        private void FindCircles()
        {
            circleCenters.Clear(); circleRadii.Clear();
            foreach (var r in FindObjectsByType<MeshRenderer>())
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                if (!(mf.sharedMesh.name.StartsWith("StarCircle") || r.name.StartsWith("StarCircle"))) continue;
                var b = r.bounds;
                if (Mathf.Abs(b.max.y - groundY) > 1.5f) continue;
                if (Flat(b.center - arenaCenter).magnitude > 80f) continue;
                circleCenters.Add(new Vector3(b.center.x, groundY, b.center.z));
                circleRadii.Add(Mathf.Max(3f, b.extents.x * 0.85f));
            }
            if (circleCenters.Count == 0) { circleCenters.Add(middle); circleRadii.Add(arenaRadius); }
        }

        private int CircleNearest(Vector3 p)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < circleCenters.Count; i++)
            {
                float d = Flat(circleCenters[i] - p).magnitude;
                if (d < bd) { bd = d; best = i; }
            }
            return best;
        }

        private Vector3 PointInCircle(int i, float min01, float max01)
        {
            for (int k = 0; k < 10; k++)
            {
                Vector2 d = UnityEngine.Random.insideUnitCircle.normalized * circleRadii[i] * UnityEngine.Random.Range(min01, max01);
                Vector3 p = new Vector3(circleCenters[i].x + d.x, groundY, circleCenters[i].z + d.y);
                if (HasFloor(p)) return p;
            }
            return NearestFloor(circleCenters[i]);
        }

        private Vector3 RandomArenaPoint(float min01, float max01)
        {
            if (circleCenters.Count == 0) return NearestFloor(arenaCenter);
            return PointInCircle(UnityEngine.Random.Range(0, circleCenters.Count), min01, max01);
        }

        private Vector3 BesidePlayer(float dist)
        {
            if (player == null) return middle;
            Vector3 side = Flat(transform.position - player.position);
            if (side.sqrMagnitude < 0.01f) side = -player.forward;
            for (int i = 0; i < 16; i++)
            {
                float spread = i < 8 ? 70f : 180f;
                Vector3 dir = Quaternion.Euler(0f, UnityEngine.Random.Range(-spread, spread), 0f) * side.normalized;
                Vector3 p = player.position + dir * dist * (i < 8 ? 1f : 0.6f);
                if (HasFloor(p)) return p;
            }
            return NearestFloor(player.position);
        }

        /// <summary>Is there walkable floor (not the abyss) under this point?</summary>
        private bool HasFloor(Vector3 p)
        {
            var o = new Vector3(p.x, groundY + 2f, p.z);
            foreach (var h in Physics.RaycastAll(o, Vector3.down, 3.5f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (h.collider.GetComponentInParent<Health>() != null) continue;
                if (h.collider.GetComponent<HollowTower.Run.PlayerOnlyWall>() != null) continue;
                return true;
            }
            return false;
        }

        /// <summary>10 Dec: a spot with floor under it, between min and max metres from 'around' (for the Soul Hearts).</summary>
        public Vector3 FloorPointNear(Vector3 around, float min, float max)
        {
            for (int i = 0; i < 30; i++)
            {
                Vector2 r = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(min, max);
                Vector3 p = new Vector3(around.x + r.x, groundY, around.z + r.y);
                if (HasFloor(p) && HasFloor(p + Vector3.right * 0.6f) && HasFloor(p - Vector3.right * 0.6f)) return p;
            }
            return RandomArenaPoint(0.3f, 0.8f);
        }

        /// <summary>The closest point with floor under it (searches rings outward).</summary>
        private Vector3 NearestFloor(Vector3 p)
        {
            p.y = groundY;
            if (HasFloor(p)) return p;
            for (float r = 1f; r <= 30f; r += 1f)
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI * 2f / 16f;
                    Vector3 q = p + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                    if (HasFloor(q)) return q;
                }
            return p;
        }

        /// <summary>10 Dec: no leash. He and his attacks follow her anywhere in the level (Tala: "he loses me").</summary>
        private float Reach => 500f;

        private Vector3 ClampToArena(Vector3 p)
        {
            Vector3 d = Flat(p - arenaCenter);
            if (d.magnitude > Reach) d = d.normalized * Reach;
            return new Vector3(arenaCenter.x + d.x, groundY, arenaCenter.z + d.z);
        }

        private Vector3 Ground(Vector3 p) => SpellVisuals.GroundBelow(new Vector3(p.x, groundY + 1.5f, p.z));

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        private static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one * 2f);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        private void OnDestroy()
        {
            foreach (var h in hazards) if (h != null) Destroy(h);
        }
    }
}
