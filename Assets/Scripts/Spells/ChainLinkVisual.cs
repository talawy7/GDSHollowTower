// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 14 Dec: Claude rewrote the look (Tala: "the chain VFX looks cheap, make it better"). Before, it was one flat line.
//   Now every caught enemy is bound to a glowing seal on the floor by a real chain:
//     - small iron links (one shared ring mesh), every second link turned 90°, glowing in the element colour
//     - a soft additive glow along the chain and a little sag and sway, so it feels heavy
//     - the links shoot out from the seal in a quick burst, sparks crawl along them while they hold
//     - the seal on the floor (circle + turning four-point star, like the game's star motif)
//     - when the chain ends (or the enemy dies) the links break apart in sparks
//   Same call as before (ChainReactionAbility), so nothing else changes. No new files or art.

using System.Collections.Generic;
using HollowTower.Core;
using UnityEngine;

namespace HollowTower.Spells
{
    public class ChainLinkVisual : MonoBehaviour
    {
        private const float LinkSpacing = 0.24f;   // distance between link centres
        private const float RevealTime = 0.18f;    // links shoot out from the seal
        private const int MaxLinksPerChain = 48;

        private class Chain
        {
            public Health target;
            public readonly List<Transform> links = new List<Transform>();
            public LineRenderer glow;
            public float swaySeed;
        }

        private readonly List<Chain> chains = new List<Chain>();
        private Color color;
        private Vector3 anchor;          // the seal on the floor
        private float timeLeft, age, nextSpark;
        private Material linkMat, glowMat;
        private LineRenderer sealRing, sealStar;
        private Transform seal;

        private static Mesh linkMesh;
        private static readonly Dictionary<Color, Material> linkMats = new Dictionary<Color, Material>();
        private static readonly Dictionary<Color, Material> glowMats = new Dictionary<Color, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { linkMats.Clear(); glowMats.Clear(); }

        public static void Create(IList<Health> chained, Color color, float duration)
        {
            if (chained == null || chained.Count == 0) return;
            Vector3 c = Vector3.zero; int n = 0;
            foreach (var h in chained) if (h != null) { c += SpellVisuals.CenterOf(h); n++; }
            if (n == 0) return;
            Create(chained, color, duration, c / n);
        }

        public static void Create(IList<Health> chained, Color color, float duration, Vector3 center)
        {
            if (chained == null || chained.Count == 0) return;
            var go = new GameObject("ChainLinks");
            var v = go.AddComponent<ChainLinkVisual>();
            v.color = color;
            v.timeLeft = Mathf.Max(0.3f, duration);
            v.anchor = SpellVisuals.GroundBelow(center + Vector3.up) + Vector3.up * 0.06f;
            v.linkMat = LinkMaterial(color);
            v.glowMat = GlowLineMaterial(color);
            v.BuildSeal();
            foreach (var h in chained)
                if (h != null && !h.IsDead)
                    v.chains.Add(new Chain { target = h, swaySeed = Random.value * 10f, glow = v.NewGlowLine(v.transform, "Glow", 0.32f, true) });
            v.UpdateChains();
        }

        private void Update()
        {
            age += Time.deltaTime;
            timeLeft -= Time.deltaTime;

            for (int i = chains.Count - 1; i >= 0; i--)
                if (chains[i].target == null || chains[i].target.IsDead) { Break(chains[i]); chains.RemoveAt(i); }

            if (timeLeft <= 0f || chains.Count == 0)
            {
                foreach (var c in chains) Break(c);
                SpellFX.Flash(anchor + Vector3.up * 0.5f, color, 4f, 4f, 0.25f);
                Destroy(gameObject);
                return;
            }

            UpdateChains();
            UpdateSeal();

            // sparks crawl along the chains while they hold
            if (Time.time >= nextSpark && age > RevealTime)
            {
                nextSpark = Time.time + 0.09f;
                var c = chains[Random.Range(0, chains.Count)];
                if (c.links.Count > 0)
                {
                    var l = c.links[Random.Range(0, c.links.Count)];
                    if (l.gameObject.activeSelf) SpellFX.Sparks(l.position, color, 2, 1.5f, 0.07f, 0.3f, 2f);
                }
            }
        }

        // ---------- chains ----------

        private void UpdateChains()
        {
            float reveal = Mathf.Clamp01(age / RevealTime);
            float fadeOut = Mathf.Clamp01(timeLeft / 0.25f);
            foreach (var c in chains)
            {
                Vector3 end = SpellVisuals.CenterOf(c.target);
                Vector3 start = anchor + Vector3.up * 0.15f;
                float len = Vector3.Distance(start, end);
                int count = Mathf.Clamp(Mathf.CeilToInt(len / LinkSpacing), 2, MaxLinksPerChain);
                while (c.links.Count < count) c.links.Add(NewLink());
                int shown = Mathf.CeilToInt(count * reveal);

                // a heavy chain sags in the middle and sways a little
                float sag = Mathf.Min(0.6f, 0.12f * len) * (0.85f + 0.15f * Mathf.Sin(Time.time * 3f + c.swaySeed));
                Vector3 side = Vector3.Cross(end - start, Vector3.up).normalized * (0.08f * Mathf.Sin(Time.time * 2.3f + c.swaySeed));

                for (int i = 0; i < c.links.Count; i++)
                {
                    var l = c.links[i];
                    bool on = i < count && i < shown;
                    if (l.gameObject.activeSelf != on) l.gameObject.SetActive(on);
                    if (!on) continue;
                    float t = (i + 0.5f) / count;
                    Vector3 p = Point(start, end, sag, side, t);
                    Vector3 tangent = Point(start, end, sag, side, Mathf.Min(1f, t + 0.02f)) - Point(start, end, sag, side, Mathf.Max(0f, t - 0.02f));
                    if (tangent.sqrMagnitude < 1e-6f) tangent = end - start;
                    l.position = p;
                    l.rotation = Quaternion.LookRotation(tangent.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, (i % 2 == 0) ? 0f : 90f);
                    float pop = Mathf.Clamp01((reveal * count - i) * 0.5f); // new links pop in
                    l.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, pop) * Mathf.Lerp(0.6f, 1f, fadeOut);
                }

                // soft glow along the chain
                const int g = 16;
                c.glow.positionCount = g + 1;
                for (int i = 0; i <= g; i++)
                    c.glow.SetPosition(i, Point(start, end, sag, side, Mathf.Min(i / (float)g, reveal)));
                float w = 0.32f * (0.85f + 0.15f * Mathf.Sin(Time.time * 9f + c.swaySeed)) * fadeOut;
                c.glow.widthMultiplier = w;
            }
        }

        private static Vector3 Point(Vector3 a, Vector3 b, float sag, Vector3 side, float t)
        {
            float bend = 4f * t * (1f - t); // 0 at the ends, 1 in the middle
            return Vector3.Lerp(a, b, t) + Vector3.down * sag * bend + side * bend;
        }

        private Transform NewLink()
        {
            var go = new GameObject("Link");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = LinkMesh();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = linkMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.SetActive(false);
            return go.transform;
        }

        private void Break(Chain c)
        {
            for (int i = 0; i < c.links.Count; i += 3)
                if (c.links[i] != null && c.links[i].gameObject.activeSelf)
                    SpellFX.Sparks(c.links[i].position, color, 3, 4f, 0.09f, 0.45f, 6f);
            foreach (var l in c.links) if (l != null) Destroy(l.gameObject);
            if (c.glow != null) Destroy(c.glow.gameObject);
            c.links.Clear();
        }

        // ---------- seal on the floor ----------

        private void BuildSeal()
        {
            seal = new GameObject("Seal").transform;
            seal.SetParent(transform, false);
            seal.position = anchor;
            sealRing = NewGlowLine(seal, "Ring", 0.07f, false);
            const int n = 40;
            sealRing.positionCount = n;
            sealRing.loop = true;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float)n * Mathf.PI * 2f;
                sealRing.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 1.1f);
            }
            sealStar = NewGlowLine(seal, "Star", 0.06f, false);
            sealStar.positionCount = 8;
            sealStar.loop = true;
            for (int i = 0; i < 8; i++)
            {
                float a = i / 8f * Mathf.PI * 2f;
                float r = i % 2 == 0 ? 1.0f : 0.32f; // four long points, four short dips
                sealStar.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * r);
            }
        }

        private void UpdateSeal()
        {
            float grow = Mathf.Clamp01(age / 0.25f);
            float fadeOut = Mathf.Clamp01(timeLeft / 0.25f);
            seal.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, grow) * (1f + 0.04f * Mathf.Sin(Time.time * 6f));
            sealStar.transform.localRotation = Quaternion.Euler(90f, 0f, Time.time * 40f); // lies flat, turns slowly
            sealRing.widthMultiplier = 0.07f * fadeOut;
            sealStar.widthMultiplier = 0.06f * fadeOut;
        }

        private LineRenderer NewGlowLine(Transform parent, string name, float width, bool world)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = glowMat;
            lr.useWorldSpace = world;
            lr.widthMultiplier = width;
            lr.numCapVertices = 4;
            lr.numCornerVertices = 2;
            lr.alignment = world ? LineAlignment.View : LineAlignment.TransformZ;
            if (!world) go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // points are drawn in X-Y: this lays them flat
            var c = color; c.a = 0.55f;
            var fade = color; fade.a = 0.25f;
            lr.startColor = c; lr.endColor = world ? fade : c;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        // ---------- shared mesh and materials ----------

        /// <summary>One chain link: a ring stretched along its forward axis (Z), lying in the Y-Z plane.</summary>
        private static Mesh LinkMesh()
        {
            if (linkMesh != null) return linkMesh;
            const int seg = 14, tube = 6;
            const float R = 0.085f, r = 0.022f, stretch = 1.55f;
            var verts = new List<Vector3>();
            var tris = new List<int>();
            for (int i = 0; i <= seg; i++)
            {
                float u = i / (float)seg * Mathf.PI * 2f;
                for (int j = 0; j <= tube; j++)
                {
                    float v = j / (float)tube * Mathf.PI * 2f;
                    float ring = R + r * Mathf.Cos(v);
                    verts.Add(new Vector3(r * Mathf.Sin(v), ring * Mathf.Sin(u), ring * Mathf.Cos(u) * stretch));
                }
            }
            int row = tube + 1;
            for (int i = 0; i < seg; i++)
                for (int j = 0; j < tube; j++)
                {
                    int a = i * row + j, b = a + row;
                    tris.Add(a); tris.Add(b); tris.Add(a + 1);
                    tris.Add(a + 1); tris.Add(b); tris.Add(b + 1);
                }
            linkMesh = new Mesh { name = "ChainLink" };
            linkMesh.SetVertices(verts);
            linkMesh.SetTriangles(tris, 0);
            linkMesh.RecalculateNormals();
            linkMesh.RecalculateBounds();
            return linkMesh;
        }

        /// <summary>Dark iron that glows in the element colour.</summary>
        private static Material LinkMaterial(Color color)
        {
            if (linkMats.TryGetValue(color, out var m) && m != null) return m;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(shader) { name = "ChainLinkGlow" };
            m.color = Color.Lerp(new Color(0.12f, 0.11f, 0.12f), color, 0.35f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.8f);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.65f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * 2.2f);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            linkMats[color] = m;
            return m;
        }

        /// <summary>Additive glow for the chain halo and the seal.</summary>
        private static Material GlowLineMaterial(Color color)
        {
            if (glowMats.TryGetValue(color, out var m) && m != null) return m;
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
            m = new Material(shader) { name = "ChainGlow" };
            if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);   // transparent
            if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 2f);       // additive
            if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            var c = color * 1.6f; c.a = 1f;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            m.color = c;
            glowMats[color] = m;
            return m;
        }
    }
}
