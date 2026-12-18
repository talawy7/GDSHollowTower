// AI-assisted: Claude (Anthropic) wrote this script.
// Team changes: (none yet)
// 18 Dec (Tala: "hit feel"): a spell hit pushes the enemy back a little, away from the witch, over 0.12 s.
//   - only normal enemies on the NavMesh (the Warden and archers standing on high ground are not pushed)
//   - big skeletons (Knight, King, Brute) move less
//   - the push goes through the NavMeshAgent, so enemies never leave the walkable floor or fall
//   Called from SpellHit.ApplyHit for the player's hits.

using HollowTower.Core;
using HollowTower.Enemies;
using UnityEngine;
using UnityEngine.AI;

namespace HollowTower.Spells
{
    public class Knockback : MonoBehaviour
    {
        private const float Distance = 0.45f;   // metres for a normal enemy
        private const float Duration = 0.12f;

        private NavMeshAgent agent;
        private Vector3 dir;
        private float left, speed;

        public static void Push(Health target, GameObject caster)
        {
            if (target == null || target.IsDead || caster == null) return;
            if (target.GetComponent<EnemyBase>() == null) return;              // not the Warden, not dummies
            var sk = target.GetComponent<SkeletonEnemy>();
            if (sk != null && sk.IsPerched) return;                            // archers on high ground stay put
            var agent = target.GetComponent<NavMeshAgent>();
            if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

            Vector3 d = target.transform.position - caster.transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.0001f) d = -target.transform.forward;

            string n = target.name.ToLowerInvariant();
            float dist = n.Contains("king") ? Distance * 0.3f
                       : n.Contains("knight") || n.Contains("brute") ? Distance * 0.6f
                       : Distance;

            var kb = target.GetComponent<Knockback>();
            if (kb == null) kb = target.gameObject.AddComponent<Knockback>();
            kb.agent = agent;
            kb.dir = d.normalized;
            kb.speed = dist / Duration;
            kb.left = Duration;
        }

        private void Update()
        {
            if (left <= 0f) return;
            float dt = Mathf.Min(Time.deltaTime, left);
            left -= dt;
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.Move(dir * speed * dt);
        }
    }
}
