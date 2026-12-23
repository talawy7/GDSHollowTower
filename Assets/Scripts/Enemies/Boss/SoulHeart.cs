// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 10 Dec (Tala: "the boss is hard, add something we collect that fills some of the health bar"):
// a Soul Heart. Walk into it to heal (healFraction of max health). It stays for 'life' seconds, blinks near the end,
// then fades. Made by WardenHealthDrops during the Warden fight; nothing to place.
// 10 Dec (v2, Tala: a red ball with a circle looked cheap): now a real 3D heart (a puffy crystal heart mesh made in
//   code, glossy deep crimson that glows) that spins and bobs, wrapped in the Hovl fire-orb particles recoloured
//   crimson-pink (auraVfx, from the Warden's fire bolt effect). No flat circle on the floor, just a soft light.
// 13 Dec (Kerem, sound only): appear, a soft heartbeat loop, and pickup sounds (lines marked "// sound").
// 18 Dec (Tala: "use this as pickable health"): the heart is now her "Heart with Scrolls" model
//   (Resources/Pickups/HeartWithScrolls.obj; streamshow, Sketchfab, CC-BY-4.0, credit needed). It gets glossy
//   glowing materials: red heart, pink and purple scrolls. Spin, bob, heartbeat, healing and blinking are the same.
//   If the model is missing, the old heart made in code is used.

using HollowTower.Core;
using HollowTower.Player;
using HollowTower.Spells;
using UnityEngine;

namespace HollowTower.Enemies.Boss
{
    public class SoulHeart : MonoBehaviour
    {
        public float healFraction = 0.2f;
        public float life = 15f;
        public float pickupRadius = 1.3f;
        [Tooltip("Particle effect around the heart (recoloured crimson). Empty = sparks only.")]
        public GameObject auraVfx;

        private static readonly Color Crimson = new Color(0.95f, 0.08f, 0.2f);
        private static readonly Color Pink = new Color(1f, 0.45f, 0.6f);
        private static Mesh heartMesh;
        private static Material heartMat;
        private static GameObject heartModel;               // 18 Dec
        private static bool modelLooked;
        private static Material redMat, pinkMat, purpleMat;

        private Transform holder, heart;
        private Renderer[] renderers;
        private GameObject aura;
        private Light glow, floorGlow;
        private Transform player;
        private Health playerHealth;
        private float age, sparkT;
        private bool taken;

        public static SoulHeart Spawn(Vector3 floorPoint, GameObject aura = null)
        {
            var go = new GameObject("Soul Heart");
            go.transform.position = floorPoint;
            var h = go.AddComponent<SoulHeart>();
            h.auraVfx = aura;
            return h;
        }

        private void Start()
        {
            HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_SoulHeart_Appear", 0.7f, 0.05f, 0.3f); // sound
            HollowTower.Audio.Sound.Loop("SFX_SoulHeart_Loop", transform, 8f, 0.4f); // sound (stops when the heart is gone)
            float ground = SpellVisuals.GroundBelow(transform.position + Vector3.up).y;
            transform.position = new Vector3(transform.position.x, ground, transform.position.z);

            holder = new GameObject("Float").transform;
            holder.SetParent(transform, false);
            holder.localPosition = Vector3.up * 1.2f;

            var hg = MakeModelHeart(); // 18 Dec: her model; null = not found
            if (hg == null)
            {
                hg = new GameObject("Heart");
                hg.transform.SetParent(holder, false);
                hg.AddComponent<MeshFilter>().sharedMesh = HeartMesh();
                var mr = hg.AddComponent<MeshRenderer>();
                mr.sharedMaterial = HeartMaterial();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            hg.transform.localScale = Vector3.one * 0.55f;
            heart = hg.transform;

            if (auraVfx != null)
            {
                aura = SpellVfx.Attach(holder, auraVfx, 0.9f, Pink);
                if (aura != null) aura.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // flames rise upward
            }

            var lg = new GameObject("Glow");
            lg.transform.SetParent(holder, false);
            glow = lg.AddComponent<Light>();
            glow.type = LightType.Point; glow.color = Crimson; glow.range = 3.5f; glow.intensity = 2.5f;
            glow.shadows = LightShadows.None;

            var fg = new GameObject("FloorGlow");
            fg.transform.SetParent(transform, false);
            fg.transform.localPosition = Vector3.up * 0.35f;
            floorGlow = fg.AddComponent<Light>();
            floorGlow.type = LightType.Point; floorGlow.color = Crimson; floorGlow.range = 2.2f; floorGlow.intensity = 2f;
            floorGlow.shadows = LightShadows.None;

            renderers = GetComponentsInChildren<Renderer>();
            SpellFX.Flash(holder.position, Crimson, 4f, 5f, 0.4f);
            SpellFX.Sparks(holder.position, Pink, 24, 3.5f, 0.09f, 0.8f, -0.6f);

            var pc = FindAnyObjectByType<PlayerController>();
            if (pc != null) { player = pc.transform; playerHealth = pc.GetComponent<Health>(); }
        }

        private void Update()
        {
            if (taken) return;
            age += Time.deltaTime;
            float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / 0.45f));

            holder.localPosition = Vector3.up * (1.2f + Mathf.Sin(age * 2.2f) * 0.14f);
            heart.localRotation = Quaternion.Euler(0f, age * 90f, Mathf.Sin(age * 1.7f) * 6f);
            float beat = 1f + Mathf.Max(0f, Mathf.Sin(age * 7f)) * 0.08f;           // heartbeat
            heart.localScale = Vector3.one * 0.55f * grow * beat;
            glow.intensity = 2.2f + Mathf.Sin(age * 7f) * 0.5f;

            sparkT -= Time.deltaTime;
            if (sparkT <= 0f)
            {
                sparkT = 0.3f;
                SpellFX.Sparks(holder.position + Random.insideUnitSphere * 0.35f, Pink, 2, 0.5f, 0.06f, 0.9f, -0.7f, false);
            }

            // Blink in the last 3 seconds, then go.
            float left = life - age;
            bool visible = left > 3f || Mathf.Repeat(age * (left < 1.2f ? 10f : 5f), 1f) < 0.6f;
            foreach (var r in renderers) if (r != null) r.enabled = visible;
            glow.enabled = floorGlow.enabled = visible;
            if (left <= 0f) { Vanish(); return; }

            if (player == null || playerHealth == null || playerHealth.IsDead) return;
            Vector3 d = player.position - transform.position; d.y = 0f;
            if (d.magnitude <= pickupRadius) Take();
        }

        private void Take()
        {
            taken = true;
            playerHealth.Heal(playerHealth.Max * healFraction);
            HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_SoulHeart_Pickup", 0.85f, 0.03f, 0.2f); // sound
            HollowTower.Audio.WardenVoice.Fight("VO_Warden_Heal_01", 0.6f); // sound: "Lick your wounds."
            Vector3 p = player.position + Vector3.up;
            SpellFX.Flash(p, Crimson, 6f, 6f, 0.5f);
            SpellFX.Sparks(p, Pink, 45, 5f, 0.1f, 0.9f, -1.2f);
            SpellFX.Sparks(p, Crimson, 20, 2.5f, 0.22f, 0.6f, -0.6f, false);
            Vanish();
        }

        private void Vanish()
        {
            if (aura != null) SpellVfx.DetachAndFade(aura); // let the flames die out instead of popping
            Destroy(gameObject);
        }

        /// <summary>Removes every Soul Heart (when the Warden dies).</summary>
        public static void ClearAll()
        {
            foreach (var h in FindObjectsByType<SoulHeart>()) if (h != null) h.Vanish();
        }

        // ---------- 18 Dec: the "Heart with Scrolls" model ----------

        private GameObject MakeModelHeart()
        {
            if (!modelLooked) { modelLooked = true; heartModel = Resources.Load<GameObject>("Pickups/HeartWithScrolls"); }
            if (heartModel == null) return null;

            var hg = Instantiate(heartModel, holder, false);
            hg.name = "Heart";
            hg.transform.localPosition = Vector3.zero;
            hg.transform.localRotation = Quaternion.identity;
            foreach (var col in hg.GetComponentsInChildren<Collider>()) Destroy(col);
            foreach (var r in hg.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var mats = r.sharedMaterials;
                string mesh = r.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh != null ? mf.sharedMesh.name : "";
                for (int i = 0; i < mats.Length; i++)
                {
                    string key = ((mats[i] != null ? mats[i].name : "") + " " + r.name + " " + mesh).ToLowerInvariant();
                    mats[i] = key.Contains("appended2_4") ? Glossy(ref purpleMat, "SoulHeart Scroll Purple", new Color(0.43f, 0.02f, 0.72f), 0.7f)
                            : key.Contains("appended2_1") ? Glossy(ref pinkMat, "SoulHeart Scroll Pink", new Color(0.82f, 0.05f, 0.33f), 0.7f)
                            : Glossy(ref redMat, "SoulHeart Red", new Color(0.6f, 0.02f, 0.06f), 1.6f);
                }
                r.sharedMaterials = mats;
            }
            return hg;
        }

        /// <summary>Glossy URP material that glows a little in its own colour (made once, shared by all hearts).</summary>
        private static Material Glossy(ref Material m, string name, Color c, float glow)
        {
            if (m != null) return m;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(shader) { name = name };
            m.color = c;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.85f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.25f);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f); // both sides (the scroll ribbons are thin)
            m.doubleSidedGI = true;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(Mathf.Min(1f, c.r * 1.4f), c.g * 1.4f, Mathf.Min(1f, c.b * 1.4f)) * glow);
            return m;
        }

        // ---------- the heart shape ----------

        private static Material HeartMaterial()
        {
            if (heartMat != null) return heartMat;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            heartMat = new Material(shader) { name = "SoulHeart" };
            heartMat.color = new Color(0.55f, 0.02f, 0.08f);
            if (heartMat.HasProperty("_BaseColor")) heartMat.SetColor("_BaseColor", new Color(0.55f, 0.02f, 0.08f));
            if (heartMat.HasProperty("_Smoothness")) heartMat.SetFloat("_Smoothness", 0.9f);
            if (heartMat.HasProperty("_Metallic")) heartMat.SetFloat("_Metallic", 0.2f);
            if (heartMat.HasProperty("_Cull")) heartMat.SetFloat("_Cull", 0f); // both sides
            heartMat.doubleSidedGI = true;
            heartMat.EnableKeyword("_EMISSION");
            heartMat.SetColor("_EmissionColor", new Color(0.9f, 0.05f, 0.18f) * 1.6f);
            return heartMat;
        }

        /// <summary>A puffy heart: the classic heart curve, filled front and back with rounded layers.</summary>
        private static Mesh HeartMesh()
        {
            if (heartMesh != null) return heartMesh;
            const int N = 72;
            var outline = new Vector2[N];
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            for (int i = 0; i < N; i++)
            {
                float t = i * Mathf.PI * 2f / N;
                float s = Mathf.Sin(t);
                var p = new Vector2(16f * s * s * s, 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t));
                outline[i] = p;
                min = Vector2.Min(min, p); max = Vector2.Max(max, p);
            }
            Vector2 mid = (min + max) * 0.5f;
            float size = Mathf.Max(max.x - min.x, max.y - min.y);
            for (int i = 0; i < N; i++) outline[i] = (outline[i] - mid) / size * 2f; // about 2 units wide
            Vector2 centre = new Vector2(0f, -0.05f);

            float[] ringScale = { 1f, 0.75f, 0.45f, 0.18f };
            float[] ringDepth = { 0f, 0.26f, 0.38f, 0.43f };
            const float centreDepth = 0.45f;

            var verts = new System.Collections.Generic.List<Vector3>();
            var tris = new System.Collections.Generic.List<int>();
            int R = ringScale.Length;

            for (int side = 0; side < 2; side++)
            {
                float sign = side == 0 ? 1f : -1f;
                int start = verts.Count;
                for (int r = 0; r < R; r++)
                    for (int i = 0; i < N; i++)
                    {
                        Vector2 q = centre + (outline[i] - centre) * ringScale[r];
                        verts.Add(new Vector3(q.x, q.y, ringDepth[r] * sign));
                    }
                int c = verts.Count;
                verts.Add(new Vector3(centre.x, centre.y, centreDepth * sign));

                for (int r = 0; r < R - 1; r++)
                    for (int i = 0; i < N; i++)
                    {
                        int a = start + r * N + i, b = start + r * N + (i + 1) % N;
                        int a2 = start + (r + 1) * N + i, b2 = start + (r + 1) * N + (i + 1) % N;
                        if (side == 0) { tris.Add(a); tris.Add(a2); tris.Add(b); tris.Add(b); tris.Add(a2); tris.Add(b2); }
                        else { tris.Add(a); tris.Add(b); tris.Add(a2); tris.Add(b); tris.Add(b2); tris.Add(a2); }
                    }
                for (int i = 0; i < N; i++)
                {
                    int a = start + (R - 1) * N + i, b = start + (R - 1) * N + (i + 1) % N;
                    if (side == 0) { tris.Add(a); tris.Add(c); tris.Add(b); }
                    else { tris.Add(a); tris.Add(b); tris.Add(c); }
                }
            }

            heartMesh = new Mesh { name = "SoulHeart" };
            heartMesh.SetVertices(verts);
            heartMesh.SetTriangles(tris, 0);
            heartMesh.RecalculateNormals();
            heartMesh.RecalculateBounds();
            return heartMesh;
        }
    }
}
