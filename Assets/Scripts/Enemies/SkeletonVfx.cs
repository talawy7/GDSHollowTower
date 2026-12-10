// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 10 Dec (Tala: "add vfx effects to the enemies"): effects for the skeletons. Added by SkeletonEnemy on its own,
// so nothing has to be placed. Each kind has its own colour (Brute bone-orange, Warrior red, Knight gold,
// Archer green, Mage purple, King bright gold).
//   - Spawn: dark smoke, bone bits and a flash where it appears.
//   - Eyes: a small glow in the skull with embers drifting up.
//   - Special attack warning: the weapon hand glows and sparks gather on it.
//   - Leap / charge: a glowing trail behind it.
//   - Hit: bone chips fly off.   Death: bones burst, dust, and a small soul wisp rises.
// The eye light is small (only the skull) so the bones keep their own colour.
// Uses the same particle helpers as the spells (SpellFX), so it costs very little.

using HollowTower.Spells;
using UnityEngine;

namespace HollowTower.Enemies
{
    public class SkeletonVfx : MonoBehaviour
    {
        public Color color = new Color(1f, 0.6f, 0.25f);

        private static readonly Color Bone = new Color(0.92f, 0.88f, 0.78f);

        private Transform head, hand;
        private Light eyeLight, handLight;
        private TrailRenderer trail;
        private float emberT, chargeGlow, chargeLeft;

        public static Color ColorFor(SkeletonKind k) => k switch
        {
            SkeletonKind.Brute => new Color(1f, 0.55f, 0.2f),
            SkeletonKind.Warrior => new Color(1f, 0.22f, 0.18f),
            SkeletonKind.Knight => new Color(1f, 0.78f, 0.3f),
            SkeletonKind.Archer => new Color(0.45f, 1f, 0.45f),
            SkeletonKind.Mage => new Color(0.65f, 0.35f, 1f),
            _ => new Color(1f, 0.85f, 0.35f), // King
        };

        private void Start()
        {
            var anim = GetComponentInChildren<Animator>();
            if (anim != null && anim.isHuman)
            {
                head = anim.GetBoneTransform(HumanBodyBones.Head);
                hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            }

            if (head != null)
            {
                var lg = new GameObject("EyeGlow");
                lg.transform.SetParent(head, false);
                lg.transform.position = head.position + transform.forward * 0.12f + Vector3.up * 0.05f;
                eyeLight = lg.AddComponent<Light>();
                eyeLight.type = LightType.Point;
                eyeLight.color = color;
                eyeLight.range = 0.55f;
                eyeLight.intensity = 1.2f;
                eyeLight.shadows = LightShadows.None;
            }
            if (hand != null)
            {
                var hg = new GameObject("HandGlow");
                hg.transform.SetParent(hand, false);
                handLight = hg.AddComponent<Light>();
                handLight.type = LightType.Point;
                handLight.color = color;
                handLight.range = 3f;
                handLight.intensity = 0f;
                handLight.shadows = LightShadows.None;
                handLight.enabled = false;
            }

            trail = gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.35f;
            trail.minVertexDistance = 0.1f;
            trail.widthMultiplier = 1.1f;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.material = SpellFX.Additive();
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                      new[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = g;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.emitting = false;

            SpawnBurst();
        }

        private void Update()
        {
            // Embers drifting up from the eyes.
            if (head != null)
            {
                emberT -= Time.deltaTime;
                if (emberT <= 0f)
                {
                    emberT = Random.Range(0.35f, 0.7f);
                    SpellFX.Sparks(head.position + transform.forward * 0.1f, color, 2, 0.4f, 0.05f, 0.7f, -0.4f, false);
                }
                if (eyeLight != null) eyeLight.intensity = 1.1f + Mathf.Sin(Time.time * 5f + transform.position.x) * 0.25f;
            }

            // Special attack warning: the hand glows brighter and brighter.
            if (chargeLeft > 0f && handLight != null)
            {
                chargeLeft -= Time.deltaTime;
                chargeGlow = Mathf.Min(1f, chargeGlow + Time.deltaTime * 2f);
                handLight.enabled = true;
                handLight.intensity = 6f * chargeGlow + Mathf.Sin(Time.time * 25f) * 0.8f;
                if (Random.value < 0.4f)
                {
                    Vector3 from = hand.position + Random.onUnitSphere * 0.6f;
                    SpellFX.Sparks(from, color, 2, 1.2f, 0.06f, 0.35f, 0f);
                }
                if (chargeLeft <= 0f) StopCharge();
            }
        }

        // ---------- called by SkeletonEnemy ----------

        public void SpawnBurst()
        {
            Vector3 p = transform.position;
            SpellFX.Sparks(p + Vector3.up * 0.4f, color * 0.55f, 24, 2.5f, 0.4f, 1.1f, -0.3f, false); // glowing mist (additive: dark colours would not show)
            SpellFX.Shards(p + Vector3.up * 0.3f, Bone, 8, 4f, 0.1f);
            SpellFX.Flash(p + Vector3.up, color, 3f, 5f, 0.35f);
            SpellVisuals.Ring(SpellVisuals.GroundBelow(p + Vector3.up), color, 1.4f);
        }

        /// <summary>The weapon hand glows for this long (the warning before a special attack).</summary>
        public void Charge(float seconds)
        {
            chargeLeft = Mathf.Max(chargeLeft, seconds);
            chargeGlow = 0f;
        }

        public void StopCharge()
        {
            chargeLeft = 0f;
            chargeGlow = 0f;
            if (handLight != null) { handLight.intensity = 0f; handLight.enabled = false; }
        }

        public void Trail(bool on)
        {
            if (trail == null) return;
            if (on) trail.Clear();
            trail.emitting = on;
        }

        public void Hit()
        {
            Vector3 p = transform.position + Vector3.up * 1.2f;
            SpellFX.Shards(p, Bone, 4, 3f, 0.07f);
            SpellFX.Sparks(p, Bone, 6, 3f, 0.06f, 0.3f, 2f);
        }

        public void Death()
        {
            StopCharge();
            Trail(false);
            Vector3 p = transform.position + Vector3.up;
            SpellFX.Shards(p, Bone, 14, 5f, 0.12f);
            SpellFX.Sparks(transform.position + Vector3.up * 0.3f, color * 0.45f, 20, 2f, 0.45f, 1.2f, -0.2f, false);
            SpellFX.Flash(p, color, 2.5f, 4f, 0.4f);
            if (eyeLight != null) eyeLight.enabled = false;
            var wisp = new GameObject("SoulWisp");
            wisp.transform.position = transform.position + Vector3.up * 1.4f;
            wisp.AddComponent<SoulWisp>().Init(color);
        }

        /// <summary>A small light that floats up and fades (the skeleton's soul leaving).</summary>
        private class SoulWisp : MonoBehaviour
        {
            private Light l; private float t; private Color c;

            public void Init(Color color)
            {
                c = color;
                l = gameObject.AddComponent<Light>();
                l.type = LightType.Point; l.color = c; l.range = 3f; l.intensity = 4f; l.shadows = LightShadows.None;
            }

            private void Update()
            {
                t += Time.deltaTime;
                transform.position += Vector3.up * (1.2f * Time.deltaTime) + new Vector3(Mathf.Sin(t * 6f), 0f, Mathf.Cos(t * 5f)) * (0.4f * Time.deltaTime);
                l.intensity = Mathf.Lerp(4f, 0f, t / 1.6f);
                if (Random.value < 0.5f) SpellFX.Sparks(transform.position, c, 2, 0.3f, 0.08f, 0.6f, -0.5f, false);
                if (t > 1.6f) Destroy(gameObject);
            }
        }
    }
}
