// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 10 Dec (Tala: the boss is hard, give the player something to collect that heals):
// during the Warden fight Soul Hearts (SoulHeart.cs) appear on the floor:
//   - the first one 8 s after the fight starts, then one every ~14 s
//   - sooner (about 6 s) while the player is below 40% health
//   - one extra when he roars at half health (phase 2)
//   - at most 2 at once, on floor (the star circles), 5-11 m from the player so she has to run for it
//   - all of them vanish when he dies.
// 10 Dec (v2): each heart gets the Warden's fire-orb particles (recoloured crimson) around it.
// Added by WardenEncounter when the fight starts; nothing to place. Numbers are below.

using System.Collections.Generic;
using HollowTower.Core;
using HollowTower.Player;
using UnityEngine;

namespace HollowTower.Enemies.Boss
{
    public class WardenHealthDrops : MonoBehaviour
    {
        public float firstDelay = 8f;
        public float interval = 14f;
        public float lowHealthInterval = 6f;
        [Range(0f, 1f)] public float lowHealth = 0.4f;
        public int maxAtOnce = 2;

        private WardenBoss boss;
        private Health playerHealth;
        private Transform player;
        private float next, lastDrop = -999f;
        private readonly List<SoulHeart> hearts = new List<SoulHeart>();

        public void Init(WardenBoss warden)
        {
            boss = warden;
            next = Time.time + firstDelay;
            lastDrop = Time.time + firstDelay - lowHealthInterval; // the first one comes after firstDelay even when low
            boss.OnPhaseTwo += () => Drop();
            boss.OnDefeated += () => { SoulHeart.ClearAll(); enabled = false; };
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc != null) { player = pc.transform; playerHealth = pc.GetComponent<Health>(); }
        }

        private void Update()
        {
            if (boss == null || boss.Defeated || player == null || playerHealth == null || playerHealth.IsDead) return;
            bool low = playerHealth.Current <= playerHealth.Max * lowHealth;
            float due = low ? Mathf.Min(next, lastDrop + lowHealthInterval) : next;
            if (Time.time >= due) Drop();
        }

        private void Drop()
        {
            hearts.RemoveAll(h => h == null);
            lastDrop = Time.time;
            next = Time.time + interval;
            if (boss == null || player == null || hearts.Count >= maxAtOnce) return;
            Vector3 spot = boss.FloorPointNear(player.position, 5f, 11f);
            var aura = boss.boltVfx != null && boss.boltVfx.Length > 0 ? boss.boltVfx[0] : null; // the fire orb effect, recoloured crimson
            hearts.Add(SoulHeart.Spawn(spot, aura));
        }

        private void OnDestroy() => SoulHeart.ClearAll();
    }
}
