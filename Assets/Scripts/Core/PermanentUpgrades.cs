// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Permanent upgrades bought at the Soul Altar with Soul Ink (GDD: Soul Ink is
// kept after death and spent on lasting upgrades). Levels are stored in the save.
// RunManager adds these bonuses to RunBuffs together with the run's rewards.

using System;
using System.Collections.Generic;
using System.Linq;
using HollowTower.Data;
using UnityEngine;

namespace HollowTower.Core
{
    public static class PermanentUpgrades
    {
        private static UpgradeData[] all;

        /// <summary>Every upgrade in Assets/Resources/Upgrades, sorted.</summary>
        public static UpgradeData[] All => all ??= Resources.LoadAll<UpgradeData>("Upgrades").OrderBy(u => u.category).ThenBy(u => u.order).ToArray();

        public static event Action OnChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { all = null; OnChanged = null; }

        public static int Level(UpgradeData u)
        {
            var e = SaveSystem.Data.upgrades.Find(x => x.id == u.id);
            return e != null ? Mathf.Clamp(e.count, 0, u.maxLevel) : 0;
        }

        public static bool IsMaxed(UpgradeData u) => Level(u) >= u.maxLevel;
        public static int NextCost(UpgradeData u) => u.CostForLevel(Level(u) + 1);
        public static bool CanBuy(UpgradeData u) => !IsMaxed(u) && SaveSystem.Data.soulInk >= NextCost(u);

        /// <summary>Spends Soul Ink and raises the level by 1. Saves right away.</summary>
        public static bool Buy(UpgradeData u)
        {
            if (!CanBuy(u)) return false;
            var save = SaveSystem.Data;
            save.soulInk -= NextCost(u);
            var e = save.upgrades.Find(x => x.id == u.id);
            if (e == null) save.upgrades.Add(e = new KillCount { id = u.id });
            e.count++;
            SaveSystem.Save();
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>Adds every bought upgrade to the buffs.</summary>
        public static void ApplyTo(RunBuffs b)
        {
            foreach (var u in All)
            {
                int level = Level(u);
                if (level > 0) b.ApplyUpgrade(u.stat, u.category, u.TotalAt(level));
            }
        }
    }
}
