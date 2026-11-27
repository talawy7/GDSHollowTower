// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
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
