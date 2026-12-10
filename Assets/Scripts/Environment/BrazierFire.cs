// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: the fire on top of the Fire Pillar (brazier): flame, rising embers and a warm flickering light.
// Built when the game starts, so the prefab stays light. Move "Fire Height" if the bowl is elsewhere.
// 9 Dec: "Spirit Fire" makes it the blue-teal fire from Tala's plaza concept.
// 11 Dec: "Custom Colours": any flame colour (Floor 4's green and pink torches). Fires without it don't change.

using HollowTower.Spells;
using UnityEngine;

namespace HollowTower.Environment
{
    public class BrazierFire : MonoBehaviour
    {
        public float fireHeight = 2.25f;
        public float size = 1f;
        public Color lightColor = new Color(1f, 0.55f, 0.2f);
        public float lightIntensity = 3.5f;
        public float lightRange = 8f;
        [Tooltip("Blue-teal spirit fire instead of orange fire.")]
        public bool spiritFire;
        [Tooltip("Use the two colours below for the flame, embers and light (wins over Spirit Fire).")]
        public bool customColors;
        [Tooltip("Flame core / light colour.")]
        public Color flameColor = new Color(0.45f, 1f, 0.55f);
        [Tooltip("Flame tip colour.")]
        public Color flameTipColor = new Color(0.1f, 0.6f, 0.25f);

        private Light glow;
        private float seed;

        private void Start()
        {
            seed = Random.value * 50f;
            var at = new GameObject("Fire").transform;
            at.SetParent(transform, false);
            at.localPosition = Vector3.up * fireHeight;

            Flame(at);
            Embers(at);

            var lg = new GameObject("Fire Light");
            lg.transform.SetParent(at, false);
            lg.transform.localPosition = Vector3.up * 0.6f;
            glow = lg.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = customColors ? flameColor : spiritFire ? new Color(0.3f, 0.85f, 1f) : lightColor;
            glow.range = lightRange;
            glow.intensity = lightIntensity;
            glow.shadows = LightShadows.None;
        }

        private void Update()
        {
            if (glow == null) return;
            float t = Time.time * 8f + seed;
            glow.intensity = lightIntensity * (0.75f + Mathf.PerlinNoise(t, 0.3f) * 0.5f);
        }

        private ParticleSystem Make(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = SpellFX.Additive();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        private void Flame(Transform at)
        {
            var ps = Make(at, "Flame");
            var main = ps.main;
            main.loop = true; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.8f * size, 1.8f * size);
            main.startSize = new ParticleSystem.MinMaxCurve(0.35f * size, 0.75f * size);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;
            var em = ps.emission; em.rateOverTime = 55f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 12f; shape.radius = 0.22f * size;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(customColors
                    ? new[] { new GradientColorKey(Color.Lerp(flameColor, Color.white, 0.6f), 0f), new GradientColorKey(flameColor, 0.35f),
                              new GradientColorKey(flameTipColor, 1f) }
                    : spiritFire
                    ? new[] { new GradientColorKey(new Color(0.85f, 1f, 1f), 0f), new GradientColorKey(new Color(0.25f, 0.85f, 1f), 0.35f),
                              new GradientColorKey(new Color(0.1f, 0.35f, 0.9f), 1f) }
                    : new[] { new GradientColorKey(new Color(1f, 0.95f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.55f, 0.12f), 0.35f),
                              new GradientColorKey(new Color(0.9f, 0.15f, 0.05f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.12f), new GradientAlphaKey(0.5f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.15f));
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 1.5f; noise.scrollSpeed = 1f;
            ps.Play();
        }

        private void Embers(Transform at)
        {
            var ps = Make(at, "Embers");
            var main = ps.main;
            main.loop = true; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.startColor = customColors
                ? new ParticleSystem.MinMaxGradient(Color.Lerp(flameColor, Color.white, 0.4f), flameColor)
                : spiritFire
                ? new ParticleSystem.MinMaxGradient(new Color(0.6f, 1f, 1f), new Color(0.2f, 0.6f, 1f))
                : new ParticleSystem.MinMaxGradient(new Color(1f, 0.7f, 0.25f), new Color(1f, 0.3f, 0.08f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 80;
            var em = ps.emission; em.rateOverTime = 12f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 25f; shape.radius = 0.25f * size;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.8f; noise.frequency = 0.8f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            ps.Play();
        }
    }
}
