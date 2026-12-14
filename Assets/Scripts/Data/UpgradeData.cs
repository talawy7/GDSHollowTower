// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 14 Dec: Claude added OrbDamage (Tala: "each element has no orb attack to upgrade"). Added at the end of the
//   list so the numbers saved in the old upgrade assets stay the same.
//
// One permanent upgrade bought with Soul Ink at the Soul Altar (in the Cell).
// Upgrades are kept between runs (saved). Each level costs more than the last.
// All upgrade assets live in Assets/Resources/Upgrades so the game can find them.
// Create via: Assets > Create > Hollow Tower > Upgrade

using UnityEngine;

namespace HollowTower.Data
{
    public enum UpgradeCategory { Fire, Ice, Lightning, Reactions, Witch }

    public enum UpgradeStat
    {
        ElementDamage,      // +% damage for the category's element
        ElementPotency,     // +% burn / freeze & slow / shock strength and duration
        ShatterDamage,      // +% Fire + Ice reaction damage
        OverloadDamage,     // +% Fire + Lightning reaction damage
        ChargedFreezeDamage,// +% Ice + Lightning reaction damage
        MaxHealth,          // +flat max health
        MoveSpeed,          // +% move speed
        DodgeCooldown,      // -% dodge cooldown
        DeliveryCooldown,   // -% E cooldown
        ChainCharge,        // +% Q charge gained
        SoulInkGain,        // +% Soul Ink from enemies
        OrbDamage,          // +% damage of the category's element Orb (E) only
    }

    [CreateAssetMenu(fileName = "Upgrade", menuName = "Hollow Tower/Upgrade")]
    public class UpgradeData : ScriptableObject
    {
        [Tooltip("Saved in the save file. Keep it unique and don't change it later.")]
        public string id = "upgrade";
        public string displayName = "Upgrade";
        [Tooltip("{0} is replaced with the bonus at the current level, e.g. \"+{0} Fire damage\".")]
        [TextArea] public string description = "+{0}";
        public UpgradeCategory category;
        public UpgradeStat stat;
        [Tooltip("Bonus per level. Percent stats are fractions: 0.08 = 8%.")]
        public float valuePerLevel = 0.08f;
        public bool isPercent = true;
        [Min(1)] public int maxLevel = 5;
        [Tooltip("Cost of level 1.")]
        public int baseCost = 40;
        [Tooltip("Extra cost for each level after the first.")]
        public int costIncrease = 30;
        public Sprite icon;
        [Tooltip("Sort order on the altar (low first).")]
        public int order;

        public int CostForLevel(int nextLevel) => baseCost + costIncrease * Mathf.Max(0, nextLevel - 1);

        public float TotalAt(int level) => valuePerLevel * level;

        /// <summary>"+16%" or "+20" for the bonus at a level.</summary>
        public string FormatBonus(int level)
        {
            float v = TotalAt(level);
            return isPercent ? $"{Mathf.RoundToInt(v * 100f)}%" : $"{Mathf.RoundToInt(v)}";
        }

        public string DescriptionAt(int level) => string.Format(description, FormatBonus(Mathf.Max(1, level)));
    }
}
