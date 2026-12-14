// AI-assisted: Claude (Anthropic) wrote this script.
// Team changes: (none yet)
// 14 Dec (test tool): Hollow Tower > Debug > Kill The Warden Now (Play mode, during his fight) kills him at once,
//   so the win screen and Morgana's ending can be tested without a full fight.
// 14 Dec: Hollow Tower > Debug > Start Run Now (Play mode, in the Cell) starts a run like the book does.
// 14 Dec: Hollow Tower > Debug > Next Floor Now (Play mode, floor cleared) does what the exit book does.
// 14 Dec: Hollow Tower > Debug > Player Can't Die (Test) gives the witch 99999 health on every floor until Play stops.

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
    }
}
