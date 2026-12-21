// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 18 Dec (Tala: "in the cutscene we see his side, not his face"): VisualForward (the way his chest really faces,
//   from his shoulders) and HeadPosition, so the cutscene camera can stay in front of his face.
// 18 Dec (Tala: "when he fades and comes back he looks like a 2D character that got folded"): the teleport
//   vanish no longer squeezes him flat. He stays 3D: shrinks evenly a little and sinks, dissolves into a burst
//   of glowing smoke in his element colour, and is hidden once fully gone (and the same in reverse).
// 21 Dec (Tala: "idle animations: the Warden breathes and looks around"): IdleLife() adds slow breathing and a
//   little looking around on top of his clips when he isn't attacking or talking.
//   (Fixed the same day: the head turn added up every frame and made his head spin; see Sway().)
//
// 9 Dec: Moves the Warden's rig in code (the model came rigged but with no animations).
//   - Floats up and down, the tentacles and robe sway, the head looks around a little.
//   - Cast / RaiseArms / Slam / Channel poses for his attacks, Hit flinch, Die (sinks and falls).
//   - The staff is held in his right hand.
//   - SetElementColor tints his glowing parts, a light and an aura of sparks.
// 9 Dec (v2): with an Animator on the model (Tala's Mixamo animations retargeted onto him), the arms,
// spine and head come from those clips; this script still sways the tentacles, floats him, holds the staff,
// and fades him out and in when he teleports (SetVanish).
// Bones are found by name (wizard:arm_upper_rt_..., tentacle..., spine...), so a different
// export of the same model still works.
// 10 Dec: keeps its own link to Warden.controller and plugs it into the Animator if the model's link is
// missing (it went missing once, so none of his animations played).

using System.Collections.Generic;
using HollowTower.Spells;
using UnityEngine;

namespace HollowTower.Enemies.Boss
{
    public class WardenAnimator : MonoBehaviour
    {
        [Tooltip("The model child (the imported FBX).")]
        public Transform model;
        [Tooltip("How high he floats up and down.")]
        public float bobHeight = 0.18f;

        private Vector3 modelBase;
        private Quaternion modelRot;
        private float seed;

        private struct Bone { public Transform t; public Quaternion rest; public float phase; public float amount; }
        private readonly List<Bone> sway = new List<Bone>();
        private readonly List<Bone> spine = new List<Bone>();
        private Transform upperR, upperL, midR, midL, lowerR, lowerL, head;
        private Quaternion upperRRest, upperLRest, midRRest, midLRest, lowerRRest, lowerLRest, headRest;
        private Transform staff, staffEye, weapon;
        private Quaternion staffRel;
        private Vector3 gripLocal;

        // Pose weights (0..1) and timers.
        private float cast, castT, raise, raiseT, slam, slamT, channel, channelT, hit, dying = -1f;

        [Tooltip("Warden.controller. Put back on the model's Animator if that link is missing.")]
        public RuntimeAnimatorController controller;

        private Animator animator;
        private bool unscaled; // true while the game is paused for his talk, so he keeps moving
        private float talk;    // 0..1: hand gestures and nods while he talks (on top of the animation)
        private bool talking;
        private Transform handR, handL;
        private Quaternion handRRest, handLRest;

        /// <summary>18 Dec: the way his chest really faces (from his upper arms), flat. Falls back to transform.forward.</summary>
        public Vector3 VisualForward
        {
            get
            {
                if (upperR == null || upperL == null) return transform.forward;
                Vector3 f = Vector3.Cross(upperR.position - upperL.position, Vector3.up);
                f.y = 0f;
                return f.sqrMagnitude > 0.0001f ? f.normalized : transform.forward;
            }
        }

        /// <summary>18 Dec: where his head really is (or a guess above his feet).</summary>
        public Vector3 HeadPosition => head != null ? head.position : transform.position + Vector3.up * 3.2f;

        /// <summary>Talking gestures in the cutscene: his hands move and his head nods as he speaks.</summary>
        public void SetTalking(bool on)
        {
            talking = on;
            if (animator != null && animator.isActiveAndEnabled) animator.SetBool("Talking", on);
        }
        private float vanish; // 0 = visible, 1 = gone (teleport)
        private Renderer[] renderers;
        private readonly List<(Renderer r, int index)> glowSlots = new List<(Renderer, int)>();
        private MaterialPropertyBlock mpb;
        private Light aura;
        private ParticleSystem auraSparks;
        private ParticleSystem vanishSmoke; // 18 Dec
        private float lastVanish;
        private bool shown = true;
        private Color elementColor = Color.red;

        private void Awake()
        {
            seed = Random.value * 10f;
            if (model == null && transform.childCount > 0) model = transform.GetChild(0);
            if (model == null) { enabled = false; return; }
            modelBase = model.localPosition;
            modelRot = model.localRotation;
            animator = model.GetComponentInChildren<Animator>();
            if (animator != null && animator.runtimeAnimatorController == null && controller != null)
                animator.runtimeAnimatorController = controller; // 10 Dec: the model lost its link
            if (animator != null && animator.runtimeAnimatorController == null) animator = null;

            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("tentacle") || n.Contains("cloth") || n.Contains("robe") || n.Contains("skirt") || n.Contains("cape") || n.Contains("tail"))
                {
                    int part = n.Contains("part03") ? 3 : n.Contains("part02") ? 2 : 1;
                    sway.Add(new Bone { t = t, rest = t.localRotation, phase = Random.value * 6.28f, amount = 4f + part * 3f });
                }
                else if (n.Contains("spine_part") || n.Contains("neck_part"))
                    spine.Add(new Bone { t = t, rest = t.localRotation, phase = 0f, amount = 1f });

                if (n.Contains("arm_upper_rt") && !n.Contains("armmid")) upperR = t;
                else if (n.Contains("arm_upper_lf") && !n.Contains("armmid")) upperL = t;
                else if (n.Contains("armmid_upper_rt")) midR = t;
                else if (n.Contains("armmid_upper_lf")) midL = t;
                else if (n.Contains("arm_lower_rt") && !n.Contains("armmid")) lowerR = t;
                else if (n.Contains("arm_lower_lf") && !n.Contains("armmid")) lowerL = t;
                else if (n.Contains("head_part01")) head = t;
                else if (n.Contains("arm_hand_rt") && !n.Contains("armmid")) handR = t;
                else if (n.Contains("arm_hand_lf") && !n.Contains("armmid")) handL = t;
                else if (n.Contains("basestaff")) staff = t;
                else if (n.Contains("eyestaff")) staffEye = t;
                else if (n.Contains("weapon_part01_rt")) weapon = t;
            }
            if (upperR) upperRRest = upperR.localRotation;
            if (upperL) upperLRest = upperL.localRotation;
            if (midR) midRRest = midR.localRotation;
            if (midL) midLRest = midL.localRotation;
            if (lowerR) lowerRRest = lowerR.localRotation;
            if (lowerL) lowerLRest = lowerL.localRotation;
            if (head) headRest = head.localRotation;
            if (handR) handRRest = handR.localRotation;
            if (handL) handLRest = handL.localRotation;

            if (staff != null && weapon != null)
            {
                // Keep the staff upright (as modelled) and put a point about a third down its length in the hand.
                staffRel = Quaternion.Inverse(transform.rotation) * staff.rotation;
                Vector3 up = staffEye != null ? staffEye.position - staff.position : Vector3.up;
                Vector3 grip = staff.position - up * 0.33f;
                gripLocal = staff.InverseTransformPoint(grip);
            }

            renderers = model.GetComponentsInChildren<Renderer>();
            mpb = new MaterialPropertyBlock();
            foreach (var r in renderers)
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i].IsKeywordEnabled("_EMISSION")) glowSlots.Add((r, i));
            }

            var lg = new GameObject("Element Light");
            lg.transform.SetParent(transform, false);
            lg.transform.localPosition = new Vector3(0f, 4.4f, 1.2f);
            aura = lg.AddComponent<Light>();
            aura.type = LightType.Point; aura.range = 11f; aura.intensity = 3f; aura.shadows = LightShadows.None;

            var ag = new GameObject("Element Aura");
            ag.transform.SetParent(transform, false);
            ag.transform.localPosition = new Vector3(0f, 3.6f, 0f);
            auraSparks = ag.AddComponent<ParticleSystem>();
            auraSparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = auraSparks.main;
            main.loop = true; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.18f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;
            main.gravityModifier = -0.15f;
            var em = auraSparks.emission; em.rateOverTime = 40f;
            var shape = auraSparks.shape; shape.shapeType = ParticleSystemShapeType.Sphere; shape.radius = 2f;
            var pr = ag.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = SpellFX.Additive();
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            auraSparks.Play();

            // 18 Dec: smoke he dissolves into (and comes back out of) when he teleports
            var sg = new GameObject("Vanish Smoke");
            sg.transform.SetParent(transform, false);
            sg.transform.localPosition = new Vector3(0f, 3f, 0f);
            vanishSmoke = sg.AddComponent<ParticleSystem>();
            vanishSmoke.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sm = vanishSmoke.main;
            sm.loop = false; sm.playOnAwake = false;
            sm.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.1f);
            sm.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 2.6f);
            sm.startSize = new ParticleSystem.MinMaxCurve(0.35f, 1.1f);
            sm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.maxParticles = 300;
            sm.gravityModifier = -0.12f;
            var sem = vanishSmoke.emission; sem.rateOverTime = 0f;
            var ssh = vanishSmoke.shape; ssh.shapeType = ParticleSystemShapeType.Sphere; ssh.radius = 1.4f;
            ssh.scale = new Vector3(1f, 2f, 1f); // a body-tall cloud
            var sol = vanishSmoke.sizeOverLifetime; sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.6f));
            var scl = vanishSmoke.colorOverLifetime; scl.enabled = true;
            var sgr = new Gradient();
            sgr.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                        new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.7f, 0.15f), new GradientAlphaKey(0f, 1f) });
            scl.color = sgr;
            var spr = sg.GetComponent<ParticleSystemRenderer>();
            spr.sharedMaterial = SpellFX.Additive();
            spr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            SetElementColor(elementColor);
        }

        // ---------- called by WardenBoss ----------

        public void Cast(float time) { castT = Mathf.Max(castT, time); Trigger("Attack2"); }
        public void RaiseArms(float time) { raiseT = Mathf.Max(raiseT, time); Trigger("Attack"); }
        public void Slam() { slamT = 0.45f; raiseT = 0f; }
        public void Channel(float time) { channelT = Mathf.Max(channelT, time); }
        public void Hit() { hit = 1f; }
        /// <summary>Big stagger (phase 2 roar) and the long cast (element change).</summary>
        public void Stagger() => Trigger("Hit");
        public void BigCast() => Trigger("Cast");
        public void Die() { dying = 0f; if (auraSparks != null) auraSparks.Stop(); Trigger("Die"); }
        /// <summary>0 = visible, 1 = gone. Used when he teleports.</summary>
        public void SetVanish(float v) => vanish = Mathf.Clamp01(v);

        /// <summary>Keep animating while the game is paused (his talk in the cutscene).</summary>
        public void SetUnscaled(bool on)
        {
            unscaled = on;
            if (animator != null) animator.updateMode = on ? AnimatorUpdateMode.UnscaledTime : AnimatorUpdateMode.Normal;
            foreach (var ps in GetComponentsInChildren<ParticleSystem>(true)) { var m = ps.main; m.useUnscaledTime = on; }
            var v = GetComponent<WardenVfx>();
            if (v != null) v.SetUnscaled(on);
        }

        private void Trigger(string name)
        {
            if (animator != null && animator.isActiveAndEnabled) animator.SetTrigger(name);
        }

        public void SetElementColor(Color c)
        {
            elementColor = c;
            if (aura != null) aura.color = c;
            if (auraSparks != null)
            {
                var main = auraSparks.main;
                main.startColor = new ParticleSystem.MinMaxGradient(c, Color.Lerp(c, Color.white, 0.5f));
            }
            if (vanishSmoke != null)
            {
                var sm = vanishSmoke.main;
                sm.startColor = new ParticleSystem.MinMaxGradient(c * 0.8f, Color.Lerp(c, Color.white, 0.3f));
            }
            foreach (var (r, i) in glowSlots)
            {
                if (r == null) continue;
                r.GetPropertyBlock(mpb, i);
                mpb.SetColor("_EmissionColor", c * 2.2f);
                r.SetPropertyBlock(mpb, i);
            }
        }

        // ---------- every frame ----------

        private void LateUpdate()
        {
            float dt = unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
            float t = (unscaled ? Time.unscaledTime : Time.time) + seed;

            castT -= dt; raiseT -= dt; slamT -= dt; channelT -= dt;
            cast = Mathf.MoveTowards(cast, castT > 0f ? 1f : 0f, dt * 6f);
            raise = Mathf.MoveTowards(raise, raiseT > 0f ? 1f : 0f, dt * 3f);
            slam = Mathf.MoveTowards(slam, slamT > 0f ? 1f : 0f, dt * (slamT > 0f ? 14f : 3f));
            channel = Mathf.MoveTowards(channel, channelT > 0f ? 1f : 0f, dt * 3f);
            hit = Mathf.MoveTowards(hit, 0f, dt * 6f);

            if (animator != null && animator.isActiveAndEnabled) animator.SetBool("Channel", channelT > 0f);

            // Float.
            float bob = Mathf.Sin(t * 1.3f) * bobHeight;
            Vector3 lp = modelBase + Vector3.up * (bob + raise * 0.4f - slam * 0.5f);
            if (dying >= 0f)
            {
                dying += dt;
                lp = modelBase + Vector3.down * Mathf.Min(3.5f, dying * dying * 0.9f);
                float tilt = animator != null ? 0.3f : 1f; // the Death clip already falls
                model.localRotation = Quaternion.Euler(Mathf.Min(70f, dying * 35f) * tilt, 0f, Mathf.Sin(dying * 3f) * 6f * tilt) * modelRot;
                if (aura != null) aura.intensity = Mathf.Max(0f, 3f - dying * 1.2f);
            }
            // 18 Dec: teleport vanish stays 3D: shrinks evenly a little and sinks, smoke covers it, then hidden
            float ve = Mathf.SmoothStep(0f, 1f, vanish);
            lp += Vector3.down * ve * 1.2f;
            model.localPosition = lp;
            model.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, ve);
            bool show = vanish < 0.97f;
            if (show != shown && renderers != null)
            {
                foreach (var r in renderers) if (r != null) r.enabled = show;
                shown = show;
            }
            float dv = Mathf.Abs(vanish - lastVanish);
            if (dv > 0.001f && vanishSmoke != null) vanishSmoke.Emit(Mathf.Clamp(Mathf.CeilToInt(dv * 120f), 1, 40));
            lastVanish = vanish;

            // Tentacles, robe, tail sway.
            foreach (var b in sway)
            {
                if (b.t == null) continue;
                float a = b.amount * (1f + channel * 0.8f + slam * 1.5f);
                b.t.localRotation = b.rest * Quaternion.Euler(Mathf.Sin(t * 1.7f + b.phase) * a, Mathf.Sin(t * 1.1f + b.phase * 0.7f) * a * 0.5f, Mathf.Cos(t * 1.4f + b.phase) * a);
            }

            bool animated = animator != null && animator.isActiveAndEnabled;
            Vector3 right = transform.right;
            if (!animated) { ProceduralBody(t, right); }
            talk = Mathf.MoveTowards(talk, talking ? 1f : 0f, dt * 2f);
            if (animated) IdleLife(t, right); // 21 Dec
            if (!animated && handL != null) handL.localRotation = handLRest; // no Animator: don't let the gesture add up
            if (talk > 0f && !animated) TalkGestures(t, right); // with the Animator, the Talk clip does it

            // Staff in the right hand.
            if (staff != null && weapon != null)
            {
                staff.rotation = transform.rotation * staffRel * Quaternion.AngleAxis(-cast * 25f, Vector3.right);
                staff.position = weapon.position - staff.TransformVector(gripLocal);
            }

            if (aura != null && dying < 0f) aura.intensity = (2.5f + channel * 2.5f + Mathf.Sin(t * 5f) * 0.4f) * (1f - vanish);
        }

        // Added on top of whatever the arms are doing: the left hand opens out and points, the right
        // (staff) hand turns a little, the forearms rise and fall, and the head nods with the words.
        private void TalkGestures(float t, Vector3 right)
        {
            Vector3 fwd = transform.forward;
            float k = talk;
            float g1 = Mathf.Sin(t * 2.1f) * 0.6f + Mathf.Sin(t * 3.7f + 1f) * 0.4f; // uneven, like speech
            float g2 = Mathf.Sin(t * 1.6f + 2f) * 0.7f + Mathf.Sin(t * 4.3f) * 0.3f;
            if (upperL != null) upperL.rotation = Quaternion.AngleAxis(-(18f + g1 * 14f) * k, right) * Quaternion.AngleAxis(-(10f + g2 * 8f) * k, fwd) * upperL.rotation;
            if (lowerL != null) lowerL.rotation = Quaternion.AngleAxis(-(25f + g2 * 20f) * k, right) * lowerL.rotation;
            if (handL != null) handL.rotation = Quaternion.AngleAxis(g1 * 25f * k, fwd) * handL.rotation;
            if (upperR != null) upperR.rotation = Quaternion.AngleAxis(-(g2 * 8f) * k, right) * upperR.rotation;
            if (lowerR != null) lowerR.rotation = Quaternion.AngleAxis(-(10f + g1 * 10f) * k, right) * lowerR.rotation;
            if (head != null) head.rotation = Quaternion.AngleAxis(Mathf.Sin(t * 3.1f) * 5f * k, right) * Quaternion.AngleAxis(Mathf.Sin(t * 0.9f) * 6f * k, Vector3.up) * head.rotation;
        }

        /// <summary>21 Dec: on top of his clips: slow breathing in the spine and the head looking around a little.
        /// Fades out while he casts, raises his arms, slams, channels, talks, vanishes or dies.</summary>
        private void IdleLife(float t, Vector3 right)
        {
            float k = (1f - cast) * (1f - raise) * (1f - slam) * (1f - channel) * (1f - talk) * (1f - vanish) * (dying < 0f ? 1f : 0f);
            float breathe = Mathf.Sin(t * 1.1f);
            foreach (var b in spine)
                if (b.t != null) Sway(b.t, Quaternion.AngleAxis(breathe * 1.8f * k, right));
            if (head != null)
            {
                float look = Mathf.Sin(t * 0.33f) * 0.7f + Mathf.Sin(t * 0.71f + 1.3f) * 0.3f; // slow, uneven
                Sway(head, Quaternion.AngleAxis(look * 16f * k, Vector3.up)
                         * Quaternion.AngleAxis((Mathf.Sin(t * 0.5f) * 4f - breathe * 1.5f) * k, right));
            }
        }

        // 21 Dec (fix: "his head spins"): his clips don't re-pose the head every frame, so turning it on top of last
        // frame's turn added up into a spin. Sway() remembers the clean pose: if nothing re-posed the bone since we
        // last touched it, it starts again from that clean pose, so the sway never builds up.
        private readonly Dictionary<Transform, (Quaternion clean, Quaternion set)> idlePose = new Dictionary<Transform, (Quaternion, Quaternion)>();
        private void Sway(Transform bone, Quaternion worldOffset)
        {
            if (idlePose.TryGetValue(bone, out var p) && bone.localRotation == p.set) bone.localRotation = p.clean;
            Quaternion clean = bone.localRotation;
            bone.rotation = worldOffset * bone.rotation;
            idlePose[bone] = (clean, bone.localRotation);
        }

        private void ProceduralBody(float t, Vector3 right)
        {
            // Breathing and leaning back when hit or slamming forward.
            foreach (var b in spine)
            {
                if (b.t == null) continue;
                b.t.localRotation = b.rest;
                float lean = Mathf.Sin(t * 1.3f) * 1.2f - hit * 6f + slam * 7f - raise * 4f;
                b.t.rotation = Quaternion.AngleAxis(lean, right) * b.t.rotation;
            }
            if (head != null)
            {
                head.localRotation = headRest;
                head.rotation = Quaternion.AngleAxis(Mathf.Sin(t * 0.6f) * 8f, Vector3.up) * head.rotation;
            }

            // Arms (world axes: "right" pitches the arm forward/back, "forward" swings it out to the side).
            ArmPose(upperR, upperRRest, +1f, 1f);
            ArmPose(upperL, upperLRest, -1f, 1f);
            ArmPose(midR, midRRest, +1f, 0.7f);
            ArmPose(midL, midLRest, -1f, 0.7f);
            if (lowerR) { lowerR.localRotation = lowerRRest; lowerR.rotation = Quaternion.AngleAxis(-cast * 35f - raise * 20f, right) * lowerR.rotation; }
            if (lowerL) { lowerL.localRotation = lowerLRest; lowerL.rotation = Quaternion.AngleAxis(-raise * 20f, right) * lowerL.rotation; }
        }

        private void ArmPose(Transform b, Quaternion rest, float side, float k)
        {
            if (b == null) return;
            b.localRotation = rest;
            Vector3 right = transform.right, fwd = transform.forward;
            float idle = Mathf.Sin(Time.time * 1.3f + seed + side) * 3f;
            // Forward/up: cast lifts the right arms most; raise and channel lift both.
            float pitch = -(raise * 70f + channel * 25f + (side > 0f ? cast * 55f : cast * 15f)) * k + slam * 40f * k + idle;
            // Out to the side: channel spreads the arms wide.
            float spread = side * (channel * 35f + raise * 10f) * k - side * slam * 10f;
            b.rotation = Quaternion.AngleAxis(spread, fwd) * Quaternion.AngleAxis(pitch, right) * b.rotation;
        }
    }
}
