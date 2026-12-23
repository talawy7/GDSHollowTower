// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// The witch's sounds: footsteps, dodge, casting, element switch, hurt, death,
// and the "ready" chimes of the E and Q abilities.
// GameAudio adds it to the witch by itself; it only listens to events the
// player scripts already have.

using HollowTower.Core;
using HollowTower.Player;
using UnityEngine;

namespace HollowTower.Audio
{
    public class PlayerAudio : MonoBehaviour
    {
        public static PlayerAudio Current { get; private set; }

        [Tooltip("Seconds between footsteps while walking.")]
        [SerializeField] private float stepInterval = 0.36f;
        [Tooltip("A hit this big (share of max health) plays the heavy hit sound.")]
        [SerializeField] private float bigHitShare = 0.2f;

        private PlayerController player;
        private Health health;
        private SpellCaster caster;
        private SpellLoadout loadout;
        private DeliveryAbility delivery;
        private ChainReactionAbility chain;

        private Vector3 lastPos;
        private float stepTimer;
        private bool deliveryWasReady = true, chainWasReady;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            health = GetComponent<Health>();
            caster = GetComponent<SpellCaster>();
            loadout = GetComponent<SpellLoadout>();
            delivery = GetComponent<DeliveryAbility>();
            chain = GetComponent<ChainReactionAbility>();
        }

        private void OnEnable()
        {
            Current = this;
            lastPos = transform.position;
            if (player != null) player.OnDodge += OnDodge;
            if (health != null) { health.OnDamaged += OnDamaged; health.OnDied += OnDied; }
            if (caster != null) caster.OnCast += GameAudio.SpellCast;
            if (loadout != null) loadout.OnSlotSelected += OnSlotSelected;
            if (chain != null)
            {
                chain.OnFired += OnChainFired;
                chain.OnFusion += OnFusion;
                chainWasReady = chain.Ready;
            }
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
            if (player != null) player.OnDodge -= OnDodge;
            if (health != null) { health.OnDamaged -= OnDamaged; health.OnDied -= OnDied; }
            if (caster != null) caster.OnCast -= GameAudio.SpellCast;
            if (loadout != null) loadout.OnSlotSelected -= OnSlotSelected;
            if (chain != null) { chain.OnFired -= OnChainFired; chain.OnFusion -= OnFusion; }
        }

        private void Update()
        {
            Footsteps();

            if (delivery != null)
            {
                bool ready = delivery.Ready;
                if (ready && !deliveryWasReady) Sound.Play("SFX_Skill_Ready", 0.6f);
                deliveryWasReady = ready;
            }
            if (chain != null)
            {
                bool ready = chain.Ready;
                if (ready && !chainWasReady) Sound.Play("SFX_Q_Charged", 0.8f);
                chainWasReady = ready;
            }
        }

        private void Footsteps()
        {
            Vector3 pos = transform.position;
            Vector3 moved = pos - lastPos;
            moved.y = 0f;
            lastPos = pos;
            if (Time.deltaTime <= 0f) return;

            float speed = moved.magnitude / Time.deltaTime;
            bool walking = speed > 1f && player != null && player.ControlEnabled && !player.IsDodging;
            if (!walking) { stepTimer = Mathf.Min(stepTimer, 0.1f); return; }

            stepTimer -= Time.deltaTime;
            if (stepTimer <= 0f)
            {
                stepTimer = stepInterval;
                Sound.PlayAt(transform.position, "SFX_Footstep_Stone", 0.35f, 0.08f, 0.1f);
            }
        }

        private void OnDodge() => Sound.PlayAt(transform.position, "SFX_Dodge", 0.8f);

        private void OnSlotSelected(int slot)
        {
            if (Time.timeSinceLevelLoad < 0.5f) return; // the first element is picked when the scene loads
            Sound.Play("SFX_ElementSwitch", 0.6f);
        }

        private void OnDamaged(float amount, GameObject source)
        {
            if (health.IsDead || health.Current <= 0f) return; // the death sound plays instead (OnDamaged comes just before OnDied)
            if (amount >= health.Max * bigHitShare) Sound.PlayAt(transform.position, "SFX_Player_BigHit", 0.9f, 0.04f, 0.3f);
            else Sound.PlayAt(transform.position, "SFX_Player_Hurt", 0.75f, 0.06f, 0.3f);
        }

        private void OnDied(GameObject killer) => Sound.PlayAt(transform.position, "SFX_Player_Death");

        private void OnChainFired(int targets) => Sound.PlayAt(transform.position, "SFX_Q_ChainReaction");

        private void OnFusion(HollowTower.Data.ElementData a, HollowTower.Data.ElementData b) => Sound.PlayAt(transform.position, "SFX_Q_FusionStrike");
    }
}
