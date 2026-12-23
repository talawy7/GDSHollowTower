// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Red warning circle on the floor that fills up during an attack's windup,
// so the player knows where the hit will land and when.
// 10 Dec (Tala: the solid red discs looked ugly): new look, same API.
//   - a thin glowing ring on the edge of the danger area that pulses softly
//   - a see-through fill: almost clear in the middle, a soft red glow near the edge
//   - a thin bright timing ring grows from the centre; when it reaches the edge, the hit lands
//   - fades in and out instead of popping
// Callers (skeletons, Knight, Warden) are unchanged: Show(), MoveTo(), Hide().
// 13 Dec (Kerem, sound only): a circle appearing plays SFX_Telegraph_Warning; several at once = one sound.

using HollowTower.Spells;
using UnityEngine;

namespace HollowTower.Enemies
{
    public class AttackTelegraph : MonoBehaviour
    {
        private static readonly Color Edge = new Color(1f, 0.22f, 0.12f);
        private static readonly Color Timing = new Color(1f, 0.6f, 0.35f);
        private const int Segments = 72;
        private const float Lift = 0.04f;

        private static Texture2D fillTex;
        private static Material fillMat, lineMat;

        private LineRenderer outer, timing;
        private Transform fill;
        private Material fillInstance;
        private float duration, t, radius, groundY, fadeOut = -1f;

        public static AttackTelegraph Show(Vector3 center, float radius, float duration, Transform owner)
        {
            HollowTower.Audio.Sound.PlayAt(center, "SFX_Telegraph_Warning", 0.45f, 0.05f, 0.3f); // sound
            var go = new GameObject("AttackTelegraph");
            var tg = go.AddComponent<AttackTelegraph>();
            tg.radius = radius;
            tg.duration = Mathf.Max(0.05f, duration);
            tg.groundY = SpellVisuals.GroundBelow((owner != null ? owner.position : center) + Vector3.up).y;
            tg.Build();
            tg.MoveTo(center);
            tg.Refresh();
            return tg;
        }

        public void MoveTo(Vector3 center)
        {
            transform.position = new Vector3(center.x, groundY, center.z);
        }

        public void Hide()
        {
            if (this == null) return;
            if (fadeOut < 0f) fadeOut = 0f; // fade quickly, then remove
        }

        // ---------- building ----------

        private void Build()
        {
            EnsureMaterials();

            var f = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(f.GetComponent<Collider>());
            f.name = "Fill";
            f.transform.SetParent(transform, false);
            f.transform.localPosition = new Vector3(0f, Lift * 0.5f, 0f);
            f.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            f.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            var r = f.GetComponent<MeshRenderer>();
            fillInstance = new Material(fillMat);
            r.sharedMaterial = fillInstance;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            fill = f.transform;

            outer = Ring("Edge", 0.07f);
            timing = Ring("Timing", 0.045f);
        }

        private LineRenderer Ring(string name, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = Segments;
            lr.widthMultiplier = width;
            lr.sharedMaterial = lineMat;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            lr.numCornerVertices = 2;
            return lr;
        }

        private static void SetCircle(LineRenderer lr, float r)
        {
            for (int i = 0; i < Segments; i++)
            {
                float a = i * Mathf.PI * 2f / Segments;
                lr.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Lift, Mathf.Sin(a) * r));
            }
        }

        private static void EnsureMaterials()
        {
            if (lineMat == null) lineMat = SpellFX.Additive();
            if (fillMat != null) return;

            // Soft fill: clear in the middle, a gentle glow towards the edge, nothing outside.
            const int N = 128;
            fillTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "TelegraphFill" };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = d > 1f ? 0f : 0.06f + 0.5f * Mathf.SmoothStep(0.45f, 1f, d);
                    a *= 1f - Mathf.SmoothStep(0.97f, 1f, d);
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            fillTex.SetPixels32(px);
            fillTex.Apply();

            fillMat = new Material(SpellFX.Additive()) { name = "TelegraphFill" };
            fillMat.mainTexture = fillTex;
            if (fillMat.HasProperty("_BaseMap")) fillMat.SetTexture("_BaseMap", fillTex);
        }

        // ---------- every frame ----------

        private void Update()
        {
            t += Time.deltaTime / duration;
            if (t >= 1f && fadeOut < 0f) fadeOut = 0f;      // the hit landed: fade away on its own
            if (fadeOut >= 0f) fadeOut += Time.deltaTime / 0.18f;
            if (fadeOut >= 1f || t > 1.5f) { Destroy(gameObject); return; }
            Refresh();
        }

        private void Refresh()
        {
            float k = Mathf.Clamp01(t);
            float fadeIn = Mathf.Clamp01(t * duration / 0.12f);
            float alpha = fadeIn * (fadeOut >= 0f ? 1f - fadeOut : 1f);
            float pulse = 0.75f + 0.25f * Mathf.Sin(Time.time * 14f);
            float urgency = Mathf.Lerp(0.6f, 1f, k);           // brighter as the hit gets close

            SetCircle(outer, radius);
            Color e = Edge * (pulse * urgency); e.a = alpha;
            outer.startColor = outer.endColor = e;

            float tr = Mathf.Max(0.05f, radius * k);
            SetCircle(timing, tr);
            Color c = Timing; c.a = alpha * Mathf.Lerp(0.5f, 1f, k);
            timing.startColor = timing.endColor = c;

            Color fc = Edge * Mathf.Lerp(0.5f, 0.9f, k); fc.a = alpha;
            fillInstance.color = fc;
            if (fillInstance.HasProperty("_BaseColor")) fillInstance.SetColor("_BaseColor", fc);
        }

        private void OnDestroy()
        {
            if (fillInstance != null) Destroy(fillInstance);
        }
    }
}
