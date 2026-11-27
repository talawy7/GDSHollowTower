// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// Week 4: Claude added rewards (pick 1 of 3 after each floor) and saving:
//         the run is saved at the start of every floor, so "Continue" in the
//         main menu puts you back there with the same health and rewards.
//
// Runs the whole escape attempt:
//   Cell  ──start──▶  Floor1-4 in a random order  ──▶  Boss  ──▶  win
//   dying anywhere ──▶ back to the Cell (new random order next time)
// It survives scene loads (DontDestroyOnLoad) and carries the player's
// health and the run's Soul Ink from one floor to the next.
//
// You never place this in a scene: it creates itself the first time it's used.
// Playing a floor scene directly (for level design) also works: the exit then
// sends you to the Cell instead of the next floor.

using System;
using System.Collections.Generic;
using HollowTower.Core;
using HollowTower.Data;
using HollowTower.Enemies;
using HollowTower.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowTower.Run
{
    public class RunManager : MonoBehaviour
    {
        [Tooltip("Scene names. They must be in File > Build Settings.")]
        [SerializeField] private string cellScene = "Cell";
        [SerializeField] private string[] floorScenes = { "Floor1", "Floor2", "Floor3", "Floor4" };
        [SerializeField] private string bossScene = "Boss";

        private static RunManager instance;

        private readonly List<string> order = new List<string>();
        private int floorIndex;
        private float savedHealth = -1f;
        private readonly List<RewardData> rewards = new List<RewardData>();
        private static RewardData[] allRewards;

        public static RunManager Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new GameObject("RunManager").AddComponent<RunManager>();
                    DontDestroyOnLoad(instance.gameObject);
                }
                return instance;
            }
        }

        /// <summary>True if the RunManager already exists (doesn't create one).</summary>
        public static bool Exists => instance != null;

        public bool InRun { get; private set; }
        /// <summary>How many floors were already cleared this run (0 on the first floor). Used for difficulty.</summary>
        public int FloorsCleared => InRun ? floorIndex : 0;
        public int FloorCount => order.Count;
        /// <summary>1-based number of the current floor, e.g. "Floor 2 / 4".</summary>
        public int CurrentFloorNumber => Mathf.Min(floorIndex + 1, Mathf.Max(1, order.Count));
        public bool InBoss => InRun && floorIndex >= order.Count;
        public int SoulInkThisRun { get; private set; }
        public IReadOnlyList<string> Order => order;
        /// <summary>Rewards picked this run (lost when the run ends).</summary>
        public IReadOnlyList<RewardData> Rewards => rewards;
        public string MainMenuScene => "MainMenu";

        /// <summary>Every reward in Assets/Resources/Rewards.</summary>
        public static RewardData[] AllRewards => allRewards ??= Resources.LoadAll<RewardData>("Rewards");

        public event Action OnRunStarted;
        public event Action OnRunWon;
        public event Action OnRunLost;

        private void Awake()
        {
            if (instance != null && instance != this) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            EnemyBase.OnAnyEnemyKilled += HandleEnemyKilled;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            EnemyBase.OnAnyEnemyKilled -= HandleEnemyKilled;
        }

        // ---------- run flow ----------

        /// <summary>Called by the exit in the Cell.</summary>
        public void StartRun()
        {
            order.Clear();
            foreach (var s in floorScenes)
            {
                if (Application.CanStreamedLevelBeLoaded(s)) order.Add(s);
                else Debug.LogWarning($"[RunManager] Scene '{s}' is not in Build Settings, skipping it.");
            }
            Shuffle(order);

            InRun = true;
            floorIndex = 0;
            savedHealth = -1f; // full health
            SoulInkThisRun = 0;
            rewards.Clear();
            RebuildBuffs();

            SaveSystem.Data.totalRuns++;
            SaveRunState();
            OnRunStarted?.Invoke();
            Debug.Log("[RunManager] New run: " + string.Join(" → ", order) + " → " + bossScene);
            LoadNext();
        }

        /// <summary>Called by the exit of a floor once all waves are cleared.</summary>
        public void CompleteFloor()
        {
            if (!InRun)
            {
                Debug.Log("[RunManager] Floor cleared (test mode: you started this scene directly). Going to the Cell.");
                ReturnToCell();
                return;
            }
            SavePlayerHealth();
            floorIndex++;
            var save = SaveSystem.Data;
            save.furthestFloor = Mathf.Max(save.furthestFloor, floorIndex + 1);
            SaveRunState();
            LoadNext();
        }

        /// <summary>Main menu "Continue": goes back to the floor where the saved run was.</summary>
        public void ContinueRun()
        {
            var a = SaveSystem.Data.activeRun;
            if (a == null || !a.inRun || a.order == null || a.order.Count == 0)
            {
                GoToCell();
                return;
            }
            order.Clear();
            order.AddRange(a.order);
            floorIndex = a.floorIndex;
            savedHealth = a.health;
            SoulInkThisRun = a.soulInkThisRun;
            rewards.Clear();
            foreach (var id in a.rewardIds)
            {
                var reward = Array.Find(AllRewards, x => x.id == id);
                if (reward != null) rewards.Add(reward);
            }
            RebuildBuffs();
            InRun = true;
            Debug.Log($"[RunManager] Continuing run on floor {CurrentFloorNumber}: " + string.Join(" → ", order));
            LoadNext();
        }

        /// <summary>Goes to the Cell without changing the save (used by the main menu).</summary>
        public void GoToCell()
        {
            InRun = false;
            rewards.Clear();
            RebuildBuffs();
            if (Application.CanStreamedLevelBeLoaded(cellScene)) SceneManager.LoadScene(cellScene);
            else Debug.LogError($"[RunManager] Can't load '{cellScene}'. Add it to File > Build Settings.");
        }

        /// <summary>Pause menu "Main Menu". The run stays saved from the start of this floor.</summary>
        public void QuitToMainMenu()
        {
            InRun = false;
            rewards.Clear();
            RebuildBuffs();
            if (Application.CanStreamedLevelBeLoaded(MainMenuScene)) SceneManager.LoadScene(MainMenuScene);
            else ReturnToCell();
        }

        /// <summary>Pause menu "Restart Run": ends this run (counts as lost, Soul Ink kept) and starts a new one.</summary>
        public void RestartRun()
        {
            if (InRun) EndRun(won: false, killer: "gave up");
            StartRun();
        }

        /// <summary>Pause menu "Give up": ends the run (counts as a lost run, Soul Ink is kept).</summary>
        public void AbandonRun()
        {
            if (InRun) EndRun(won: false, killer: "gave up");
            ReturnToCell();
        }

        // ---------- rewards ----------

        /// <summary>Picks 'count' different random rewards. Rare and epic ones show up less often.</summary>
        public List<RewardData> RollRewards(int count)
        {
            var pool = new List<RewardData>(AllRewards);
            var result = new List<RewardData>();
            while (result.Count < count && pool.Count > 0)
            {
                int total = 0;
                foreach (var x in pool) total += x.Weight;
                int roll = UnityEngine.Random.Range(0, total);
                int i = 0;
                for (; i < pool.Count - 1; i++)
                {
                    roll -= pool[i].Weight;
                    if (roll < 0) break;
                }
                result.Add(pool[i]);
                pool.RemoveAt(i);
            }
            return result;
        }

        /// <summary>Adds a picked reward to this run and applies it to the player right away.</summary>
        public void AddReward(RewardData reward)
        {
            if (reward == null) return;
            rewards.Add(reward);
            RebuildBuffs();

            var h = PlayerHealth();
            if (h != null)
            {
                foreach (var m in reward.modifiers)
                {
                    if (m.effect == RewardEffect.Heal) h.Heal(h.Max * m.value);
                    else if (m.effect == RewardEffect.MaxHealth)
                    {
                        h.SetMax(h.Max + m.value, refill: false);
                        if (m.value > 0f) h.Heal(m.value);
                    }
                }
            }
            Debug.Log($"[RunManager] Picked reward: {reward.displayName}");
        }

        private void RebuildBuffs()
        {
            var b = new RunBuffs();
            foreach (var reward in rewards)
                foreach (var m in reward.modifiers) b.Apply(m.effect, m.value);
            RunBuffs.Current = b;
        }

        // ---------- saving ----------

        private void SaveRunState()
        {
            var a = SaveSystem.Data.activeRun;
            a.inRun = InRun;
            a.order = new List<string>(order);
            a.floorIndex = floorIndex;
            a.health = savedHealth;
            a.soulInkThisRun = SoulInkThisRun;
            a.rewardIds = rewards.ConvertAll(x => x.id);
            SaveSystem.Save();
        }

        /// <summary>Run over: keep the Soul Ink, update the stats, clear the saved run.</summary>
        private void EndRun(bool won, string killer)
        {
            InRun = false;
            var save = SaveSystem.Data;
            save.soulInk += SoulInkThisRun;
            if (won) save.wins++;
            else
            {
                save.deaths++;
                save.lastKiller = killer;
                save.AddDeathBy(killer);
            }
            save.activeRun = new ActiveRunData();
            SaveSystem.Save();
        }

        /// <summary>Called by the exit in the Boss scene.</summary>
        public void WinRun()
        {
            EndRun(won: true, killer: null);
            Debug.Log("[RunManager] The witch escaped!");
            OnRunWon?.Invoke();
        }

        public void ReturnToCell()
        {
            InRun = false;
            rewards.Clear();
            RebuildBuffs();
            if (Application.CanStreamedLevelBeLoaded(cellScene)) SceneManager.LoadScene(cellScene);
            else SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private void LoadNext()
        {
            string next = floorIndex < order.Count ? order[floorIndex] : bossScene;
            if (!Application.CanStreamedLevelBeLoaded(next))
            {
                Debug.LogError($"[RunManager] Can't load '{next}'. Add it to File > Build Settings.");
                ReturnToCell();
                return;
            }
            SceneManager.LoadScene(next);
        }

        // ---------- carrying state between scenes ----------

        private static Health PlayerHealth()
        {
            var player = FindAnyObjectByType<PlayerController>();
            return player != null ? player.GetComponent<Health>() : null;
        }

        private void SavePlayerHealth()
        {
            var h = PlayerHealth();
            savedHealth = h != null ? h.Current : -1f;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            var player = FindAnyObjectByType<PlayerController>();
            if (player == null) return;
            var h = player.GetComponent<Health>();
            if (h == null) return;

            if (RunBuffs.Current.maxHealthBonus != 0f) h.SetMax(h.Max + RunBuffs.Current.maxHealthBonus, refill: true);
            if (InRun && savedHealth > 0f) h.SetCurrent(savedHealth);
            h.OnDied += HandlePlayerDied;
        }

        private void HandlePlayerDied(GameObject killer)
        {
            if (!InRun) return;
            EndRun(won: false, killer: KillerName(killer));
            Debug.Log($"[RunManager] Died on floor {CurrentFloorNumber} to {KillerName(killer)}.");
            OnRunLost?.Invoke();
            // The HUD's "press R" sends the player back to the Cell.
        }

        private void HandleEnemyKilled(EnemyBase enemy, GameObject killer)
        {
            if (enemy.Data != null) SoulInkThisRun += enemy.Data.soulInk;
            if (RunBuffs.Current.healPerKill > 0f)
            {
                var h = PlayerHealth();
                if (h != null && !h.IsDead) h.Heal(RunBuffs.Current.healPerKill);
            }
        }

        /// <summary>"Goblin" instead of "Goblin(Clone)". The Scribe will use this to remember what killed you.</summary>
        public static string KillerName(GameObject killer)
        {
            if (killer == null) return "something";
            var enemy = killer.GetComponent<EnemyBase>();
            if (enemy != null && enemy.Data != null) return enemy.Data.displayName;
            return killer.name.Replace("(Clone)", "").Trim();
        }

        private static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
