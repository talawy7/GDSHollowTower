// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// Week 4: Claude added the reward screen before the exits open.
// 9 Dec: Claude added the Warden: in the Boss scene the boss fight starts after the last wave.
//
// Sends a floor's enemies in waves instead of all at once.
//   1. Waits a moment after the floor loads.
//   2. Spawns wave 1 at EnemySpawnPoints away from the player; they chase right away.
//   3. When the wave is (almost) dead, waits a little and sends the next one.
//   4. After the last wave: the floor is cleared and the exit opens.
// The waves themselves are set in a FloorData asset.
// 14 Dec (Tala): Archers and Mages spawn on "High Ground" spawn points when there are any (one per point per wave)
//   and stay there, shooting down (SkeletonEnemy.Perch). Melee enemies never spawn on high ground.
// 14 Dec (Tala): harder floors: enemy health and damage use CombatSettings Difficulty (base x per floor cleared).
// 21 Dec (Tala: "more alive, like Hades"): a turning rune circle glows on the floor where each enemy will appear,
//   ~0.8 s before it does (HadesFeel.SummonCircle), then the enemy pops out with a flash. The wave waits for the
//   circles, so "wave cleared" still counts the new enemies.

using System;
using System.Collections;
using System.Collections.Generic;
using HollowTower.Core;
using HollowTower.Data;
using HollowTower.Enemies;
using HollowTower.Player;
using HollowTower.Spells;
using UnityEngine;
using UnityEngine.AI;

namespace HollowTower.Run
{
    public class WaveSpawner : MonoBehaviour
    {
        [SerializeField] private FloorData floor;
        [Tooltip("Spawn points closer than this to the player are skipped when possible.")]
        [SerializeField] private float minDistanceFromPlayer = 7f;

        private readonly List<EnemySpawnPoint> points = new List<EnemySpawnPoint>();
        private readonly List<Health> alive = new List<Health>();
        private Transform player;

        public FloorData Floor => floor;
        /// <summary>1-based number of the current wave (0 before the first).</summary>
        public int CurrentWave { get; private set; }
        public int WaveCount => floor != null ? floor.waves.Count : 0;
        public int AliveCount => alive.Count;
        public bool Cleared { get; private set; }

        public event Action<int> OnWaveStarted;
        public event Action OnFloorCleared;

        private void Start()
        {
            points.AddRange(FindObjectsByType<EnemySpawnPoint>());
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc != null) player = pc.transform;

            if (floor == null || floor.waves.Count == 0)
            {
                Debug.LogWarning("[WaveSpawner] No FloorData or no waves: the floor counts as cleared.", this);
                FinishFloor();
                return;
            }
            if (points.Count == 0)
                Debug.LogWarning("[WaveSpawner] No EnemySpawnPoints in the scene: enemies will spawn at the spawner.", this);

            StartCoroutine(RunWaves());
        }

        private IEnumerator RunWaves()
        {
            yield return new WaitForSeconds(floor.timeBeforeFirstWave);

            for (int w = 0; w < floor.waves.Count; w++)
            {
                Wave wave = floor.waves[w];
                CurrentWave = w + 1;
                yield return SpawnWave(wave); // 21 Dec: waits for the summon circles
                OnWaveStarted?.Invoke(CurrentWave);

                bool last = w == floor.waves.Count - 1;
                int threshold = last ? 0 : Mathf.Max(0, wave.startNextWhenRemaining);
                yield return new WaitUntil(() => { CleanUp(); return alive.Count <= threshold; });

                if (!last) yield return new WaitForSeconds(floor.timeBetweenWaves);
            }

            FinishFloor();
        }

        private static readonly Color SummonColor = new Color(0.9f, 0.18f, 0.22f); // 21 Dec

        private IEnumerator SpawnWave(Wave wave)
        {
            var cs = HollowTower.Data.CombatSettings.Current;
            int cleared = RunManager.Instance.FloorsCleared;
            float perFloor = Mathf.Max(floor.healthBonusPerFloorCleared, cs.enemyHealthPerFloorCleared);
            float healthMultiplier = cs.enemyHealthMultiplier * (1f + perFloor * cleared);
            float damageMultiplier = cs.enemyDamageMultiplier * (1f + cs.enemyDamagePerFloorCleared * cleared);

            usedHigh.Clear();
            // 21 Dec: pick every spot first and show a summon circle there
            var plan = new List<(WaveEntry entry, Vector3 pos, bool high)>();
            foreach (var entry in wave.enemies)
            {
                if (entry.enemyPrefab == null) continue;
                var skel = entry.enemyPrefab.GetComponent<HollowTower.Enemies.SkeletonEnemy>();
                bool ranged = skel != null && skel.IsRanged;
                for (int i = 0; i < entry.count; i++)
                {
                    bool high = false;
                    Vector3 pos;
                    if (ranged && TryHighSpot(out Vector3 hp)) { pos = hp; high = true; }
                    else pos = PickSpawnPosition();
                    plan.Add((entry, pos, high));
                    HadesFeel.SummonCircle(pos, SummonColor, HadesFeel.SummonTime);
                }
            }
            if (plan.Count > 0) yield return new WaitForSeconds(HadesFeel.SummonTime);

            foreach (var (entry, pos, high) in plan)
            {
                {
                    Vector3 look = player != null ? player.position - pos : Vector3.back;
                    look.y = 0f;
                    var go = Instantiate(entry.enemyPrefab, pos,
                        look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity);

                    var enemy = go.GetComponent<EnemyBase>();
                    if (high && enemy is HollowTower.Enemies.SkeletonEnemy perched) perched.Perch();
                    if (enemy != null)
                    {
                        enemy.Configure(UnityEngine.Random.value < entry.eliteChance, healthMultiplier, damageMultiplier);
                        enemy.Alert();
                    }
                    var h = go.GetComponent<Health>();
                    if (h != null) alive.Add(h);

                    HadesFeel.SummonPop(pos, SummonColor); // 21 Dec (was a plain ring)
                    if (enemy != null) HadesFeel.AddSoulGlow(enemy); // 21 Dec: soft soul-colour glow under it
                }
            }
        }

        private readonly HashSet<EnemySpawnPoint> usedHigh = new HashSet<EnemySpawnPoint>();

        /// <summary>A free high-ground point for an Archer or Mage (one per point each wave).</summary>
        private bool TryHighSpot(out Vector3 pos)
        {
            pos = default;
            var free = points.FindAll(p => p != null && p.highGround && !usedHigh.Contains(p));
            if (free.Count == 0) return false;
            var point = free[UnityEngine.Random.Range(0, free.Count)];
            usedHigh.Add(point);
            pos = point.transform.position;
            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 1f, NavMesh.AllAreas)) pos = hit.position;
            return true;
        }

        private Vector3 PickSpawnPosition()
        {
            Vector3 center = transform.position;
            float radius = 2f;

            if (points.Count > 0)
            {
                // Prefer points away from the player so enemies don't appear on top of her.
                var ground = points.FindAll(p => p != null && !p.highGround);
                if (ground.Count == 0) ground = points;
                var far = ground.FindAll(p => player == null ||
                    Vector3.Distance(p.transform.position, player.position) >= minDistanceFromPlayer);
                var pool = far.Count > 0 ? far : ground;
                var point = pool[UnityEngine.Random.Range(0, pool.Count)];
                center = point.transform.position;
                radius = point.radius;
            }

            Vector2 offset = UnityEngine.Random.insideUnitCircle * radius;
            Vector3 pos = center + new Vector3(offset.x, 0f, offset.y);
            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 3f, NavMesh.AllAreas)) return hit.position;
            return center;
        }

        private void CleanUp() => alive.RemoveAll(h => h == null || h.IsDead);

        private void FinishFloor()
        {
            if (Cleared) return;
            Cleared = true;
            OnFloorCleared?.Invoke();

            // Pick 1 of 3 rewards first (not in the boss scene, which has the Victory exit),
            // then the exits open.
            // Boss scene: the Warden comes after the last wave; the exit opens when he dies.
            var warden = FindAnyObjectByType<HollowTower.Enemies.Boss.WardenEncounter>();
            var pcCheck = FindAnyObjectByType<HollowTower.Player.PlayerController>();
            var pcHealth = pcCheck != null ? pcCheck.GetComponent<Health>() : null;
            if (warden != null && !warden.Done && (pcHealth == null || !pcHealth.IsDead))
            {
                warden.Begin(OpenExits);
                return;
            }

            var exits = FindObjectsByType<LevelExit>();
            bool isBoss = System.Array.Exists(exits, e => e.Type == ExitType.Victory);
            var player = FindAnyObjectByType<HollowTower.Player.PlayerController>();
            var playerHealth = player != null ? player.GetComponent<Health>() : null;
            bool playerAlive = playerHealth == null || !playerHealth.IsDead;
            if (!isBoss && playerAlive && RunManager.AllRewards.Length > 0)
                HollowTower.UI.RewardScreen.Show(RunManager.Instance.RollRewards(3), OpenExits);
            else
                OpenExits();
        }

        private void OpenExits()
        {
            foreach (var exit in FindObjectsByType<LevelExit>())
                if (exit.Type != ExitType.StartRun) exit.Open();
        }
    }
}
