// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 5 Dec: Claude added sound calls (see Scripts/Audio).
//
// Drives the player character's Animator (Yennefer, 3 Dec) from what the player is doing.
// Parameters it sets (only if the Animator controller has them):
//   Speed   (float)   how fast she walks, 0 = idle
//   Forward (float)   +1 walking the way she faces, -1 walking backwards (she always faces the aim)
//   WalkRate (float)  walk playback speed, so her steps match how fast she moves
//   Dodge   (trigger) when she dodges
//   Hit     (trigger) when one hit takes at least bigHitFraction of her max health (stagger)
//   Die     (trigger) when she dies
//   GetUp   (trigger) when she arrives in the Cell (wakes up there); she can't move until she stands
//   Cast / BigCast / QCast (triggers) normal attack / E big spell / Q skill (upper body only)
//   Choosing (bool) holding E or Q to pick a skill (ready stance)
// The animations play in place; PlayerController moves and turns the player as before.
// Facing (3 Dec): the model turns to face the way she walks (smooth, no sideways sliding), and turns
// back to the aim for castFaceTime seconds whenever she casts. Standing still = keeps her last direction.
// When you press a new direction she turns in place first and only then walks (PlayerController.MoveScale).
// 14 Dec (Tala: "when the player dashes she leans left"): the dodge clip is Mixamo "Dodging Right", a sidestep.
//   While dodging her body is turned so that her right side points where she dashes, so the step goes
//   the way she moves instead of leaning sideways. Afterwards she faces the dash direction.
// 18 Dec (Tala: "change the dodge animation to this"): the dodge clip is now Tala's Mixamo "Dodging" (it replaced
//   the file Dodging_Right.fbx, same name in the Animator). It faces the way she dashes, so the sideways turn
//   is gone (DodgeBodyTurn = 0).
// 21 Dec (Tala: "the dodge animation is playing late"): the dash lasts 0.18 s but the Dodge state played almost
//   the whole 2.2 s clip, and the clip's sideways lunge only comes ~0.5 s in. In Yennefer.controller the Dodge
//   state now starts 15% into the clip (at the lunge), plays at 2.8x (was 2.4x) and leaves after the first
//   lunge (exit time 0.45, was 0.9; blend out 0.12 s). No code change here.

using System.Collections;
using System.Collections.Generic;
using HollowTower.Core;
using UnityEngine;

namespace HollowTower.Player
{
    public class PlayerAnimator : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [Tooltip("How fast (m/s) the walk animation moves at normal playback speed. The walk plays faster when she moves faster.")]
        [SerializeField] private float walkAnimMetersPerSecond = 1.1f;
        [Tooltip("After a cast, she faces the aim for this long, even while walking.")]
        [SerializeField] private float castFaceTime = 0.6f;
        [Tooltip("How fast she turns (degrees per second). 540 = a full turn-around in a third of a second.")]
        [SerializeField] private float turnDegreesPerSecond = 540f;
        [Tooltip("A hit that takes this share of max health (or more) plays the stagger animation.")]
        [SerializeField] private float bigHitFraction = 0.15f;
        [Tooltip("Seconds she can't move while getting up in the Cell.")]
        [SerializeField] private float getUpLock = 2.3f;

        private CharacterController controller;
        private PlayerController player;
        private Health health;
        private SpellCaster caster;
        private DeliveryAbility delivery;
        private ChainReactionAbility chain;
        private readonly HashSet<int> has = new HashSet<int>();
        private float speed, forward, lastCastTime = -10f;
        private Transform visual;
        private Vector3 faceDir = Vector3.forward;

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int ForwardId = Animator.StringToHash("Forward");
        private static readonly int DodgeId = Animator.StringToHash("Dodge");
        // 18 Dec: how much her body turns away from the dash direction while dodging (was -90 for the old sidestep).
        private const float DodgeBodyTurn = 0f;
        private static readonly int HitId = Animator.StringToHash("Hit");
        private static readonly int DieId = Animator.StringToHash("Die");
        private static readonly int GetUpId = Animator.StringToHash("GetUp");
        private static readonly int CastId = Animator.StringToHash("Cast");
        private static readonly int BigCastId = Animator.StringToHash("BigCast");
        private static readonly int QCastId = Animator.StringToHash("QCast");
        private static readonly int WalkRateId = Animator.StringToHash("WalkRate");
        private static readonly int ChoosingId = Animator.StringToHash("Choosing");

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            player = GetComponent<PlayerController>();
            health = GetComponent<Health>();
            caster = GetComponent<SpellCaster>();
            delivery = GetComponent<DeliveryAbility>();
            chain = GetComponent<ChainReactionAbility>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator != null)
            {
                foreach (var p in animator.parameters) has.Add(p.nameHash);
                // the child that holds the model (directly under the player)
                visual = animator.transform;
                while (visual.parent != null && visual.parent != transform) visual = visual.parent;
                if (visual.parent != transform) visual = null;
            }
            faceDir = transform.forward;
        }

        private void OnEnable()
        {
            if (player != null) player.OnDodge += HandleDodge;
            if (health != null) { health.OnDamaged += HandleDamaged; health.OnDied += HandleDied; }
            if (caster != null) caster.OnCast += HandleCast;
            if (delivery != null) delivery.OnUsed += HandleBig;
            if (chain != null) { chain.OnFired += HandleQ; chain.OnFusion += HandleFusion; }
        }

        private void OnDisable()
        {
            if (player != null) player.OnDodge -= HandleDodge;
            if (health != null) { health.OnDamaged -= HandleDamaged; health.OnDied -= HandleDied; }
            if (caster != null) caster.OnCast -= HandleCast;
            if (delivery != null) delivery.OnUsed -= HandleBig;
            if (chain != null) { chain.OnFired -= HandleQ; chain.OnFusion -= HandleFusion; }
        }

        private IEnumerator Start()
        {
            yield return null; // let RunManager settle after the scene load
            bool inCell = HollowTower.Run.RunManager.Exists && HollowTower.Run.RunManager.Instance.InCell;
            if (inCell && has.Contains(GetUpId))
            {
                animator.SetTrigger(GetUpId);
                HollowTower.Audio.Sound.Play("SFX_Player_GetUp");
                if (player != null && player.ControlEnabled)
                {
                    player.ControlEnabled = false;
                    yield return new WaitForSeconds(getUpLock);
                    if (health == null || !health.IsDead) player.ControlEnabled = true;
                }
            }
        }

        private void Update()
        {
            if (animator == null || controller == null) return;
            Vector3 v = controller.velocity; v.y = 0f;
            float k = 1f - Mathf.Exp(-12f * Time.deltaTime);
            speed = Mathf.Lerp(speed, v.magnitude, k);
            float f = v.sqrMagnitude > 0.01f ? Vector3.Dot(v.normalized, faceDir) : 1f;
            forward = Mathf.Lerp(forward, f, k);
            if (has.Contains(SpeedId)) animator.SetFloat(SpeedId, speed);
            if (has.Contains(ForwardId)) animator.SetFloat(ForwardId, forward);
            if (has.Contains(WalkRateId)) animator.SetFloat(WalkRateId, Mathf.Clamp(speed / Mathf.Max(0.1f, walkAnimMetersPerSecond), 0.8f, 2.2f));
            if (has.Contains(ChoosingId))
                animator.SetBool(ChoosingId, (delivery != null && delivery.IsChoosing) || (chain != null && chain.IsChoosing));
        }

        private void LateUpdate()
        {
            if (visual == null) return;
            if (health != null && health.IsDead) { if (player != null) player.MoveScale = 1f; return; }
            bool casting = Time.time - lastCastTime < castFaceTime ||
                           (delivery != null && delivery.IsChoosing) || (chain != null && chain.IsChoosing);
            Vector3 wish = player != null ? player.MoveWish : Vector3.zero; wish.y = 0f;

            if (player != null && player.IsDodging)
            {
                Vector3 d = player.DodgeDirection; d.y = 0f;
                if (d.sqrMagnitude > 0.001f)
                {
                    faceDir = d.normalized; // after the dash she faces where she went
                    Vector3 body = Quaternion.Euler(0f, DodgeBodyTurn, 0f) * faceDir; // 18 Dec: 0 = she faces the dash
                    visual.rotation = Quaternion.LookRotation(body, Vector3.up) * Quaternion.Euler(0f, 180f, 0f);
                    player.MoveScale = 1f;
                    return;
                }
            }

            Vector3 want;
            if (casting) want = transform.forward;              // casting: face the aim
            else if (wish.sqrMagnitude > 0.01f) want = wish.normalized; // pressing a direction: face it
            else want = faceDir;                                // standing: keep facing where she was
            want.y = 0f;
            if (want.sqrMagnitude < 0.001f) return;

            faceDir = Vector3.RotateTowards(faceDir, want.normalized, turnDegreesPerSecond * Mathf.Deg2Rad * Time.deltaTime, 0f);
            faceDir.y = 0f; faceDir.Normalize();
            // the model child is built rotated 180 (the Yennefer prefab faces -Z inside)
            visual.rotation = Quaternion.LookRotation(faceDir, Vector3.up) * Quaternion.Euler(0f, 180f, 0f);

            // Turn first, then walk: she only starts moving once she faces (close to) the new direction.
            if (player != null)
            {
                if (casting || wish.sqrMagnitude < 0.01f) player.MoveScale = 1f;
                else
                {
                    float align = Vector3.Dot(faceDir, wish.normalized);   // 1 = facing it, -1 = opposite
                    player.MoveScale = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 0.95f, align));
                }
            }
        }

        private void OnDestroy() { if (player != null) player.MoveScale = 1f; }

        private void Trig(int id) { lastCastTime = Time.time; if (animator != null && has.Contains(id) && (health == null || !health.IsDead)) animator.SetTrigger(id); }
        private void HandleCast(HollowTower.Spells.SpellPayload p) => Trig(CastId);
        private void HandleBig(HollowTower.Data.DeliveryType t) => Trig(BigCastId);
        private void HandleQ(int targets) => Trig(QCastId);
        private void HandleFusion(HollowTower.Data.ElementData a, HollowTower.Data.ElementData b) => Trig(QCastId);

        private void HandleDodge() { if (has.Contains(DodgeId)) animator.SetTrigger(DodgeId); }

        private void HandleDamaged(float amount, GameObject source)
        {
            if (health == null || health.IsDead || !has.Contains(HitId)) return;
            if (amount >= health.Max * bigHitFraction) animator.SetTrigger(HitId);
        }

        private void HandleDied(GameObject killer)
        {
            if (!has.Contains(DieId)) return;
            animator.speed = 1f;
            animator.SetTrigger(DieId);
        }
    }
}
