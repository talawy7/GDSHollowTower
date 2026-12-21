// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 5 Dec: "game feel" on top of the Hovl particle effects, so every element feels different:
//   - in flight: Fire sheds embers and flickers, Ice leaves drifting frost, Lightning crackles
//     with sparks and a stuttering light. Every spell carries a glow light.
//   - the Orb is bigger (OrbSize) and pulses, with a stronger glow.
//   - casting: a flash and spark burst at the hand, a small camera kick for E spells.
//   - impact: element debris (embers / ice shards / arcs), and a tiny freeze-frame (hit-stop)
//     on strong player hits so they feel heavy.
// Numbers to tune are at the top.
// 10 Dec (Tala: the game lagged after the ice E): hit-stop can happen at most once every 0.4 s and never lasts
//   longer than 0.08 s. Before, every one of the 4 fast ice shots froze the game again (and the frozen game
//   made the next shots arrive later, freezing it again), so a burst felt like lag.
// 21 Dec (Tala: "more alive, like Hades"): every spell gets a glowing ribbon trail (HadesFeel.AddTrail), and big
//   player hits (E / Fusion) get a ring on the floor and a bloom punch (HadesFeel.ImpactRing / Punch).
// 21 Dec (later): normal hits get a small ring and glow pulse too (HadesFeel.SmallHit); every shot gets a ring and
//   spark cone at her hand (HadesFeel.Muzzle). (A pulsing head glow was tried and removed: it looked cheap.)

using System.Collections;
using HollowTower.Data;
using UnityEngine;

namespace HollowTower.Spells
{
    public static class SpellFeel
    {
        // ----- tuning -----
        public const float OrbSize = 1.8f;          // visual size of the Orb vs before
        public const float OrbHitSize = 1.5f;       // hit radius of the Orb vs before
        public const float CastKick = 0.05f, OrbCastKick = 0.1f;
        public const float HitStopSmall = 0.035f, HitStopBig = 0.07f;

        public enum Kind { Fire, Ice, Lightning, Other }

        public static Kind KindOf(ElementData e)
        {
            if (e == null) return Kind.Other;
            string n = (e.displayName + " " + e.name).ToLowerInvariant();
            if (n.Contains("fire")) return Kind.Fire;
            if (n.Contains("ice") || n.Contains("frost")) return Kind.Ice;
            if (n.Contains("light") || n.Contains("volt") || n.Contains("shock")) return Kind.Lightning;
            return Kind.Other;
        }

        // ---------- in flight ----------
        public static void AddAura(GameObject spell, ElementData element, bool orb, bool playerSpell)
        {
            var kind = KindOf(element);
            Color c = element != null ? element.color : Color.white;
            var aura = new GameObject("Aura");
            aura.transform.SetParent(spell.transform, false);

            var l = aura.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = orb ? 7f : 3.5f;
            l.intensity = orb ? 5f : 2.5f;
            l.shadows = LightShadows.None;
            aura.AddComponent<AuraLight>().Init(kind, l.intensity);
            HadesFeel.AddTrail(spell, c, orb, playerSpell); // 21 Dec

            if (!playerSpell) return;
            var ps = aura.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            var em = ps.emission;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = orb ? 0.45f : 0.18f;
            var vel = ps.velocityOverLifetime;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var sz = ps.sizeOverLifetime;
            sz.enabled = true;
            var r = aura.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = SpellFX.Additive();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            float k = orb ? 1.7f : 1f;

            switch (kind)
            {
                case Kind.Fire: // embers rising and shrinking
                    em.rateOverTime = 70f * k;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1.2f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.06f * k, 0.16f * k);
                    main.gravityModifier = -0.35f;
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.4f), new Color(1f, 0.35f, 0.08f));
                    col.color = Fade(new Color(1f, 0.9f, 0.6f), new Color(1f, 0.25f, 0.05f));
                    sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
                    break;
                case Kind.Ice: // slow frost that hangs in the air
                    em.rateOverTime = 45f * k;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.4f);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.08f * k, 0.22f * k);
                    main.gravityModifier = 0.05f;
                    main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                    main.startColor = new ParticleSystem.MinMaxGradient(Color.white, new Color(0.6f, 0.85f, 1f));
                    col.color = Fade(Color.white, new Color(0.45f, 0.75f, 1f));
                    sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.4f, 1, 1.2f));
                    break;
                case Kind.Lightning: // fast short sparks jumping off the bolt
                    em.rateOverTime = 90f * k;
                    main.startLifetime = new ParticleSystem.MinMaxCurve(0.06f, 0.18f);
                    main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 8f * k);
                    main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f * k);
                    main.startColor = new ParticleSystem.MinMaxGradient(Color.white, Color.Lerp(c, Color.white, 0.3f));
                    col.color = Fade(Color.white, c);
                    sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0.3f));
                    r.renderMode = ParticleSystemRenderMode.Stretch;
                    r.velocityScale = 0.05f;
                    r.lengthScale = 2f;
                    aura.AddComponent<Crackle>().Init(c, orb ? 0.9f : 0.5f);
                    break;
                default:
                    em.rateOverTime = 30f;
                    main.startLifetime = 0.4f;
                    main.startSize = 0.1f;
                    main.startColor = c;
                    col.color = Fade(Color.white, c);
                    break;
            }
            ps.Play();
            if (orb) spell.AddComponent<OrbPulse>();
        }

        // ---------- cast ----------
        public static void Cast(Vector3 hand, Vector3 dir, ElementData element, bool eSpell, bool orb)
        {
            Color c = element != null ? element.color : Color.white;
            SpellFX.Flash(hand, c, orb ? 6f : eSpell ? 4.5f : 2.5f, orb ? 6f : 4f, 0.15f);
            SpellFX.Sparks(hand + dir * 0.3f, c, orb ? 26 : eSpell ? 18 : 8, eSpell ? 6f : 4f, 0.12f, 0.3f);
            if (eSpell) SpellFX.Shake(orb ? OrbCastKick : CastKick);
            HadesFeel.Muzzle(hand, dir, c, eSpell); // 21 Dec: ring + spark cone at her hand
        }

        // ---------- impact ----------
        public static void Impact(Vector3 point, ElementData element, bool big, bool playerSpell, bool hitStop = true)
        {
            if (!playerSpell) return;
            Color c = element != null ? element.color : Color.white;
            switch (KindOf(element))
            {
                case Kind.Fire:
                    SpellFX.Sparks(point, new Color(1f, 0.6f, 0.2f), big ? 50 : 20, big ? 9f : 6f, 0.16f, 0.9f, -0.4f, false);
                    break;
                case Kind.Ice:
                    SpellFX.Shards(point, Color.Lerp(c, Color.white, 0.4f), big ? 10 : 4, big ? 6f : 4f, big ? 0.35f : 0.22f);
                    SpellFX.Sparks(point, Color.white, big ? 30 : 12, 3f, 0.18f, 0.9f, 0.1f, false);
                    break;
                case Kind.Lightning:
                    int arcs = big ? 5 : 2;
                    for (int i = 0; i < arcs; i++)
                    {
                        Vector3 d = Random.onUnitSphere; d.y = Mathf.Abs(d.y) * 0.5f;
                        SpellVisuals.ChainArc(point, point + d * Random.Range(1f, big ? 3f : 1.8f), c);
                    }
                    break;
            }
            if (big) { HadesFeel.ImpactRing(point, c, 2.2f); HadesFeel.Punch(HadesFeel.BigHitPunch); } // 21 Dec
            else HadesFeel.SmallHit(point, c); // 21 Dec: small ring + glow pulse on normal hits
            if (hitStop) HitStop.Do(big ? HitStopBig : HitStopSmall);
        }

        private static Gradient Fade(Color a, Color b)
        {
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(a, 0f), new GradientColorKey(b, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            return g;
        }
    }

    /// <summary>Flickers (fire), breathes (ice) or stutters (lightning).</summary>
    public class AuraLight : MonoBehaviour
    {
        private Light l; private float baseI; private SpellFeel.Kind kind; private float seed;
        public void Init(SpellFeel.Kind k, float intensity) { kind = k; baseI = intensity; l = GetComponent<Light>(); seed = Random.value * 10f; }
        private void Update()
        {
            if (l == null) return;
            float t = Time.time + seed;
            l.intensity = kind switch
            {
                SpellFeel.Kind.Fire => baseI * (0.75f + Mathf.PerlinNoise(t * 9f, 0f) * 0.5f),
                SpellFeel.Kind.Ice => baseI * (0.85f + Mathf.Sin(t * 4f) * 0.15f),
                SpellFeel.Kind.Lightning => baseI * (Random.value < 0.25f ? 1.8f : 0.6f),
                _ => baseI,
            };
        }
    }

    /// <summary>Lightning: little arcs jumping off the bolt while it flies.</summary>
    public class Crackle : MonoBehaviour
    {
        private Color color; private float reach; private float next;
        public void Init(Color c, float r) { color = c; reach = r; }
        private void Update()
        {
            if (Time.time < next) return;
            next = Time.time + Random.Range(0.05f, 0.12f);
            SpellVisuals.ChainArc(transform.position, transform.position + Random.onUnitSphere * reach, color);
        }
    }

    /// <summary>The Orb swells and shrinks a little, like it's alive.</summary>
    public class OrbPulse : MonoBehaviour
    {
        private Vector3 baseScale;
        private void Start() => baseScale = transform.localScale;
        private void Update() => transform.localScale = baseScale * (1f + Mathf.Sin(Time.time * 9f) * 0.08f);
    }

    /// <summary>A tiny freeze on a strong hit. Never runs while a menu has the game paused.</summary>
    public class HitStop : MonoBehaviour
    {
        private static HitStop runner;
        private static float until, readyAt, startedAt;
        private const float Gap = 0.4f, MaxLength = 0.08f; // 10 Dec: one short freeze per burst of hits
        public static void Do(float seconds)
        {
            if (Time.timeScale < 0.99f && !(runner != null && runner.running)) return; // paused or slowed by something else
            if (HollowTower.Core.GameInput.MenuOpen) return;
            if (!(runner != null && runner.running) && Time.unscaledTime < readyAt) return; // 10 Dec: too soon after the last one
            if (runner == null)
            {
                var go = new GameObject("HitStop");
                DontDestroyOnLoad(go);
                runner = go.AddComponent<HitStop>();
            }
            if (!runner.running) startedAt = Time.unscaledTime;
            until = Mathf.Min(Mathf.Max(until, Time.unscaledTime + seconds), startedAt + MaxLength); // never longer than MaxLength
            if (!runner.running) runner.StartCoroutine(runner.Run());
        }
        private bool running;
        private IEnumerator Run()
        {
            running = true;
            Time.timeScale = 0.05f;
            while (Time.unscaledTime < until && !HollowTower.Core.GameInput.MenuOpen) yield return null;
            if (!HollowTower.Core.GameInput.MenuOpen) Time.timeScale = 1f;
            running = false;
            readyAt = Time.unscaledTime + Gap;
        }
    }
}

namespace HollowTower.Spells
{
    /// <summary>
    /// 5 Dec: Ice normal attack look (Tala didn't like the pack effect): a round cluster of glowing ice crystals
    /// that tumbles as it flies, with a white core and a frosty trail (not a long blade).
    /// </summary>
    public static class IceShardVisual
    {
        private static Mesh crystal;
        private static Material shell, core;

        public static void Attach(Transform spell, Color color, float size)
        {
            if (crystal == null) crystal = BuildCrystal();
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shell == null)
            {
                shell = new Material(shader);
                shell.SetFloat("_Surface", 1f); // transparent
                shell.SetFloat("_Blend", 0f);
                shell.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                shell.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                shell.SetFloat("_ZWrite", 0f);
                shell.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                shell.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                shell.SetFloat("_Smoothness", 0.95f);
                shell.EnableKeyword("_EMISSION");
            }
            shell.SetColor("_BaseColor", new Color(color.r * 0.7f + 0.3f, color.g * 0.7f + 0.3f, color.b * 0.7f + 0.3f, 0.55f));
            shell.SetColor("_EmissionColor", color * 2.2f);
            if (core == null)
            {
                core = new Material(shader);
                core.EnableKeyword("_EMISSION");
            }
            core.SetColor("_BaseColor", Color.white);
            core.SetColor("_EmissionColor", Color.Lerp(color, Color.white, 0.6f) * 4f);

            var root = new GameObject("IceShard");
            root.transform.SetParent(spell, false);
            root.AddComponent<Spin>();
            // A round cluster, not a blade: a chunky core crystal with short spikes pointing every way.
            MakePart(root.transform, shell, new Vector3(0.36f, 0.36f, 0.36f) * size);
            MakePart(root.transform, core, new Vector3(0.18f, 0.18f, 0.18f) * size);
            var dirs = new[] { new Vector3(1, 0.3f, 0.2f), new Vector3(-0.8f, 0.5f, -0.3f), new Vector3(0.2f, -1, 0.4f),
                               new Vector3(-0.3f, -0.4f, -1), new Vector3(0.4f, 0.9f, -0.6f), new Vector3(-0.6f, 0.1f, 0.9f) };
            foreach (var d in dirs)
            {
                var spike = MakePart(root.transform, shell, new Vector3(0.1f, 0.1f, 0.26f) * size);
                spike.localRotation = Quaternion.LookRotation(d.normalized);
                spike.localPosition = d.normalized * 0.1f * size;
            }
            var trail = spell.gameObject.AddComponent<TrailRenderer>();
            trail.time = 0.18f;
            trail.minVertexDistance = 0.05f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0, 0.16f * size), new Keyframe(1, 0f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(color, 0.4f), new GradientColorKey(color, 1) },
                      new[] { new GradientAlphaKey(0.9f, 0), new GradientAlphaKey(0.4f, 0.5f), new GradientAlphaKey(0f, 1) });
            trail.colorGradient = g;
            trail.sharedMaterial = SpellFX.Additive();
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Transform MakePart(Transform parent, Material mat, Vector3 scale)
        {
            var go = new GameObject("Crystal");
            go.transform.SetParent(parent, false);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = crystal;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>A six-sided crystal, long along Z: sharp tip in front, short point behind.</summary>
        private static Mesh BuildCrystal()
        {
            const int sides = 6;
            var v = new System.Collections.Generic.List<Vector3>();
            var t = new System.Collections.Generic.List<int>();
            Vector3 tip = new Vector3(0, 0, 0.6f), tail = new Vector3(0, 0, -0.4f);
            for (int i = 0; i < sides; i++)
            {
                float a0 = i * Mathf.PI * 2f / sides, a1 = (i + 1) * Mathf.PI * 2f / sides;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * 0.5f, Mathf.Sin(a0) * 0.5f, 0.05f);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * 0.5f, Mathf.Sin(a1) * 0.5f, 0.05f);
                int b = v.Count; v.Add(tip); v.Add(p1); v.Add(p0); t.Add(b); t.Add(b + 1); t.Add(b + 2);
                b = v.Count; v.Add(tail); v.Add(p0); v.Add(p1); t.Add(b); t.Add(b + 1); t.Add(b + 2);
            }
            var m = new Mesh { name = "IceCrystal" };
            m.SetVertices(v); m.SetTriangles(t, 0);
            m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        private class Spin : MonoBehaviour
        {
            private void Update() => transform.Rotate(new Vector3(260f, 410f, 180f) * Time.deltaTime, Space.Self); // tumbles
        }
    }
}
