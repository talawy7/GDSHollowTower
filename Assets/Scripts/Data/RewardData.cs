// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// One reward card offered after clearing a floor (GDD: pick 1 of 3 —
// spell upgrade, passive or heal). Rewards last until the run ends.
// All reward assets live in Assets/Resources/Rewards so the game can find them.
// Create via: Assets > Create > Hollow Tower > Reward

using System;
using System.Collections.Generic;
using UnityEngine;

namespace HollowTower.Data
{
    public enum RewardRarity { Common, Rare, Epic }

    public enum RewardEffect
    {
        Heal,             // value = fraction of max health, e.g. 0.4
        MaxHealth,        // value = flat amount, e.g. 20
        AllDamage,        // value = fraction, e.g. 0.15 = +15%
        FireDamage,
        IceDamage,
        LightningDamage,
        DeliveryCooldown, // value = fraction shorter, e.g. 0.25 = -25%
        ChainCharge,      // value = fraction faster
        MoveSpeed,
        DodgeCooldown,    // value = fraction shorter
        HealPerKill,      // value = health per kill
    }

    [Serializable]
    public struct RewardModifier
    {
        public RewardEffect effect;
        public float value;
    }

    [CreateAssetMenu(fileName = "Reward", menuName = "Hollow Tower/Reward")]
    public class RewardData : ScriptableObject
    {
        [Tooltip("Saved with the run. Keep it unique and don't change it later.")]
        public string id = "reward";
        public string displayName = "Reward";
        [TextArea] public string description;
        public Sprite icon;
        [Tooltip("Full card picture (frame, icon and text drawn in). If every offered reward has one, the reward screen shows these.")]
        public Sprite cardArt;
        public RewardRarity rarity = RewardRarity.Common;
        public List<RewardModifier> modifiers = new List<RewardModifier>();

        public Color RarityColor => rarity switch
        {
            RewardRarity.Epic => new Color(0.75f, 0.45f, 1f),
            RewardRarity.Rare => new Color(0.4f, 0.7f, 1f),
            _ => new Color(0.75f, 0.75f, 0.75f),
        };

        /// <summary>How often it shows up: common 6, rare 3, epic 1.</summary>
        public int Weight => rarity == RewardRarity.Epic ? 1 : rarity == RewardRarity.Rare ? 3 : 6;
    }
}
