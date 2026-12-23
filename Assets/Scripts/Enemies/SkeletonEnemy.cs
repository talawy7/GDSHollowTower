// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 10 Dec: The skeletons from the Skeleton Mega Pack (Tala's request: "each monster has special attacks
// and animations"). One script with six kinds. Each kind uses the pack's own animations (Animator states
// made by Hollow Tower > Make Skeleton Monsters) and has its own special attack, always with a warning:
//
//   Brute   (axe)          Leap Chop: jumps onto the red circle where you stood and chops down.
//   Warrior (sword+shield) Shield Charge: lowers his shield and runs straight at you, then kicks.
//                          A hit slows you for a moment.
//   Knight  (heavy)        Ground Slam: big circle around him. War Cry: nearby skeletons get faster.
//   Archer  (bow)          Keeps his distance and shoots arrows. Volley: five arrows in a fan.
//                          Too close? He swings the bow.
//   Mage    (staff)        Shoots purple bolts. Bone Rain: three circles around you burst a moment later.
//   King    (mini-boss)    Two-handed swings with a warning circle. Royal Sweep: spins with his sword
//                          around him. Raise the Dead: two Brutes climb out of purple circles.
//
// Frozen or stunned during a special cancels it, like the normal attacks. All numbers are on the prefab
// (special cooldown) or in its EnemyData (damage, speed, windup).
// 10 Dec (later): effects (SkeletonVfx, added on its own): spawn burst, glowing eyes, the weapon hand glows
// before a special, trails on leaps and charges, bone chips when hit, a soul wisp on death.
// The Mage's bolts use the Lightning spell's effect (magicBoltVfx, set by Make Skeleton Monsters); the Archer shoots
// the pack's arrow model (arrowVfx) with a short pale streak.
// 13 Dec (Kerem, sound only - nothing else changed): each special attack and each shot plays its sound
// (lines marked "// sound"). Alert, swing, hurt and death sounds are in EnemyAudio.
// 14 Dec (Tala): Perch(): an Archer or Mage spawned on high ground stays there, looks for you from above and shoots
//   down at your chest (it can see further from up there). IsRanged and Perched are read by WaveSpawner and SpellProjectile.
// 21 Dec (Tala: "on Floor 1 an archer on high ground can't hit the player when she is down"): any Archer / Mage
//   standing more than 1.5 m above you now acts like a perched one (Elevated): stays on the ledge, aims down at your
//   chest. Its line-of-sight check ignores the ledge edge right in front of it (first 1.5 m), and its shots start
//   a little further out and can't break on that edge (EnemyProjectile keepHeight). The arrow trail now comes from
//   HadesFeel (the archer's soul colour).

using System.Collections;
using System.Collections.Generic;
using HollowTower.Spells;
using UnityEngine;
using UnityEngine.AI;

namespace HollowTower.Enemies
{
    public enum SkeletonKind { Brute, Warrior, Knight, Archer, Mage, King }

    public class SkeletonEnemy : EnemyBase
    {
        [Header("Skeleton")]
        public SkeletonKind kind;
        [Tooltip("Seconds between special attacks.")]
        public float specialCooldown = 7f;
        [Tooltip("King: what Raise the Dead brings up (the Brute prefab).")]
        public GameObject minionPrefab;
        [Tooltip("Colour of magic (Mage bolts, Bone Rain, King's circles).")]
        public Color magicColor = new Color(0.6f, 0.3f, 1f);
        [Tooltip("Mage: effect for the magic bolt (Make Skeleton Monsters puts the Lightning spell's effect here).")]
        public GameObject magicBoltVfx;
        public GameObject magicBoltHitVfx;
        [Tooltip("Archer: the arrow model it shoots (ArrowVisual, made by Make Skeleton Monsters).")]
        public GameObject arrowVfx;

        private static readonly List<SkeletonEnemy> All = new List<SkeletonEnemy>();
        private static readonly Color ArrowColor = new Color(0.95f, 0.9f, 0.75f);
        private static readonly Color Gold = new Color(1f, 0.8f, 0.3f);

        private Animator animator;
        private SkeletonVfx vfx;
        private float specialLeft, cryLeft, empowerLeft;
        private bool doingSpecial, shootNext, kingSummonNext = true;
        private int combo;
        private readonly List<AttackTelegraph> telegraphs = new List<AttackTelegraph>();
        private readonly List<GameObject> minions = new List<GameObject>();
        private AttackTelegraph swingTelegraph;

        private bool Ranged => kind == SkeletonKind.Archer || kind == SkeletonKind.Mage;
        public bool IsRanged => Ranged;

        // 14 Dec: high ground
        private bool perched;
        public bool IsPerched => perched && health != null && !health.IsDead;
        public static IEnumerable<SkeletonEnemy> Perched { get { foreach (var s in All) if (s != null && s.IsPerched) yield return s; } }
        public void Perch() { if (Ranged) perched = true; }
        private Vector3 PlayerChest => player.position + Vector3.up * 1.1f;
        /// <summary>21 Dec: on a ledge (perched) or simply standing well above the player.</summary>
        private bool Elevated => perched || (player != null && transform.position.y - player.position.y > 1.5f);
        private bool BigSwing => kind == SkeletonKind.Knight || kind == SkeletonKind.King;
        private Vector3 SwingCenter => transform.position + transform.forward * (data.attackAreaRadius * 0.8f);

        protected override void Awake()
        {
            base.Awake();
            animator = GetComponentInChildren<Animator>();
            if (animator != null) { animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
            specialLeft = Random.Range(2.5f, specialCooldown);
            cryLeft = Random.Range(6f, 12f);
            vfx = GetComponent<SkeletonVfx>();
            if (vfx == null) vfx = gameObject.AddComponent<SkeletonVfx>();
            vfx.color = SkeletonVfx.ColorFor(kind);
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        protected override void Start()
        {
            base.Start();
            health.OnDamaged += (amount, source) =>
            {
                if (!doingSpecial && State != EnemyState.Attack && !health.IsDead) Play("Hit", 0.05f);
                if (!health.IsDead) vfx.Hit();
            };
            health.OnDied += killer => { Play("Death", 0.1f); vfx.Death(); };
        }

        protected override void Update()
        {
            base.Update();
            if (State == EnemyState.Dead) return;
            float dt = Time.deltaTime;
            if (!doingSpecial) specialLeft -= dt;
            cryLeft -= dt;
            if (empowerLeft > 0f)
            {
                empowerLeft -= dt;
                attackCooldownLeft -= dt * 0.5f;              // attacks come faster
                if (AgentReady) agent.speed *= 1.35f;          // and they run faster
            }
        }

        // ---------- moving ----------

        protected override void UpdateChase()
        {
            if (!PlayerAvailable) { SetState(EnemyState.Idle); return; }
            float d = DistanceToPlayer;

            if (specialLeft <= 0f && status.CanAct && TryStartSpecial(d)) return;
            if (kind == SkeletonKind.Knight && cryLeft <= 0f && TryWarCry()) return;

            if (!Ranged) { base.UpdateChase(); return; }

            if (Elevated) // 21 Dec: was perched only
            {
                // On the ledge: stay, turn to you, shoot when it can see you (further than on the floor).
                StopMoving();
                Vector3 flat = player.position - transform.position; flat.y = 0f;
                FaceDirection(flat);
                if (d <= data.preferredDistance + 10f && attackCooldownLeft <= 0f && CanSeePlayer())
                {
                    shootNext = true;
                    BeginAttack();
                }
                return;
            }

            // Archer / Mage: keep their distance, step back when you come close, hit you if you stick to them.
            Vector3 toPlayer = player.position - transform.position; toPlayer.y = 0f;
            if (d < 2f && attackCooldownLeft <= 0f) { shootNext = false; BeginAttack(); return; }
            if (d < data.retreatDistance)
            {
                Vector3 away = transform.position - toPlayer.normalized * 3f;
                if (NavMesh.SamplePosition(away, out NavMeshHit hit, 2f, NavMesh.AllAreas)) MoveTo(hit.position);
            }
            else if (d > data.preferredDistance + 1f || !CanSeePlayer()) MoveTo(player.position);
            else StopMoving();
            FaceDirection(toPlayer);

            if (d <= data.preferredDistance + 2f && attackCooldownLeft <= 0f && CanSeePlayer())
            {
                shootNext = true;
                BeginAttack();
            }
        }

        // ---------- normal attacks ----------

        protected override void OnAttackWindup()
        {
            combo++;
            if (Ranged && shootNext)
            {
                Play(kind == SkeletonKind.Archer ? "Attack" : (combo % 2 == 0 ? "Attack" : "Attack2"), 0.1f);
                return;
            }
            Play(Ranged ? "Melee" : (combo % 2 == 0 ? "Attack2" : "Attack"), 0.1f);
            if (BigSwing) swingTelegraph = AttackTelegraph.Show(SwingCenter, data.attackAreaRadius, data.attackWindup, transform);
        }

        protected override void UpdateAttack()
        {
            if (doingSpecial) return; // the special runs in its own coroutine
            base.UpdateAttack();
            if (swingTelegraph != null && State == EnemyState.Attack) swingTelegraph.MoveTo(SwingCenter);
        }

        protected override void PerformAttack()
        {
            HideSwing();
            if (Ranged && shootNext)
            {
                if (kind == SkeletonKind.Archer) { Play("Release", 0.05f); Shoot(0f, 1f); HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Skeleton_Archer_Shoot", 0.7f, 0.08f, 0.1f); } // sound
                else { ShootBolt(0f); HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Skeleton_Mage_Cast", 0.7f, 0.08f, 0.1f); } // sound
                return;
            }
            Vector3 center = BigSwing ? SwingCenter : transform.position + transform.forward * 0.7f;
            float r = BigSwing ? data.attackAreaRadius : data.attackRange;
            if (HitPlayer(center, r, 1f)) SpellFX.Sparks(player.position + Vector3.up, ArrowColor, 8, 4f, 0.08f, 0.3f);
        }

        protected override void OnAttackCancelled()
        {
            HideSwing();
            StopAllCoroutines();
            foreach (var t in telegraphs) if (t != null) t.Hide();
            telegraphs.Clear();
            if (doingSpecial) EndLeap();
            doingSpecial = false;
            if (vfx != null) { vfx.StopCharge(); vfx.Trail(false); }
        }

        private void HideSwing()
        {
            if (swingTelegraph != null) swingTelegraph.Hide();
            swingTelegraph = null;
        }

        // ---------- specials ----------

        private bool TryStartSpecial(float d)
        {
            IEnumerator routine = null;
            switch (kind)
            {
                case SkeletonKind.Brute:
                    if (d > 3.5f && d < 9f) routine = LeapChop();
                    break;
                case SkeletonKind.Warrior:
                    if (d > 3f && d < 10f) routine = ShieldCharge();
                    break;
                case SkeletonKind.Knight:
                    if (d < 3.5f) routine = GroundSlam(3.6f, 1.1f, 1.8f, "Special");
                    break;
                case SkeletonKind.Archer:
                    if (d > 4f && d < 16f && CanSeePlayer()) routine = Volley();
                    break;
                case SkeletonKind.Mage:
                    if (d < 16f) routine = BoneRain();
                    break;
                case SkeletonKind.King:
                    minions.RemoveAll(m => m == null);
                    if (kingSummonNext && minionPrefab != null && minions.Count < 3) routine = RaiseTheDead();
                    else if (d < 4.5f) routine = GroundSlam(4.2f, 1.0f, 2f, "Special");
                    kingSummonNext = !kingSummonNext;
                    break;
            }
            if (routine == null) return false;
            StartSpecial(routine);
            return true;
        }

        private void StartSpecial(IEnumerator routine)
        {
            doingSpecial = true;
            SetState(EnemyState.Attack);
            StopMoving();
            StartCoroutine(Run(routine));
        }

        private IEnumerator Run(IEnumerator routine)
        {
            yield return routine;
            doingSpecial = false;
            specialLeft = specialCooldown * Random.Range(0.85f, 1.2f);
            attackCooldownLeft = data.attackCooldown;
            SetState(EnemyState.Recover);
            stateTimer = data.attackRecovery + 0.3f;
        }

        // Brute: jump onto the spot where you were and chop.
        private IEnumerator LeapChop()
        {
            Vector3 target = player.position;
            if (NavMesh.SamplePosition(target, out NavMeshHit hit, 2f, NavMesh.AllAreas)) target = hit.position;
            FaceNow(target);
            Play("Special", 0.1f); // roar
            vfx.Charge(0.6f);
            telegraphs.Add(AttackTelegraph.Show(target, 2f, 1.15f, transform));
            yield return new WaitForSeconds(0.6f);

            Play("Attack", 0.05f);
            vfx.StopCharge();
            vfx.Trail(true);
            Vector3 from = transform.position;
            agent.enabled = false;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.55f)
            {
                Vector3 p = Vector3.Lerp(from, target, t);
                p.y += Mathf.Sin(t * Mathf.PI) * 2.5f;
                transform.position = p;
                yield return null;
            }
            transform.position = target;
            vfx.Trail(false);
            EndLeap();
            HideTelegraphs();
            HitPlayer(target, 2f, 1.6f);
            Dust(target, 2f, ArrowColor);
            SpellFX.Shake(0.25f);
            HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Skeleton_Brute_LeapChop", 0.9f, 0.05f, 0.1f); // sound
            yield return new WaitForSeconds(0.6f);
        }

        private void EndLeap()
        {
            if (agent != null && !agent.enabled && State != EnemyState.Dead && health != null && !health.IsDead)
            {
                agent.enabled = true;
                if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 3f, NavMesh.AllAreas)) agent.Warp(hit.position);
            }
        }

        // Warrior: shield up and run straight at you, then kick.
        private IEnumerator ShieldCharge()
        {
            FaceNow(player.position);
            Vector3 dir = player.position - transform.position; dir.y = 0f; dir.Normalize();
            const float length = 8f;
            for (int i = 1; i <= 4; i++)
                telegraphs.Add(AttackTelegraph.Show(transform.position + dir * (length * i / 4f), 1.1f, 0.75f, transform));
            Play("Special", 0.1f); // brace behind the shield
            vfx.Charge(0.75f);
            yield return new WaitForSeconds(0.75f);
            HideTelegraphs();

            Play("Charge", 0.05f);
            HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Skeleton_Warrior_ShieldCharge", 0.85f, 0.05f, 0.1f); // sound
            vfx.Trail(true);
            bool hitDone = false;
            for (float t = 0f; t < 0.5f; t += Time.deltaTime)
            {
                if (AgentReady) agent.Move(dir * (length / 0.5f) * Time.deltaTime);
                if (!hitDone && HitPlayer(transform.position + dir * 0.6f, 1.3f, 1.3f))
                {
                    hitDone = true;
                    var pc = player.GetComponent<HollowTower.Player.PlayerController>();
                    if (pc != null) pc.Slow(0.5f, 1.2f); // knocked off balance
                    SpellFX.Shake(0.2f);
                    break;
                }
                yield return null;
            }
            vfx.Trail(false);
            Play("Kick", 0.05f);
            yield return new WaitForSeconds(0.25f);
            if (!hitDone) HitPlayer(transform.position + transform.forward * 0.9f, 1.2f, 0.8f);
            yield return new WaitForSeconds(0.4f);
        }

        // Knight / King: a big circle around them, then a slam (or spin) that hits everything in it.
        private IEnumerator GroundSlam(float radius, float windup, float damage, string anim)
        {
            telegraphs.Add(AttackTelegraph.Show(transform.position, radius, windup, transform));
            vfx.Charge(windup);
            yield return new WaitForSeconds(windup * 0.45f);
            Play(anim, 0.1f);
            yield return new WaitForSeconds(windup * 0.55f);
            HideTelegraphs();
            HitPlayer(transform.position, radius, damage);
            Dust(transform.position, radius, kind == SkeletonKind.King ? Gold : ArrowColor);
            SpellFX.Shake(0.35f);
            HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Skeleton_Knight_GroundSlam", 0.9f, 0.05f, 0.1f); // sound
            yield return new WaitForSeconds(0.5f);
        }

        // Knight: war cry, nearby skeletons run and attack faster for a while.
        private bool TryWarCry()
        {
            cryLeft = 16f;
            int friends = 0;
            foreach (var s in All) if (s != this && s.State != EnemyState.Dead && FlatDistance(s.transform.position, transform.position) < 12f) friends++;
            if (friends == 0) return false;
            StartSpecial(WarCry());
            return true;
        }

        private IEnumerator WarCry()
        {
            Play("Buff", 0.1f);
            HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Skeleton_Knight_WarCry", 0.85f, 0.05f, 0.1f); // sound
            vfx.Charge(0.6f);
            yield return new WaitForSeconds(0.6f);
            SpellFX.Flash(transform.position + Vector3.up * 2f, Gold, 4f, 10f, 0.5f);
            foreach (var s in All)
            {
                if (s.State == EnemyState.Dead || FlatDistance(s.transform.position, transform.position) > 12f) continue;
                s.empowerLeft = 6f;
                SpellFX.Sparks(s.transform.position + Vector3.up * 1.2f, Gold, 14, 3f, 0.1f, 0.6f, -1f);
            }
            yield return new WaitForSeconds(0.6f);
        }

        // Archer: five arrows in a fan.
        private IEnumerator Volley()
        {
            FaceNow(player.position);
            Play("Attack", 0.1f); // draw
            vfx.Charge(0.9f);
            yield return new WaitForSeconds(0.9f);
            Play("Release", 0.05f);
            for (int i = -2; i <= 2; i++) Shoot(i * 12f, 0.8f);
            HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Skeleton_Archer_Volley", 0.8f, 0.05f, 0.1f); // sound
            yield return new WaitForSeconds(0.5f);
        }

        // Mage: three circles around you burst a moment later.
        private IEnumerator BoneRain()
        {
            Play("Channel", 0.15f);
            HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Skeleton_Mage_BoneRain", 0.8f, 0.05f, 0.1f); // sound
            vfx.Charge(1.3f);
            var spots = new List<Vector3> { player.position };
            for (int i = 0; i < 2; i++)
            {
                Vector2 r = Random.insideUnitCircle.normalized * Random.Range(1.8f, 3f);
                spots.Add(player.position + new Vector3(r.x, 0f, r.y));
            }
            foreach (var s in spots) telegraphs.Add(AttackTelegraph.Show(s, 1.6f, 1.3f, transform));
            SpellFX.Sparks(transform.position + Vector3.up * 2f, magicColor, 16, 2f, 0.1f, 0.8f, -0.5f);
            yield return new WaitForSeconds(0.9f);
            Play("Special", 0.1f);
            yield return new WaitForSeconds(0.4f);
            HideTelegraphs();
            bool hit = false;
            foreach (var s in spots)
            {
                if (!hit) hit = HitPlayer(s, 1.6f, 1.4f);
                SpellFX.Flash(s + Vector3.up * 0.5f, magicColor, 3f, 4f, 0.3f);
                SpellFX.Sparks(s + Vector3.up * 0.3f, magicColor, 20, 6f, 0.12f, 0.5f, 6f);
                SpellFX.Shards(s + Vector3.up * 0.3f, ArrowColor, 6, 5f, 0.12f);
            }
            SpellFX.Shake(0.2f);
            yield return new WaitForSeconds(0.4f);
        }

        // King: two Brutes climb out of purple circles beside him.
        private IEnumerator RaiseTheDead()
        {
            Play("Cast", 0.15f);
            HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_Skeleton_King_Summon", 0.9f, 0.05f, 0.1f); // sound
            vfx.Charge(1.4f);
            var spots = new List<Vector3>();
            for (int i = 0; i < 2; i++)
            {
                Vector3 p = transform.position + Quaternion.Euler(0f, i == 0 ? -60f : 60f, 0f) * transform.forward * 3f;
                if (NavMesh.SamplePosition(p, out NavMeshHit hit, 3f, NavMesh.AllAreas)) spots.Add(hit.position);
            }
            var marks = new List<AttackTelegraph>();
            foreach (var s in spots) { var m = AttackTelegraph.Show(s, 1.2f, 1.4f, transform); telegraphs.Add(m); marks.Add(m); }
            SpellFX.Sparks(transform.position + Vector3.up * 2.5f, magicColor, 24, 3f, 0.12f, 1f, -0.5f);
            yield return new WaitForSeconds(1.4f);
            HideTelegraphs();
            foreach (var s in spots)
            {
                var go = Instantiate(minionPrefab, s, transform.rotation);
                minions.Add(go);
                var e = go.GetComponent<EnemyBase>();
                if (e != null) e.Alert();
                SpellFX.Flash(s + Vector3.up, magicColor, 3f, 5f, 0.4f);
                SpellFX.Shards(s + Vector3.up * 0.2f, ArrowColor, 10, 4f, 0.14f);
            }
            yield return new WaitForSeconds(0.5f);
        }

        // ---------- helpers ----------

        private void Shoot(float angle, float damageScale)
        {
            if (player == null) return;
            Vector3 origin = transform.position + Vector3.up * 1.3f + transform.forward * (Elevated ? 1.1f : 0.6f);
            Vector3 target = player.position; target.y = origin.y;
            if (Elevated) target = PlayerChest; // shoot down at you
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * (target - origin);
            // 10 Dec: a real arrow model (not a glowing ball). 21 Dec: its trail is added by EnemyProjectile (HadesFeel).
            EnemyProjectile.Spawn(origin, dir, 16f, 0.15f, Damage * damageScale, ArrowColor, gameObject, arrowVfx, null, 1f, Elevated);
        }

        private void ShootBolt(float angle)
        {
            if (player == null) return;
            Vector3 origin = transform.position + Vector3.up * 1.4f + transform.forward * (Elevated ? 1.1f : 0.7f);
            Vector3 target = player.position; target.y = origin.y;
            if (Elevated) target = PlayerChest; // shoot down at you
            Vector3 dir = Quaternion.Euler(0f, angle, 0f) * (target - origin);
            var boltVfx = data.projectileVfx != null ? data.projectileVfx : magicBoltVfx;
            var boltHit = data.projectileHitVfx != null ? data.projectileHitVfx : magicBoltHitVfx;
            EnemyProjectile.Spawn(origin, dir, data.projectileSpeed, data.projectileRadius, Damage, magicColor, gameObject,
                                  boltVfx, boltHit, data.projectileVfx != null ? data.projectileVfxScale : 0.8f, Elevated);
            SpellFX.Flash(origin, magicColor, 2f, 3f, 0.15f);
        }

        private bool HitPlayer(Vector3 center, float radius, float damageScale)
        {
            if (playerHealth == null || playerHealth.IsDead || player == null) return false;
            if (FlatDistance(center, player.position) > radius) return false;
            if (Mathf.Abs(center.y - player.position.y) > 3f) return false;
            playerHealth.TakeDamage(Damage * damageScale, gameObject);
            return true;
        }

        private static void Dust(Vector3 at, float radius, Color c)
        {
            Vector3 g = SpellVisuals.GroundBelow(at + Vector3.up);
            HollowTower.Enemies.Boss.WardenVfx.Shockwave(g, c, radius, 0.4f);
            SpellFX.Sparks(g + Vector3.up * 0.2f, c, 18, 5f, 0.1f, 0.5f, 6f);
        }

        private void HideTelegraphs()
        {
            foreach (var t in telegraphs) if (t != null) t.Hide();
            telegraphs.Clear();
        }

        private void FaceNow(Vector3 target)
        {
            Vector3 d = target - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(d.normalized);
        }

        private bool CanSeePlayer()
        {
            Vector3 from = transform.position + Vector3.up * 1.3f;
            Vector3 to = player.position; to.y = from.y;
            if (!Elevated)
            {
                if (!Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)) return true;
                if (HollowTower.Run.PlayerOnlyWall.ShotsPassThrough(hit.collider)) return true; // railings
                return hit.collider.GetComponentInParent<HollowTower.Core.Health>() != null;
            }
            // 21 Dec: looking down from a ledge: ignore the ledge edge in front of it (first 1.5 m) and itself
            from += transform.forward * 0.5f; to = PlayerChest;
            Vector3 d = to - from; float len = d.magnitude;
            if (len < 0.01f) return true;
            foreach (var h in Physics.RaycastAll(from, d / len, len, ~0, QueryTriggerInteraction.Ignore))
            {
                if (h.distance < 1.5f) continue;
                if (h.collider.transform.IsChildOf(transform)) continue;
                if (HollowTower.Run.PlayerOnlyWall.ShotsPassThrough(h.collider)) continue;
                if (h.collider.GetComponentInParent<HollowTower.Core.Health>() != null) continue;
                return false; // a real wall in the way
            }
            return true;
        }

        /// <summary>Plays one of the states that Make Skeleton Monsters puts in the controller.</summary>
        private void Play(string state, float fade)
        {
            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null) return;
            int h = Animator.StringToHash(state);
            if (animator.HasState(0, h)) animator.CrossFadeInFixedTime(h, fade, 0);
        }

        private void OnDestroy() => HideTelegraphs();
    }
}
