// AI-assisted: Claude (Anthropic) wrote this script.
// Team changes: (none yet)
// 18 Dec (Tala: "make something similar to these for the boss VFX, and it changes based on the element",
//   reference: Hovl's "Acid Puddle"): a bubbling, glowing pool look for the Warden's ground hazards.
//   Only the look; the hazards still decide where it hurts.
//   - glowing streaks that slowly turn and flicker on the surface (round texture made in code)
//   - bubbles that swell up out of the pool and pop with a little splash
//   - small flecks that drift up
//   Used by WardenInkFlood (Rising Ink, colour = his element) and WardenHazardZone (fire patches, orange).
//   SetLevel(0..1) fades it in and out; SetHeight moves it with the rising ink.

using System.Collections.Generic;
using HollowTower.Spells;
using UnityEngine;

namespace HollowTower.Enemies.Boss
{
    public class WardenPuddleFx : MonoBehaviour
    {
        private class Bubble
        {
            public Transform t;
            public Vector3 pos;
            public float age, life, size;
        }

        private float radius, level = 1f, time;
        private Color color;
        private Transform surface, surface2;
        private Material surfMat, surfMat2, bubbleMat;
        private readonly List<Bubble> bubbles = new List<Bubble>();
        private ParticleSystem flecks;
        private int maxBubbles;

        private static Texture2D streakTex;

        public static WardenPuddleFx Create(Transform parent, Vector3 worldCenter, float radius, Color glow)
        {
            var go = new GameObject("Puddle FX");
            go.transform.SetParent(parent, true);
            go.transform.position = worldCenter;
            var fx = go.AddComponent<WardenPuddleFx>();
            fx.Init(radius, glow);
            return fx;
        }

        private void Init(float r, Color glow)
        {
            radius = r;
            color = glow;
            maxBubbles = Mathf.Clamp(Mathf.RoundToInt(r * r * 0.35f), 3, 40);

            var baseMat = SpellFX.Additive();
            surfMat = new Material(baseMat) { name = "Puddle Streaks" };
            surfMat2 = new Material(baseMat) { name = "Puddle Streaks 2" };
            foreach (var m in new[] { surfMat, surfMat2 })
            {
                m.mainTexture = StreakTexture();
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", StreakTexture());
            }
            surface = FlatQuad("Streaks", surfMat, 0.06f);
            surface2 = FlatQuad("Streaks 2", surfMat2, 0.07f);
            surface2.localScale = Vector3.one * radius * 1.7f; // a smaller second layer turning the other way

            bubbleMat = SpellVisuals.GlowMaterial(Color.Lerp(color, Color.white, 0.15f));

            // flecks drifting up
            var fg = new GameObject("Flecks");
            fg.transform.SetParent(transform, false);
            flecks = fg.AddComponent<ParticleSystem>();
            flecks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = flecks.main;
            main.loop = true; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(color, Color.white, 0.4f), color);
            main.gravityModifier = -0.05f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            var shape = flecks.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = radius * 0.95f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var col = flecks.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var fr = fg.GetComponent<ParticleSystemRenderer>();
            fr.sharedMaterial = baseMat;
            fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flecks.Play();
        }

        public void SetLevel(float k) => level = Mathf.Clamp01(k);

        public void SetHeight(float worldY)
        {
            var p = transform.position; p.y = worldY; transform.position = p;
        }

        private void Update()
        {
            time += Time.deltaTime;

            // flowing streaks: two layers turning and drifting different ways
            float a = level;
            surface.localRotation = Quaternion.Euler(90f, time * 6f, 0f);
            surface2.localRotation = Quaternion.Euler(90f, -time * 4f + 40f, 0f);
            float flick = 0.85f + 0.15f * Mathf.PerlinNoise(time * 2f, radius);
            SetTint(surfMat, new Color(color.r, color.g, color.b, 0.75f * a * flick));
            SetTint(surfMat2, new Color(color.r * 0.8f, color.g * 0.8f, color.b * 0.8f, 0.45f * a));

            var em = flecks.emission; em.rateOverTime = level * radius * 6f;

            // bubbles: swell up, then pop
            if (level > 0.3f && bubbles.Count < maxBubbles && Random.value < Time.deltaTime * maxBubbles * 1.2f) SpawnBubble();
            for (int i = bubbles.Count - 1; i >= 0; i--)
            {
                var b = bubbles[i];
                b.age += Time.deltaTime;
                float k = b.age / b.life;
                if (k >= 1f || b.t == null)
                {
                    if (b.t != null)
                    {
                        if (level > 0.2f) SpellFX.Sparks(b.t.position, color, 5, 2.2f, 0.08f, 0.35f, 4f);
                        Destroy(b.t.gameObject);
                    }
                    bubbles.RemoveAt(i);
                    continue;
                }
                float s = b.size * Mathf.Sin(Mathf.Min(1f, k * 1.15f) * Mathf.PI * 0.5f) * (1f + 0.06f * Mathf.Sin(b.age * 25f));
                b.t.localScale = new Vector3(s, s * 0.82f, s);
                Vector3 p = b.pos; p.y = transform.position.y + s * 0.25f; // half sunk in the pool
                b.t.position = p;
            }
        }

        private void SpawnBubble()
        {
            Vector2 c = Random.insideUnitCircle * radius * 0.9f;
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.name = "Bubble";
            go.transform.SetParent(transform, true);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = bubbleMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.transform.localScale = Vector3.zero;
            bubbles.Add(new Bubble
            {
                t = go.transform,
                pos = transform.position + new Vector3(c.x, 0f, c.y),
                life = Random.Range(0.7f, 1.6f),
                size = Random.Range(0.25f, 0.7f) * Mathf.Clamp(radius / 4f, 0.6f, 1.4f),
            });
        }

        private Transform FlatQuad(string name, Material m, float lift)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = name;
            q.transform.SetParent(transform, false);
            q.transform.localPosition = Vector3.up * lift;
            q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            q.transform.localScale = Vector3.one * radius * 2f;
            var mr = q.GetComponent<MeshRenderer>();
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return q.transform;
        }

        private static void SetTint(Material m, Color c)
        {
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            else m.color = c;
        }

        private void OnDestroy()
        {
            if (surfMat != null) Destroy(surfMat);
            if (surfMat2 != null) Destroy(surfMat2);
        }

        /// <summary>Round pool of wavy glowing streaks with a soft edge (the layers turn slowly so it flows).</summary>
        private static Texture2D StreakTexture()
        {
            if (streakTex != null) return streakTex;
            const int n = 256;
            streakTex = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = "Warden Puddle Streaks", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = x / (float)n, v = y / (float)n;
                    // tileable noise (sample a torus in noise space)
                    float cu = Mathf.Cos(u * Mathf.PI * 2f), su = Mathf.Sin(u * Mathf.PI * 2f);
                    float cv = Mathf.Cos(v * Mathf.PI * 2f), sv = Mathf.Sin(v * Mathf.PI * 2f);
                    float n1 = Mathf.PerlinNoise(5f + cu * 1.3f + cv * 0.6f, 5f + su * 1.3f + sv * 0.6f);
                    float n2 = Mathf.PerlinNoise(20f + cv * 1.5f + su * 0.4f, 20f + sv * 1.5f + cu * 0.4f);
                    // thin bright ridges where the noise crosses a band (the "streaks")
                    float ridge = 1f - Mathf.Abs(Mathf.Sin((n1 * 3f + n2 * 1.5f) * Mathf.PI * 2f));
                    ridge = Mathf.Pow(ridge, 5f);
                    float glow = n2 * 0.25f;
                    float du = u * 2f - 1f, dv = v * 2f - 1f;
                    float round = Mathf.Clamp01((1f - Mathf.Sqrt(du * du + dv * dv)) / 0.25f); // round pool, soft edge
                    float a = Mathf.Clamp01(ridge * 0.9f + glow) * round;
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            streakTex.SetPixels32(px);
            streakTex.Apply(true);
            return streakTex;
        }
    }
}
