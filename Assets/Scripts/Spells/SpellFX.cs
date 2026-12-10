// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Extra "juice" on top of the Hovl effects (1 Dec, VFX upgrade):
//   Flash    - a short point light so hits light up the floor and walls.
//   Sparks   - a burst of glowing particles made in code (no prefab needed).
//   Shards   - heavier pieces that fall with gravity (ice breaking).
//   Shake    - camera shake (TopDownCamera reads CameraShake.Offset).
//   Reaction - Shatter / Overload / Charged Freeze each get their own big effect.
// Bloom: if the scene has no post-processing Volume, a soft Bloom + Vignette volume is added
// at runtime so the glowing effects actually glow. A Volume you add yourself is never touched.
// All sizes are in the "Tuning" numbers below.
// 10 Dec (Tala: lag after the ice E): if the same reaction happens again within 0.2 s (many fast hits), a lighter
//   version plays (no extra light, fewer shards and sparks). The first one still gets the full effect.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HollowTower.Spells
{
    public static class SpellFX
    {
        // Tuning
        public const float HitShake = 0.06f, ExplodeShake = 0.18f, ReactionShake = 0.32f, FusionShake = 0.45f;

        private static Material additive;
        private static readonly Dictionary<Color, Material> trailCache = new Dictionary<Color, Material>();

        // ---------- Light flash ----------
        public static void Flash(Vector3 pos, Color color, float intensity, float range, float time)
        {
            var go = new GameObject("FX Flash");
            go.transform.position = pos + Vector3.up * 0.4f;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = range;
            l.intensity = intensity;
            l.shadows = LightShadows.None;
            go.AddComponent<FadeLight>().Init(intensity, time);
        }

        // ---------- Particle bursts ----------
        public static void Sparks(Vector3 pos, Color color, int count, float speed, float size, float life, float gravity = 0f, bool stretch = true)
        {
            var go = new GameObject("FX Sparks");
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.2f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.5f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.6f));
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = count + 10;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.15f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 0.3f), new GradientColorKey(color, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));

            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.drag = 2.5f;

            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Additive();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (stretch)
            {
                r.renderMode = ParticleSystemRenderMode.Stretch;
                r.velocityScale = 0.06f;
                r.lengthScale = 1.5f;
            }

            ps.Play();
            Object.Destroy(go, life + 0.5f);
        }

        /// <summary>Pieces that fly out and fall (ice shards, rubble).</summary>
        public static void Shards(Vector3 pos, Color color, int count, float speed, float size)
        {
            for (int i = 0; i < count; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(go.GetComponent<Collider>());
                go.name = "FX Shard";
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = SpellVisuals.GlowMaterial(color);
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.transform.position = pos + Random.insideUnitSphere * 0.3f;
                go.transform.rotation = Random.rotation;
                float s = size * Random.Range(0.5f, 1.2f);
                go.transform.localScale = new Vector3(s * 0.35f, s, s * 0.35f);
                Vector3 v = Random.onUnitSphere; v.y = Mathf.Abs(v.y) * 1.2f + 0.3f;
                go.AddComponent<FlyingShard>().Init(v.normalized * speed * Random.Range(0.6f, 1.1f), 0.8f);
            }
        }

        // ---------- Camera shake ----------
        public static void Shake(float amount) => CameraShake.Add(amount);

        // ---------- Composite effects ----------
        /// <summary>A normal spell hit.</summary>
        public static void Hit(Vector3 pos, Color color, bool big)
        {
            Flash(pos, color, big ? 6f : 3f, big ? 7f : 4f, big ? 0.35f : 0.18f);
            Sparks(pos, color, big ? 40 : 14, big ? 11f : 7f, big ? 0.22f : 0.14f, big ? 0.6f : 0.35f, 0.4f);
            Shake(big ? ExplodeShake : HitShake);
        }

        private static readonly Dictionary<ReactionType, float> lastReaction = new Dictionary<ReactionType, float>();

        public static void Reaction(ReactionType type, Vector3 pos, float radius)
        {
            Vector3 ground = SpellVisuals.GroundBelow(pos);
            // 10 Dec: a burst of the same reaction plays a light version after the first one.
            bool again = lastReaction.TryGetValue(type, out float last) && Time.unscaledTime - last < 0.2f;
            lastReaction[type] = Time.unscaledTime;
            if (again)
            {
                Color c = type == ReactionType.Shatter ? new Color(0.75f, 0.95f, 1f)
                        : type == ReactionType.Overload ? new Color(1f, 0.55f, 0.15f) : new Color(0.6f, 0.7f, 1f);
                if (type == ReactionType.Shatter) Shards(pos, c, 4, 6f, 0.35f);
                Sparks(pos, c, 18, 10f, 0.2f, 0.5f, 0.6f);
                return;
            }
            switch (type)
            {
                case ReactionType.Shatter:
                {
                    var ice = new Color(0.55f, 0.85f, 1f);
                    Flash(pos, ice, 10f, 9f, 0.4f);
                    Shards(pos, new Color(0.75f, 0.95f, 1f), 14, 8f, 0.45f);
                    Sparks(pos, ice, 60, 14f, 0.25f, 0.7f, 0.8f);
                    Sparks(pos, Color.white, 20, 4f, 0.6f, 0.35f, 0f, false);
                    SpellVisuals.Ring(ground, ice, 2.2f);
                    Shake(ReactionShake);
                    break;
                }
                case ReactionType.Overload:
                {
                    var fire = new Color(1f, 0.55f, 0.15f);
                    var volt = new Color(0.95f, 0.5f, 1f);
                    Flash(pos, fire, 14f, Mathf.Max(8f, radius * 3f), 0.5f);
                    Sparks(pos, fire, 70, 18f, 0.3f, 0.8f, 0.5f);
                    Sparks(pos, volt, 40, 22f, 0.18f, 0.5f);
                    Sparks(pos, new Color(1f, 0.85f, 0.5f), 18, 3f, 1.1f, 0.4f, 0f, false); // fireball core
                    SpellVisuals.Ring(ground, fire, radius);
                    SpellVisuals.Ring(ground + Vector3.up * 0.02f, volt, radius * 0.6f);
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 d = Quaternion.Euler(0f, i * 72f + Random.Range(-20f, 20f), 0f) * Vector3.forward;
                        SpellVisuals.ChainArc(pos, pos + d * radius + Vector3.up * Random.Range(-0.3f, 0.5f), volt);
                    }
                    Shake(ReactionShake * 1.4f);
                    break;
                }
                case ReactionType.ChargedFreeze:
                {
                    var c = new Color(0.6f, 0.7f, 1f);
                    var volt = new Color(0.85f, 0.6f, 1f);
                    Flash(pos, c, 9f, 7f, 0.45f);
                    Sparks(pos, c, 45, 9f, 0.2f, 0.9f, -0.2f); // drifts up
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 d = Random.onUnitSphere; d.y = Mathf.Abs(d.y);
                        SpellVisuals.ChainArc(pos, pos + d * 1.8f, volt);
                    }
                    SpellVisuals.Ring(ground, c, 1.6f);
                    Shake(ReactionShake * 0.8f);
                    break;
                }
            }
        }

        // ---------- Bloom ----------
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (_, __) => EnsureBloom();
            EnsureBloom();
        }

        private static void EnsureBloom()
        {
            var cam = Camera.main;
            if (cam != null)
            {
                var data = cam.GetComponent<UniversalAdditionalCameraData>();
                if (data != null) data.renderPostProcessing = true;
            }
            if (Object.FindAnyObjectByType<Volume>() != null) return; // the scene has its own
            var go = new GameObject("FX Bloom Volume (runtime)");
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = -10f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(1.1f);
            bloom.scatter.Override(0.65f);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.28f);
            vig.smoothness.Override(0.45f);
            vol.sharedProfile = profile;
        }

        internal static Material Additive()
        {
            if (additive != null) return additive;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            additive = new Material(shader) { name = "FX Additive" };
            if (shader.name.Contains("Particles"))
            {
                additive.SetFloat("_Surface", 1f);     // transparent
                additive.SetFloat("_Blend", 2f);       // additive
                additive.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                additive.SetInt("_DstBlend", (int)BlendMode.One);
                additive.SetInt("_ZWrite", 0);
                additive.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                additive.EnableKeyword("_BLENDMODE_ADD");
                additive.renderQueue = 3100;
            }
            var tex = HollowTower.UI.MainMenuAnimator.Soft;
            if (tex != null) additive.mainTexture = tex.texture;
            return additive;
        }

        // ---------- helpers ----------
        private class FadeLight : MonoBehaviour
        {
            private Light l; private float start, time, t;
            public void Init(float intensity, float duration) { l = GetComponent<Light>(); start = intensity; time = Mathf.Max(0.05f, duration); }
            private void Update()
            {
                t += Time.deltaTime;
                float k = 1f - t / time;
                if (k <= 0f) { Destroy(gameObject); return; }
                l.intensity = start * k * k;
            }
        }

        private class FlyingShard : MonoBehaviour
        {
            private Vector3 v, spin; private float life, t; private Vector3 scale0;
            public void Init(Vector3 velocity, float lifetime) { v = velocity; life = lifetime; spin = Random.insideUnitSphere * 720f; scale0 = transform.localScale; }
            private void Update()
            {
                t += Time.deltaTime;
                v += Physics.gravity * 1.5f * Time.deltaTime;
                transform.position += v * Time.deltaTime;
                transform.Rotate(spin * Time.deltaTime, Space.World);
                float k = 1f - t / life;
                if (k <= 0f) { Destroy(gameObject); return; }
                transform.localScale = scale0 * Mathf.Min(1f, k * 2f);
            }
        }
    }

    /// <summary>Simple trauma-based camera shake. TopDownCamera adds Offset every frame.</summary>
    public static class CameraShake
    {
        private static float trauma;
        private static int lastFrame = -1;
        private static Vector3 offset;
        public static float Strength = 1f; // 0 = off (could go in Settings later)

        public static void Add(float amount) => trauma = Mathf.Clamp01(trauma + amount);

        public static Vector3 Offset
        {
            get
            {
                if (lastFrame == Time.frameCount) return offset;
                lastFrame = Time.frameCount;
                trauma = Mathf.Max(0f, trauma - Time.unscaledDeltaTime * 1.6f);
                float s = trauma * trauma * 0.6f * Strength;
                float t = Time.unscaledTime * 28f;
                offset = new Vector3(Mathf.PerlinNoise(t, 0.1f) - 0.5f, Mathf.PerlinNoise(0.3f, t) - 0.5f, Mathf.PerlinNoise(t, t) - 0.5f) * 2f * s;
                return offset;
            }
        }
    }
}
