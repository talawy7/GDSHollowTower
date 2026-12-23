// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 23 Dec (Kerem): these are 3D sounds at the enemy (Sound.PlayAt).
// 13 Dec (Kerem): skeletons too - spotting the witch, melee swing, hurt, death (their special attacks play
// their own sounds in SkeletonEnemy). 14 Dec: skeleton footsteps too.
//
// Sounds of one enemy: spotting the witch, attacking, getting hurt, dying,
// being frozen or stunned, knight footsteps, the ghost's moaning, and the
// horn when an elite appears. GameAudio adds it to every enemy by itself.
// It watches the enemy's state and Health events; no enemy script is changed.
//
// The sound names come from the enemy type: Goblin, Knight or Ghost.

using HollowTower.Core;
using HollowTower.Enemies;
using HollowTower.Spells;
using UnityEngine;

namespace HollowTower.Audio
{
    public class EnemyAudio : MonoBehaviour
    {
        private enum Kind { Goblin, Knight, Ghost, Skeleton, Other }

        private EnemyBase enemy;
        private Health health;
        private StatusEffects status;
        private Kind kind;

        private EnemyState lastState;
        private bool wasFrozen, wasStunned;
        private float hurtCooldown;
        private Vector3 lastPos;
        private float stepTimer;

        private void Awake()
        {
            enemy = GetComponent<EnemyBase>();
            health = GetComponent<Health>();
            status = GetComponent<StatusEffects>();
            kind = enemy is GoblinEnemy ? Kind.Goblin
                 : enemy is KnightEnemy ? Kind.Knight
                 : enemy is GhostEnemy ? Kind.Ghost
                 : enemy is SkeletonEnemy ? Kind.Skeleton
                 : Kind.Other;
        }

        private void Start()
        {
            lastState = EnemyState.Idle; // wave enemies start already chasing: they still "spot" the witch
            lastPos = transform.position;
            if (enemy != null && enemy.IsElite) Sound.PlayAt(transform.position, "SFX_Elite_Spawn", 0.9f, 0f, 1f);
            if (kind == Kind.Ghost) Sound.Loop("SFX_Ghost_Idle_Loop", transform, 10f, 0.35f);
        }

        private void OnEnable()
        {
            if (health != null) { health.OnDamaged += OnDamaged; health.OnDied += OnDied; }
        }

        private void OnDisable()
        {
            if (health != null) { health.OnDamaged -= OnDamaged; health.OnDied -= OnDied; }
        }

        private void Update()
        {
            hurtCooldown -= Time.deltaTime;
            if (enemy == null || enemy.State == EnemyState.Dead) return;

            EnemyState state = enemy.State;
            if (state != lastState)
            {
                if (lastState == EnemyState.Idle && state == EnemyState.Chase && kind == Kind.Goblin)
                    Sound.PlayAt(transform.position, "SFX_Goblin_Alert", 0.7f, 0.08f, 1.5f); // a goblin spots the witch
                if (lastState == EnemyState.Idle && state == EnemyState.Chase && kind == Kind.Skeleton)
                    Sound.PlayAt(transform.position, "SFX_Skeleton_Alert", 0.7f, 0.08f, 1.5f);
                if (state == EnemyState.Attack) Attack();
                lastState = state;
            }

            if (status == null) status = GetComponent<StatusEffects>();
            if (status != null)
            {
                if (status.IsFrozen && !wasFrozen) Sound.PlayAt(transform.position, "SFX_Enemy_Frozen", 0.7f, 0.06f, 0.15f);
                if (status.IsStunned && !wasStunned) Sound.PlayAt(transform.position, "SFX_Enemy_Stunned", 0.6f, 0.06f, 0.15f);
                wasFrozen = status.IsFrozen;
                wasStunned = status.IsStunned;
            }

            if (kind == Kind.Knight) KnightSteps("SFX_Knight_Step");
            if (kind == Kind.Skeleton) KnightSteps("SFX_Skeleton_Step"); // 14 Dec: skeleton footsteps
        }

        private void Attack()
        {
            switch (kind)
            {
                case Kind.Goblin: Sound.PlayAt(transform.position, "SFX_Goblin_Attack", 0.7f, 0.08f, 0.1f); break;
                case Kind.Knight: Sound.PlayAt(transform.position, "SFX_Knight_Attack", 0.85f, 0.05f, 0.1f); break;
                case Kind.Ghost: Sound.PlayAt(transform.position, "SFX_Ghost_Attack", 0.7f, 0.06f, 0.1f); break;
                case Kind.Skeleton: // archers and mages play their own shooting sound
                    var sk = (SkeletonEnemy)enemy;
                    if (sk.kind != SkeletonKind.Archer && sk.kind != SkeletonKind.Mage) Sound.PlayAt(transform.position, "SFX_Skeleton_Attack", 0.75f, 0.06f, 0.1f);
                    break;
            }
        }

        private void OnDamaged(float amount, GameObject source)
        {
            if (health.IsDead || health.Current <= 0f || hurtCooldown > 0f) return;
            hurtCooldown = 0.35f; // burns and shocks tick often: don't yelp every tick
            switch (kind)
            {
                case Kind.Goblin: Sound.PlayAt(transform.position, "SFX_Goblin_Hurt", 0.6f, 0.1f, 0.08f); break;
                case Kind.Knight: Sound.PlayAt(transform.position, "SFX_Knight_ArmorHit", 0.6f, 0.08f, 0.08f); break;
                case Kind.Ghost: Sound.PlayAt(transform.position, "SFX_Ghost_Hurt", 0.6f, 0.08f, 0.08f); break;
                case Kind.Skeleton: Sound.PlayAt(transform.position, "SFX_Skeleton_Hurt", 0.6f, 0.08f, 0.08f); break;
            }
        }

        private void OnDied(GameObject killer)
        {
            switch (kind)
            {
                case Kind.Goblin: Sound.PlayAt(transform.position, "SFX_Goblin_Death", 0.8f, 0.08f, 0.08f); break;
                case Kind.Knight: Sound.PlayAt(transform.position, "SFX_Knight_Death", 0.9f, 0.05f, 0.08f); break;
                case Kind.Ghost: Sound.PlayAt(transform.position, "SFX_Ghost_Death", 0.8f, 0.06f, 0.08f); break;
                case Kind.Skeleton: Sound.PlayAt(transform.position, "SFX_Skeleton_Death", 0.8f, 0.06f, 0.08f); break;
            }
            foreach (var loop in GetComponentsInChildren<LoopEmitter>()) Destroy(loop.gameObject);
        }

        private void KnightSteps(string stepId)
        {
            Vector3 moved = transform.position - lastPos;
            moved.y = 0f;
            lastPos = transform.position;
            if (Time.deltaTime <= 0f || moved.magnitude / Time.deltaTime < 0.8f) return;

            stepTimer -= Time.deltaTime;
            if (stepTimer > 0f) return;
            stepTimer = 0.5f;

            // Only knights near the witch clank, so a big group doesn't sound like a factory.
            if (Vector3.Distance(transform.position, GameAudio.ListenerPosition) < 12f)
                Sound.PlayAt(transform.position, stepId, 0.35f, 0.08f, 0.15f);
        }
    }
}
