// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// Week 4: Claude added the run-reward charge bonus.
//
// GDD 5.1 / 5.2 Elemental Modifier (Q) = Chain Reaction.
// It's rechargeable: dealing damage fills it (CombatSettings.chainChargeRequired).
// When full, Q pulls the enemies around the mouse together, chains them,
// and applies the current element's effect:
//   Fire:      burn (Projectile selected: + damage, Orb/Nova selected: stronger burn)
//   Ice:       frozen for 6 seconds
//   Lightning: continuous damage for 10 seconds
//
// 1 Dec: Q has two skills that share the same charge. Hold Q and scroll to pick one,
// tap Q (no scrolling) to use it. Letting go after scrolling only changes the choice.
//   Chain Reaction: as above.
//   Fusion Strike:  one big bolt carrying BOTH of your slot elements. It explodes where it lands and
//                   every enemy in the blast gets hit by both elements, so their reaction triggers at once
//                   (Fire+Ice = Shatter, Fire+Lightning = Overload, Ice+Lightning = Charged Freeze).

using System;
using HollowTower.Core;
using HollowTower.Data;
using HollowTower.Spells;
using UnityEngine;

namespace HollowTower.Player
{
    [RequireComponent(typeof(PlayerInputReader))]
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(SpellLoadout))]
    public class ChainReactionAbility : MonoBehaviour
    {
        private PlayerInputReader input;
        private PlayerController player;
        private SpellLoadout loadout;
        private DeliveryAbility delivery;
        private Health health;

        private float charge;
        private bool scrolledThisHold;

        public enum QSkill { ChainReaction, FusionStrike }
        /// <summary>The Q skill picked with hold Q + scroll.</summary>
        public QSkill Selected { get; private set; } = QSkill.ChainReaction;
        /// <summary>Q is held: the HUD shows the two Q skills.</summary>
        public bool IsChoosing => input != null && input.ChainReactionHeld;
        public event Action<QSkill> OnSelectionChanged;
        /// <summary>Fusion Strike was cast (the two elements).</summary>
        public event Action<ElementData, ElementData> OnFusion;

        [Header("Fusion Strike")]
        [SerializeField] private float fusionDamagePerElement = 8f;
        [SerializeField] private float fusionRadius = 3.2f;
        [SerializeField] private float fusionSpeed = 15f;
        [SerializeField] private float fusionRange = 22f;

        public float Charge => charge;
        public float Required => Mathf.Max(1f, CombatSettings.Current.chainChargeRequired);
        public float Charge01 => Mathf.Clamp01(charge / Required);
        public bool Ready => charge >= Required;

        /// <summary>(number of enemies chained)</summary>
        public event Action<int> OnFired;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
            player = GetComponent<PlayerController>();
            loadout = GetComponent<SpellLoadout>();
            delivery = GetComponent<DeliveryAbility>();
            health = GetComponent<Health>();
        }

        private void OnEnable() => SpellHit.OnDamageDealt += HandleDamageDealt;
        private void OnDisable() => SpellHit.OnDamageDealt -= HandleDamageDealt;

        private void HandleDamageDealt(GameObject source, float amount)
        {
            if (source != gameObject) return;
            charge = Mathf.Min(Required, charge + amount * RunBuffs.Current.chainCharge);
        }

        private void Update()
        {
            if (input.ChainReactionHeld)
            {
                int sc = input.Scroll;
                if (sc != 0)
                {
                    Selected = Selected == QSkill.ChainReaction ? QSkill.FusionStrike : QSkill.ChainReaction;
                    scrolledThisHold = true;
                    OnSelectionChanged?.Invoke(Selected);
                }
            }

            if (!input.ChainReactionReleased) return;
            bool justChose = scrolledThisHold;
            scrolledThisHold = false;
            if (justChose || !Ready) return; // only changed the skill / not charged yet
            if (!player.ControlEnabled || (health != null && health.IsDead)) return;
            if (HollowTower.Run.RunManager.Exists && HollowTower.Run.RunManager.Instance.InCell) return; // no spells in the Cell
            if (Selected == QSkill.FusionStrike) FireFusion();
            else Fire();
        }

        /// <summary>The element in the other slot (Fusion Strike's second element).</summary>
        public ElementData OtherElement
        {
            get
            {
                if (loadout == null) return null;
                int other = (loadout.CurrentIndex + 1) % SpellLoadout.SlotCount;
                return loadout.Slots[other];
            }
        }

        private void FireFusion()
        {
            ElementData a = loadout.Current, b = OtherElement;
            if (a == null) return;
            if (b == null || b == a) b = a; // same element twice: just a strong blast
            Team team = health != null ? health.Team : Team.Player;
            float mult = RunBuffs.Current.DamageMultiplier(a.type);

            var look = a.GetDelivery(DeliveryType.Orb) ?? a.normalAttack;
            var burst = b.GetDelivery(DeliveryType.Nova) ?? b.normalAttack;
            var attack = new AttackData
            {
                displayName = "Fusion Strike",
                shots = 1,
                speed = fusionSpeed,
                radius = 0.55f,
                maxDistance = fusionRange,
                explosionRadius = fusionRadius,
                vfx = look.vfx,
                castVfx = look.castVfx,
                hitVfx = burst.hitVfx != null ? burst.hitVfx : look.hitVfx,
                vfxScale = Mathf.Max(1f, look.vfxScale) * 1.35f,
            };
            var p = new SpellPayload
            {
                element = a,
                attack = attack,
                hit = new HitEffect { damage = fusionDamagePerElement * mult },
                caster = gameObject,
                casterTeam = team,
                fusionElement = b != a ? b : null,
                fusionHit = new HitEffect { damage = fusionDamagePerElement * RunBuffs.Current.DamageMultiplier(b.type) },
            };
            Vector3 dir = player.AimDirection;
            Vector3 origin = transform.position + Vector3.up * 1.1f + dir * 0.8f;
            SpellProjectile.Spawn(p, origin, dir);

            charge = 0f;
            OnFusion?.Invoke(a, b);
        }

        private void Fire()
        {
            ElementData element = loadout.Current;
            if (element == null) return;
            ChainReactionData data = element.chainReaction;
            Team team = health != null ? health.Team : Team.Player;

            Vector3 center = player.AimPoint;
            var targets = SpellHit.FindEnemiesInRadius(center, data.pullRadius, team);
            if (targets.Count == 0) return; // nothing to chain: keep the charge
            if (targets.Count > data.maxTargets) targets.RemoveRange(data.maxTargets, targets.Count - data.maxTargets);

            // Fire's bonus depends on the selected delivery style (GDD 5.2).
            HitEffect effect = data.effect;
            if (element.type == ElementType.Fire && delivery != null)
            {
                if (delivery.Selected == DeliveryType.Projectile) effect.damage += data.projectileBonusDamage;
                else effect.burnDps *= data.orbNovaBurnMultiplier;
            }

            // Pull everyone toward the center (stopping a little short so they don't overlap).
            float pullTime = Mathf.Max(0.05f, data.pullDuration);
            foreach (var t in targets)
            {
                Vector3 toCenter = center - t.transform.position;
                toCenter.y = 0f;
                float dist = Mathf.Max(0f, toCenter.magnitude - 0.9f);
                if (dist > 0.05f) StatusEffects.GetOrAdd(t).Push(toCenter.normalized * (dist / pullTime), pullTime);
            }

            foreach (var t in targets) SpellHit.ApplyHit(t, effect, element, gameObject, team);

            ChainLinkVisual.Create(targets, element.color, Mathf.Max(data.chainDuration, pullTime));
            SpellVisuals.Ring(SpellVisuals.GroundBelow(center + Vector3.up), element.color, data.pullRadius);
            SpellFX.Flash(center, element.color, 10f, data.pullRadius * 2f, 0.6f);
            SpellFX.Sparks(center, element.color, 60, 12f, 0.25f, 0.8f);
            foreach (var t in targets) SpellFX.Sparks(SpellVisuals.CenterOf(t), element.color, 12, 5f, 0.18f, 0.5f);
            SpellFX.Shake(SpellFX.ReactionShake);

            charge = 0f;
            OnFired?.Invoke(targets.Count);
        }

        /// <summary>For testing / rewards.</summary>
        public void FillCharge() => charge = Required;
    }
}
