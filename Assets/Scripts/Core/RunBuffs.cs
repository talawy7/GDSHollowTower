// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 29 Nov: Claude added Soul Altar (permanent upgrade) bonuses.
// 14 Dec: Claude added Orb damage per element (Soul Altar: Fire / Ice / Lightning Orb, the Orb only).
//
// Bonuses from the rewards picked during the current run (GDD: run rewards
// are lost when you die). The RunManager rebuilds this from the list of
// picked rewards; player scripts read RunBuffs.Current.

using HollowTower.Data;

namespace HollowTower.Core
{
    public class RunBuffs
    {
        public static RunBuffs Current { get; set; } = new RunBuffs();

        public float allDamage = 1f;
        public float fireDamage = 1f, iceDamage = 1f, lightningDamage = 1f;
        public float deliveryCooldown = 1f; // multiplier on the E cooldown
        public float chainCharge = 1f;      // multiplier on Q charge gained
        public float moveSpeed = 1f;
        public float dodgeCooldown = 1f;
        public float maxHealthBonus;
        public float healPerKill;

        // From Soul Altar upgrades.
        public float firePotency = 1f, icePotency = 1f, lightningPotency = 1f; // effect strength & duration
        public float shatterDamage = 1f, overloadDamage = 1f, chargedFreezeDamage = 1f;
        public float soulInkGain = 1f;
        public float fireOrb = 1f, iceOrb = 1f, lightningOrb = 1f;           // Orb (E) damage only

        // From the Scribe's boon (this run only).
        public string boonEnemy = "";
        public float boonDamageTaken = 1f;

        public float Potency(ElementType element) =>
            element == ElementType.Fire ? firePotency : element == ElementType.Ice ? icePotency : lightningPotency;

        public float OrbMultiplier(ElementType element) =>
            element == ElementType.Fire ? fireOrb : element == ElementType.Ice ? iceOrb : lightningOrb;

        /// <summary>Adds a permanent Soul Altar upgrade. Percent values are fractions.</summary>
        public void ApplyUpgrade(UpgradeStat stat, UpgradeCategory category, float value)
        {
            switch (stat)
            {
                case UpgradeStat.ElementDamage:
                    if (category == UpgradeCategory.Fire) fireDamage *= 1f + value;
                    else if (category == UpgradeCategory.Ice) iceDamage *= 1f + value;
                    else if (category == UpgradeCategory.Lightning) lightningDamage *= 1f + value;
                    else allDamage *= 1f + value;
                    break;
                case UpgradeStat.ElementPotency:
                    if (category == UpgradeCategory.Fire) firePotency *= 1f + value;
                    else if (category == UpgradeCategory.Ice) icePotency *= 1f + value;
                    else if (category == UpgradeCategory.Lightning) lightningPotency *= 1f + value;
                    break;
                case UpgradeStat.ShatterDamage:       shatterDamage *= 1f + value; break;
                case UpgradeStat.OverloadDamage:      overloadDamage *= 1f + value; break;
                case UpgradeStat.ChargedFreezeDamage: chargedFreezeDamage *= 1f + value; break;
                case UpgradeStat.MaxHealth:           maxHealthBonus += value; break;
                case UpgradeStat.MoveSpeed:           moveSpeed *= 1f + value; break;
                case UpgradeStat.DodgeCooldown:       dodgeCooldown *= 1f - value; break;
                case UpgradeStat.DeliveryCooldown:    deliveryCooldown *= 1f - value; break;
                case UpgradeStat.ChainCharge:         chainCharge *= 1f + value; break;
                case UpgradeStat.SoulInkGain:         soulInkGain *= 1f + value; break;
                case UpgradeStat.OrbDamage:
                    if (category == UpgradeCategory.Fire) fireOrb *= 1f + value;
                    else if (category == UpgradeCategory.Ice) iceOrb *= 1f + value;
                    else if (category == UpgradeCategory.Lightning) lightningOrb *= 1f + value;
                    break;
            }
        }

        public float DamageMultiplier(ElementType element)
        {
            float e = element == ElementType.Fire ? fireDamage : element == ElementType.Ice ? iceDamage : lightningDamage;
            return allDamage * e;
        }

        /// <summary>Adds one modifier. Percent values are fractions: 0.15 = +15%.</summary>
        public void Apply(RewardEffect effect, float value)
        {
            switch (effect)
            {
                case RewardEffect.AllDamage:        allDamage *= 1f + value; break;
                case RewardEffect.FireDamage:       fireDamage *= 1f + value; break;
                case RewardEffect.IceDamage:        iceDamage *= 1f + value; break;
                case RewardEffect.LightningDamage:  lightningDamage *= 1f + value; break;
                case RewardEffect.DeliveryCooldown: deliveryCooldown *= 1f - value; break;
                case RewardEffect.ChainCharge:      chainCharge *= 1f + value; break;
                case RewardEffect.MoveSpeed:        moveSpeed *= 1f + value; break;
                case RewardEffect.DodgeCooldown:    dodgeCooldown *= 1f - value; break;
                case RewardEffect.MaxHealth:        maxHealthBonus += value; break;
                case RewardEffect.HealPerKill:      healPerKill += value; break;
                case RewardEffect.Heal:             break; // instant, handled by the RunManager
            }
        }
    }
}
