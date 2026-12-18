// AI-assisted: Claude (Anthropic) wrote this script.
// Team changes: (none yet)
// 18 Dec (Tala: "make something similar to these for the boss VFX, and it changes based on the element",
//   reference: Hovl's "Acid Laser"): the look of the Warden's beam. Only the look: WardenBoss still moves the
//   beam, finds what it hits and deals the damage exactly as before (it keeps updating the LineRenderer that
//   this script sits next to, and this script draws its effect between the same two points).
//   - body: a thick, swirling, flame-like beam whose texture flows along it (texture made in code)
//   - a bright core inside it and 2 ribbons that twist around it
//   - at his staff: a glowing orb with curved claw spikes and a light
//   - at the end: a glow light (WardenBoss already throws the sparks)
//   - warning phase (thin line): only a flickering thread and the orb charging up
//   Colour = his element (WardenBoss.ColorOf): Fire orange, Ice icy blue, Lightning purple-white.

using System.Collections.Generic;
using HollowTower.Spells;
using UnityEngine;

namespace HollowTower.Enemies.Boss
{
    public class WardenBeamFx : MonoBehaviour
    {
        private const int RibbonPoints = 28;

        private LineRenderer src;            // WardenBoss's beam line (hidden; it still holds the two points)
        private Color color;
        private LineRenderer body, core, thread;
        private readonly List<LineRenderer> ribbons = new List<LineRenderer>();
        private readonly List<LineRenderer> claws = new List<LineRenderer>();
        private Transform orb;
        private Light startLight, endLight;
        private Material bodyMat, ribbonMat;
        private float t, charge;

        private static Texture2D flameTex;

        public void Init(LineRenderer beamLine, Color c)
        {
            src = beamLine;
            color = c;
            if (src != null) src.enabled = false;

            var baseMat = SpellFX.Additive();
            bodyMat = new Material(baseMat) { name = "Warden Beam Body" };
            SetTexture(bodyMat, FlameTexture());
            ribbonMat = new Material(baseMat) { name = "Warden Beam Ribbon" };
            SetTexture(ribbonMat, FlameTexture());

            body = NewLine("Body", bodyMat, 2, true);
            core = NewLine("Core", baseMat, 2, false);
            thread = NewLine("Warning", baseMat, 2, false);
            for (int i = 0; i < 2; i++) ribbons.Add(NewLine("Ribbon", ribbonMat, RibbonPoints, true));

            // The source: a glowing orb (soft sprite on a quad that faces the camera) with claw spikes.
            var o = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(o.GetComponent<Collider>());
            o.name = "Beam Orb";
            o.transform.SetParent(transform, false);
            var mr = o.GetComponent<MeshRenderer>();
            mr.sharedMaterial = baseMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", Color.Lerp(color, Color.white, 0.55f) * 2f);
            mr.SetPropertyBlock(mpb);
            orb = o.transform;
            for (int i = 0; i < 5; i++)
            {
                var claw = NewLine("Claw", baseMat, 8, false);
                claw.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
                claws.Add(claw);
            }

            startLight = NewLight("Beam Light");
            endLight = NewLight("Beam End Light");
        }

        private void LateUpdate()
        {
            if (src == null) { Destroy(gameObject); return; }
            t += Time.deltaTime;
            Vector3 a = src.GetPosition(0), b = src.GetPosition(1);
            Vector3 dir = b - a;
            float len = dir.magnitude;
            if (len < 0.01f) return;
            dir /= len;
            float w = src.widthMultiplier;           // ~0.06-0.11 while warning, ~0.9 while firing
            bool firing = w > 0.3f;
            charge = Mathf.MoveTowards(charge, firing ? 1f : 0.45f, Time.deltaTime * (firing ? 6f : 0.6f));

            var cam = Camera.main;
            Vector3 toCam = cam != null ? (cam.transform.position - a).normalized : Vector3.up;

            // --- the beam ---
            SetLine(body, a, b, firing ? w * 2.6f * (1f + 0.08f * Mathf.Sin(t * 37f)) : 0f, new Color(color.r, color.g, color.b, 0.85f));
            SetLine(core, a, b, firing ? w * 0.55f : 0f, Color.Lerp(color, Color.white, 0.7f));
            SetLine(thread, a, b, firing ? 0f : w * (0.6f + 0.4f * Mathf.PerlinNoise(t * 20f, 0f)), new Color(color.r, color.g, color.b, 0.8f));
            // the texture flows away from him
            bodyMat.mainTextureOffset = new Vector2(-t * 2.6f, 0f);
            bodyMat.mainTextureScale = new Vector2(len / 5f, 1f);
            ribbonMat.mainTextureOffset = new Vector2(-t * 3.4f, t * 0.3f);
            ribbonMat.mainTextureScale = new Vector2(len / 3f, 1f);

            // --- 2 ribbons twisting around the beam ---
            Vector3 side = Vector3.Cross(dir, Vector3.up);
            if (side.sqrMagnitude < 0.001f) side = Vector3.right;
            side.Normalize();
            Vector3 up = Vector3.Cross(side, dir);
            for (int r = 0; r < ribbons.Count; r++)
            {
                var lr = ribbons[r];
                lr.widthMultiplier = firing ? w * 0.7f : 0f;
                lr.startColor = lr.endColor = new Color(color.r, color.g, color.b, 0.75f);
                if (!firing) continue;
                for (int i = 0; i < RibbonPoints; i++)
                {
                    float k = i / (float)(RibbonPoints - 1);
                    float ang = k * len * 1.3f - t * 9f + r * Mathf.PI;
                    float rad = w * (0.75f + 0.25f * Mathf.Sin(k * 9f + t * 5f)) * Mathf.Clamp01(k * 6f); // starts thin at the orb
                    lr.SetPosition(i, a + dir * (k * len) + (side * Mathf.Cos(ang) + up * Mathf.Sin(ang)) * rad);
                }
            }

            // --- the orb and its claw spikes at his staff ---
            float orbSize = (firing ? 1.6f : 0.7f + 0.6f * charge) * (1f + 0.12f * Mathf.Sin(t * 24f));
            orb.position = a;
            orb.rotation = Quaternion.LookRotation(-toCam, Vector3.up);
            orb.localScale = Vector3.one * orbSize;
            for (int i = 0; i < claws.Count; i++)
            {
                var lr = claws[i];
                lr.widthMultiplier = (firing ? 0.16f : 0.08f) * charge;
                lr.startColor = Color.Lerp(color, Color.white, 0.4f);
                lr.endColor = new Color(color.r, color.g, color.b, 0f);
                float baseAng = i / (float)claws.Count * Mathf.PI * 2f + t * 1.5f;
                Vector3 outDir = side * Mathf.Cos(baseAng) + up * Mathf.Sin(baseAng);
                float reach = (firing ? 1.5f : 0.9f) * charge * (1f + 0.15f * Mathf.Sin(t * 13f + i));
                for (int p = 0; p < 8; p++)
                {
                    float k = p / 7f;
                    // curve out from the orb, then sweep back behind it like a claw
                    Vector3 pos = a + outDir * (reach * Mathf.Sin(k * Mathf.PI * 0.6f)) - dir * (reach * 0.9f * k * k)
                                + Vector3.Cross(dir, outDir) * (reach * 0.25f * k);
                    lr.SetPosition(p, pos);
                }
            }

            // --- lights ---
            startLight.transform.position = a;
            startLight.intensity = (firing ? 7f : 2.5f * charge) * (0.85f + 0.15f * Mathf.PerlinNoise(t * 15f, 1f));
            startLight.range = firing ? 9f : 5f;
            endLight.transform.position = b - dir * 0.4f + Vector3.up * 0.3f;
            endLight.intensity = firing ? 5f * (0.8f + 0.2f * Mathf.PerlinNoise(t * 18f, 2f)) : 0f;
        }

        private void OnDestroy()
        {
            if (bodyMat != null) Destroy(bodyMat);
            if (ribbonMat != null) Destroy(ribbonMat);
        }

        // ---------- helpers ----------

        private LineRenderer NewLine(string name, Material m, int points, bool tile)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = m;
            lr.useWorldSpace = true;
            lr.positionCount = points;
            lr.numCapVertices = 4;
            lr.alignment = LineAlignment.View;
            lr.textureMode = LineTextureMode.Stretch;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.widthMultiplier = 0f;
            return lr;
        }

        private static void SetLine(LineRenderer lr, Vector3 a, Vector3 b, float width, Color c)
        {
            lr.SetPosition(0, a);
            lr.SetPosition(1, b);
            lr.widthMultiplier = width;
            lr.startColor = lr.endColor = c;
        }

        private Light NewLight(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.range = 6f;
            l.intensity = 0f;
            l.shadows = LightShadows.None;
            return l;
        }

        private static void SetTexture(Material m, Texture2D tex)
        {
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        }

        /// <summary>Wavy flame streaks: bright in the middle of the beam, ragged at the edges, tiles along U.</summary>
        private static Texture2D FlameTexture()
        {
            if (flameTex != null) return flameTex;
            const int w = 256, h = 64;
            flameTex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "Warden Beam Flames", wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1) * 2f - 1f;                 // -1..1 across the beam
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    // tileable noise along u (sample a circle in noise space)
                    float ca = Mathf.Cos(u * Mathf.PI * 2f), sa = Mathf.Sin(u * Mathf.PI * 2f);
                    float n1 = Mathf.PerlinNoise(10f + ca * 1.6f, 10f + sa * 1.6f + v * 1.2f);
                    float n2 = Mathf.PerlinNoise(30f + ca * 4f, 30f + sa * 4f + v * 3f);
                    float edge = 0.55f + 0.45f * n1;                    // ragged edge
                    float across = Mathf.Clamp01(1f - Mathf.Abs(v) / edge);
                    float streak = Mathf.Pow(Mathf.Abs(Mathf.Sin((v * 3f + n2 * 2.5f) * Mathf.PI)), 6f); // bright wavy lines
                    float a = across * across * (0.45f + 0.55f * n2) + streak * across * 0.8f;
                    byte g = (byte)(Mathf.Clamp01(0.75f + streak * 0.25f) * 255);
                    px[y * w + x] = new Color32(g, g, g, (byte)(Mathf.Clamp01(a) * 255));
                }
            }
            flameTex.SetPixels32(px);
            flameTex.Apply(true);
            return flameTex;
        }
    }
}
