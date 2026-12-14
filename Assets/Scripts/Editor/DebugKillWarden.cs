// AI-assisted: Claude (Anthropic) wrote this script.
// Team changes: (none yet)
// 14 Dec (test tool): Hollow Tower > Debug > Kill The Warden Now (Play mode, during his fight) kills him at once,
//   so the win screen and Morgana's ending can be tested without a full fight.
// 14 Dec: Hollow Tower > Debug > Start Run Now (Play mode, in the Cell) starts a run like the book does.
// 14 Dec: Hollow Tower > Debug > Next Floor Now (Play mode, floor cleared) does what the exit book does.
// 14 Dec: Hollow Tower > Debug > Player Can't Die (Test) gives the witch 99999 health on every floor until Play stops.
// 14 Dec: Hollow Tower > Debug > Go To Exit Book (Test) (floor cleared) says if you could walk to the book from where
//   you stand, then puts the witch next to it, so F can be tested on every floor quickly.

using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class DebugKillWarden
    {
        [MenuItem("Hollow Tower/Debug/Start Run Now")]
        public static void StartRun()
        {
            if (!Application.isPlaying) { Debug.Log("[Hollow Tower] Press Play in the Cell first."); return; }
            HollowTower.Run.RunManager.Instance.StartRun();
        }

        private static bool godMode;

        [MenuItem("Hollow Tower/Debug/Player Can't Die (Test)")]
        public static void GodMode()
        {
            if (!Application.isPlaying) { Debug.Log("[Hollow Tower] Press Play first."); return; }
            if (!godMode)
            {
                godMode = true;
                UnityEngine.SceneManagement.SceneManager.sceneLoaded += (sc, m) => EditorApplication.delayCall += ApplyGod;
                EditorApplication.playModeStateChanged += st => { if (st == PlayModeStateChange.ExitingPlayMode) godMode = false; };
            }
            ApplyGod();
            Debug.Log("[Hollow Tower] Test: the witch has 99999 health on every floor until Play stops.");
        }

        private static void ApplyGod()
        {
            if (!godMode || !Application.isPlaying) return;
            var player = Object.FindAnyObjectByType<HollowTower.Player.PlayerController>();
            var hp = player != null ? player.GetComponent<HollowTower.Core.Health>() : null;
            if (hp != null) hp.SetMax(99999f, refill: true);
            else EditorApplication.delayCall += ApplyGod; // the player isn't there yet
        }

        [MenuItem("Hollow Tower/Debug/Next Floor Now")]
        public static void NextFloor()
        {
            if (!Application.isPlaying) { Debug.Log("[Hollow Tower] Press Play first."); return; }
            HollowTower.Run.RunManager.Instance.CompleteFloor();
        }

        [MenuItem("Hollow Tower/Debug/Kill The Warden Now")]
        public static void Kill()
        {
            if (!Application.isPlaying) { Debug.Log("[Hollow Tower] Press Play and start his fight first."); return; }
            var boss = Object.FindAnyObjectByType<HollowTower.Enemies.Boss.WardenBoss>();
            var hp = boss != null ? boss.GetComponent<HollowTower.Core.Health>() : null;
            if (hp == null) { Debug.Log("[Hollow Tower] The Warden isn't here yet (Debug > Start Warden Fight Now)."); return; }
            var player = Object.FindAnyObjectByType<HollowTower.Player.PlayerController>();
            var php = player != null ? player.GetComponent<HollowTower.Core.Health>() : null;
            if (php != null) php.Invulnerable = true; // test only: she can't die while the ending plays
            hp.Invulnerable = false;
            hp.TakeDamage(hp.Max * 10f, null);
        }

        [MenuItem("Hollow Tower/Debug/Go To Exit Book (Test)")]
        public static void GoToBook()
        {
            if (!Application.isPlaying) { Debug.Log("[Hollow Tower] Press Play first."); return; }
            HollowTower.Run.LevelExit exit = null;
            foreach (var e in Object.FindObjectsByType<HollowTower.Run.LevelExit>())
                if (e.Type == HollowTower.Run.ExitType.NextFloor) exit = e;
            if (exit == null || !exit.IsOpen) { Debug.Log("[Hollow Tower] No open exit book here yet (clear the floor first, K)."); return; }
            var player = Object.FindAnyObjectByType<HollowTower.Player.PlayerController>();
            if (player == null) return;
            Vector3 from = player.transform.position, to = exit.transform.position;
            bool reachable = false;
            if (UnityEngine.AI.NavMesh.SamplePosition(from, out var a, 3f, UnityEngine.AI.NavMesh.AllAreas) &&
                UnityEngine.AI.NavMesh.SamplePosition(to, out var b, 2.5f, UnityEngine.AI.NavMesh.AllAreas))
            {
                var path = new UnityEngine.AI.NavMeshPath();
                reachable = UnityEngine.AI.NavMesh.CalculatePath(a.position, b.position, UnityEngine.AI.NavMesh.AllAreas, path)
                            && path.status == UnityEngine.AI.NavMeshPathStatus.PathComplete;
            }
            Debug.Log($"[Hollow Tower] Exit book at {to} in {exit.gameObject.scene.name}: walkable from the witch = {(reachable ? "yes" : "NO")}.");
            var cc = player.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = false;
            Vector3 front = exit.transform.forward; front.y = 0f;
            if (front.sqrMagnitude < 0.01f) front = Vector3.forward;
            player.transform.position = to + front.normalized * 1.6f + Vector3.up * 0.3f;
            if (cc != null) cc.enabled = true;
        }
    }
}
