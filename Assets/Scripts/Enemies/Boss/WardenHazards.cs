// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: Ground hazards for the Warden fight.
//   WardenHazardZone : burning ground left by Fire slams (hurts while you stand in it).
//   WardenInkFlood   : "Rising Ink". Glowing safe circles appear first, then dark ink rises over the
//                      arena and hurts you unless you stand in a safe circle; then it drains away.
// 18 Dec (Tala, Hovl "Acid Puddle" look): both hazards get WardenPuddleFx: glowing streaks, bubbles that swell
//   and pop, and drifting flecks. Rising Ink uses his element's colour, fire patches orange. Damage unchanged.

using System.Collections.Generic;
using HollowTower.Spells;
using UnityEngine;

namespace HollowTower.Enemies.Boss
{
    public class WardenHazardZone : MonoBehaviour
    {
        public enum Kind { Burn }

        private WardenBoss boss;
        private float radius, life, maxLife, dps;
        private Color color;
        private Transform disc;
        private ParticleSystem flames;
        private Light glow;
        private WardenPuddleFx puddle; // 18 Dec

        public void Init(WardenBoss owner, float r, float seconds, float damagePerSecond, Color c, Kind kind)
        {
            boss = owner; radius = r; life = maxLife = seconds; dps = damagePerSecond; color = c;

            var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(d.GetComponent<Collider>());
            d.name = "Burn Disc";
            d.transform.SetParent(transform, false);
            d.transform.localPosition = Vector3.up * 0.04f;
            d.transform.localScale = new Vector3(r * 2f, 0.01f, r * 2f);
            var mr = d.GetComponent<MeshRenderer>();
            mr.sharedMaterial = SpellVisuals.UnlitMaterial(new Color(0.35f, 0.07f, 0.02f));
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            disc = d.transform;

            var go = new GameObject("Flames");
            go.transform.SetParent(transform, false);
            flames = go.AddComponent<ParticleSystem>();
            flames.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = flames.main;
            main.loop = true; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.75f, 0.3f), c);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 150;
            var em = flames.emission; em.rateOverTime = 18f * r;
            var shape = flames.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = r * 0.9f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var col = flames.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(c, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.2f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r2 = go.GetComponent<ParticleSystemRenderer>();
            r2.sharedMaterial = SpellFX.Additive();
            r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flames.Play();

            var lg = new GameObject("Glow");
            lg.transform.SetParent(transform, false);
            lg.transform.localPosition = Vector3.up * 0.8f;
            glow = lg.AddComponent<Light>();
            glow.type = LightType.Point; glow.color = c; glow.range = r * 2.5f; glow.intensity = 2.5f; glow.shadows = LightShadows.None;

            puddle = WardenPuddleFx.Create(transform, transform.position + Vector3.up * 0.05f, r, c); // 18 Dec
        }

        private void Update()
        {
            life -= Time.deltaTime;
            if (boss != null && life > 0f) boss.ZoneTick(transform.position, radius, dps, Time.deltaTime);
            float k = Mathf.Clamp01(life / Mathf.Min(1f, maxLife));
            if (glow != null) glow.intensity = 2.5f * k * (0.8f + 0.2f * Mathf.PerlinNoise(Time.time * 8f, radius));
            if (disc != null) disc.localScale = new Vector3(radius * 2f * (0.6f + 0.4f * k), 0.01f, radius * 2f * (0.6f + 0.4f * k));
            if (puddle != null) puddle.SetLevel(life > 0f ? k : 0f); // 18 Dec
            if (life <= 0f)
            {
                if (flames != null) flames.Stop();
                Destroy(gameObject, 0.8f);
                enabled = false;
            }
        }
    }

    public class WardenInkFlood : MonoBehaviour
    {
        public bool Finished { get; private set; }

        private WardenBoss boss;
        private float radius, safeRadius, warnTime, floodTime, t;
        private List<Vector3> spots;
        private Transform ink;
        private readonly List<Transform> safeDiscs = new List<Transform>();
        private readonly List<Light> safeLights = new List<Light>();
        private ParticleSystem bubbles;
        private WardenPuddleFx puddle; // 18 Dec

        private static readonly Color InkColor = new Color(0.07f, 0.02f, 0.09f);
        private static readonly Color SafeColor = new Color(0.35f, 1f, 0.85f);

        public void Init(WardenBoss owner, float arenaRadius, List<Vector3> safeSpots, float safeR, Color element, float warn, float flood)
        {
            boss = owner; radius = arenaRadius; spots = safeSpots; safeRadius = safeR; warnTime = warn; floodTime = flood;

            // The ink: a big dark disc that rises out of the floor.
            var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(d.GetComponent<Collider>());
            d.name = "Ink";
            d.transform.SetParent(transform, false);
            d.transform.localScale = new Vector3(radius * 2f, 0.01f, radius * 2f);
            d.transform.localPosition = Vector3.down * 0.3f;
            var mr = d.GetComponent<MeshRenderer>();
            mr.sharedMaterial = SpellVisuals.UnlitMaterial(InkColor);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ink = d.transform;

            // 18 Dec: the bubbling, glowing pool look on top of the ink, in his element's colour.
            puddle = WardenPuddleFx.Create(transform, d.transform.position, radius, element);
            puddle.SetLevel(0f);

            // Safe circles: bright rings that sit above the ink.
            foreach (var s in spots)
            {
                var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(ring.GetComponent<Collider>());
                ring.name = "Safe Circle";
                ring.transform.SetParent(transform, true);
                ring.transform.position = SpellVisuals.GroundBelow(s + Vector3.up * 1.5f) + Vector3.up * 0.09f;
                ring.transform.localScale = new Vector3(0.2f, 0.01f, 0.2f);
                var rr = ring.GetComponent<MeshRenderer>();
                rr.sharedMaterial = SpellVisuals.GlowMaterial(SafeColor);
                rr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                safeDiscs.Add(ring.transform);

                var lg = new GameObject("Safe Light");
                lg.transform.SetParent(ring.transform, false);
                lg.transform.position = ring.transform.position + Vector3.up * 1.5f;
                var l = lg.AddComponent<Light>();
                l.type = LightType.Point; l.color = SafeColor; l.range = safeR * 3f; l.intensity = 3f; l.shadows = LightShadows.None;
                safeLights.Add(l);
            }

            // Bubbles and element sparks over the ink.
            var bg = new GameObject("Ink Bubbles");
            bg.transform.SetParent(transform, false);
            bubbles = bg.AddComponent<ParticleSystem>();
            bubbles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = bubbles.main;
            main.loop = true; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.4f, 0.1f, 0.5f), element);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            var em = bubbles.emission; em.rateOverTime = 0f;
            var shape = bubbles.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = radius * 0.95f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var r2 = bg.GetComponent<ParticleSystemRenderer>();
            r2.sharedMaterial = SpellFX.Additive();
            r2.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bubbles.Play();
        }

        private void Update()
        {
            t += Time.deltaTime;
            float drain = 0.8f;

            // Warning: safe circles grow and pulse; the ink seeps a little.
            float grow = Mathf.Clamp01(t / 0.5f);
            float pulse = 1f + 0.08f * Mathf.Sin(t * 10f);
            foreach (var s in safeDiscs) if (s != null) s.localScale = new Vector3(safeRadius * 2f * grow * pulse, 0.01f, safeRadius * 2f * grow * pulse);

            float level; // 0 = under the floor, 1 = flooded
            if (t < warnTime) level = 0.15f * (t / warnTime);
            else if (t < warnTime + 0.4f) level = Mathf.Lerp(0.15f, 1f, (t - warnTime) / 0.4f);
            else if (t < warnTime + floodTime) level = 1f;
            else level = Mathf.Lerp(1f, 0f, (t - warnTime - floodTime) / drain);

            if (ink != null) ink.localPosition = Vector3.up * Mathf.Lerp(-0.3f, 0.05f, level);
            if (puddle != null && ink != null) { puddle.SetHeight(ink.position.y + 0.02f); puddle.SetLevel(level); } // 18 Dec
            var em = bubbles.emission; em.rateOverTime = level * radius * 12f;

            if (level >= 0.99f && boss != null) boss.InkTick(spots, safeRadius, Time.deltaTime);

            if (t > warnTime + floodTime + drain)
            {
                Finished = true;
                Destroy(gameObject);
            }
        }
    }
}
