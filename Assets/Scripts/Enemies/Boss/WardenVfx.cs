// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: Extra effects for the Warden (Tala: "add vfx for the boss").
//   - A glowing magic circle under him that turns slowly (two rings and a star), in his element colour.
//   - A glowing orb with a light at the top of his staff.
//   - Shockwave rings for slams, a glowing trail when he teleports, and a light column where he lands.
// Everything is made in code with the game's additive particle material, so no extra files are needed.

using HollowTower.Spells;
using UnityEngine;

namespace HollowTower.Enemies.Boss
{
    public class WardenVfx : MonoBehaviour
    {
        private Transform circle;
        private LineRenderer outer, inner, star, star2;
        private Transform orb;
        private Light orbLight;
        private ParticleSystem orbSparks;
        private Transform staffTip;
        private Color color = Color.red;
        private float hidden; // 0 visible, 1 hidden (teleport)
        private bool unscaled;

        public void SetUnscaled(bool on)
        {
            unscaled = on;
            if (orbSparks != null) { var m = orbSparks.main; m.useUnscaledTime = on; }
        }

        public void Init(Transform staffEye)
        {
            staffTip = staffEye;

            circle = new GameObject("Warden Magic Circle").transform;
            circle.SetParent(transform, false);
            circle.localPosition = Vector3.up * 0.06f;
            outer = Ring(circle, 3.4f, 64, 0.12f);
            inner = Ring(circle, 2.7f, 64, 0.06f);
            star = Triangle(circle, 2.7f, 90f);
            star2 = Triangle(circle, 2.7f, 30f);

            if (staffTip != null)
            {
                var o = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(o.GetComponent<Collider>());
                o.name = "Staff Orb";
                orb = o.transform;
                orb.localScale = Vector3.one * 0.45f;
                var mr = o.GetComponent<MeshRenderer>();
                mr.sharedMaterial = SpellFX.Additive();
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                orbLight = o.AddComponent<Light>();
                orbLight.type = LightType.Point; orbLight.range = 6f; orbLight.intensity = 4f; orbLight.shadows = LightShadows.None;

                var sg = new GameObject("Orb Sparks");
                sg.transform.SetParent(orb, false);
                orbSparks = sg.AddComponent<ParticleSystem>();
                orbSparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = orbSparks.main;
                main.loop = true; main.playOnAwake = false;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.maxParticles = 120;
                var em = orbSparks.emission; em.rateOverTime = 45f;
                var sh = orbSparks.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.3f;
                var pr = sg.GetComponent<ParticleSystemRenderer>();
                pr.sharedMaterial = SpellFX.Additive();
                pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                orbSparks.Play();
            }
            SetColor(color);
        }

        public void SetColor(Color c)
        {
            color = c;
            foreach (var lr in new[] { outer, inner, star, star2 })
                if (lr != null) lr.startColor = lr.endColor = new Color(c.r, c.g, c.b, 0.85f);
            if (orb != null)
            {
                orb.GetComponent<MeshRenderer>().material.color = Color.Lerp(c, Color.white, 0.35f);
                orbLight.color = c;
                var main = orbSparks.main;
                main.startColor = new ParticleSystem.MinMaxGradient(c, Color.Lerp(c, Color.white, 0.6f));
            }
        }

        public void SetHidden(float h) => hidden = Mathf.Clamp01(h);

        private void LateUpdate()
        {
            float t = unscaled ? Time.unscaledTime : Time.time;
            if (circle != null)
            {
                circle.localRotation = Quaternion.Euler(0f, t * 25f, 0f);
                float pulse = 1f + 0.05f * Mathf.Sin(t * 3f);
                circle.localScale = Vector3.one * pulse * (1f - hidden);
                if (inner != null) inner.transform.localRotation = Quaternion.Euler(90f, 0f, 0f) * Quaternion.Euler(0f, 0f, t * 85f);
            }
            if (orb != null && staffTip != null)
            {
                orb.position = staffTip.position + Vector3.up * 0.25f;
                orb.localScale = Vector3.one * (0.4f + 0.08f * Mathf.Sin(t * 8f)) * (1f - hidden);
                orbLight.intensity = (3.5f + Mathf.PerlinNoise(t * 6f, 0f) * 1.5f) * (1f - hidden);
            }
        }

        private void OnDestroy()
        {
            if (orb != null) Destroy(orb.gameObject);
        }

        // ---------- shapes ----------

        private static LineRenderer NewLine(Transform parent, string name, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = SpellFX.Additive();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.widthMultiplier = width;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.alignment = LineAlignment.TransformZ;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // lie flat on the floor
            return lr;
        }

        private static LineRenderer Ring(Transform parent, float r, int n, float width)
        {
            var lr = NewLine(parent, "Ring", width);
            lr.positionCount = n;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                lr.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
            }
            return lr;
        }

        /// <summary>A triangle; two of them (one turned 60°) make the six-point star.</summary>
        private static LineRenderer Triangle(Transform parent, float r, float offsetDeg)
        {
            var lr = NewLine(parent, "Star", 0.07f);
            lr.positionCount = 3;
            for (int i = 0; i < 3; i++)
            {
                float a = (offsetDeg + i * 120f) * Mathf.Deg2Rad;
                lr.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f));
            }
            return lr;
        }

        // ---------- one-off effects ----------

        /// <summary>A ring that grows out from a point on the floor and fades.</summary>
        public static void Shockwave(Vector3 ground, Color c, float radius, float time = 0.45f)
        {
            var go = new GameObject("Warden Shockwave");
            go.transform.position = ground + Vector3.up * 0.08f;
            var lr = NewLine(go.transform, "Wave", 0.35f);
            const int n = 48;
            lr.positionCount = n;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                lr.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f));
            }
            go.AddComponent<Grow>().Init(lr, c, radius, time);
        }

        /// <summary>A glowing streak from where he left to where he arrives, plus a column of light.</summary>
        public static void TeleportTrail(Vector3 from, Vector3 to, Color c)
        {
            var go = new GameObject("Warden Teleport Trail");
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = SpellFX.Additive();
            lr.useWorldSpace = true;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            const int n = 12;
            lr.positionCount = n;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                Vector3 p = Vector3.Lerp(from, to, t) + Vector3.up * (2.5f + Mathf.Sin(t * Mathf.PI) * 2f);
                lr.SetPosition(i, p + Random.insideUnitSphere * 0.15f);
            }
            lr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.1f), new Keyframe(0.5f, 0.6f), new Keyframe(1f, 0.1f));
            go.AddComponent<Fade>().Init(lr, c, 0.5f);

            var col = new GameObject("Warden Light Column");
            col.transform.position = to;
            var cl = col.AddComponent<LineRenderer>();
            cl.sharedMaterial = SpellFX.Additive();
            cl.useWorldSpace = true;
            cl.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cl.positionCount = 2;
            cl.SetPosition(0, to);
            cl.SetPosition(1, to + Vector3.up * 9f);
            cl.widthCurve = new AnimationCurve(new Keyframe(0f, 2.2f), new Keyframe(1f, 0.2f));
            col.AddComponent<Fade>().Init(cl, c, 0.6f);
        }

        private class Grow : MonoBehaviour
        {
            private LineRenderer lr; private Color c; private float r, time, t;
            public void Init(LineRenderer line, Color color, float radius, float duration) { lr = line; c = color; r = radius; time = duration; Update(); }
            private void Update()
            {
                t += Time.deltaTime / time;
                float k = Mathf.Clamp01(t);
                lr.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, r, 1f - (1f - k) * (1f - k));
                lr.widthMultiplier = Mathf.Lerp(0.5f, 0.05f, k);
                lr.startColor = lr.endColor = new Color(c.r, c.g, c.b, 1f - k);
                if (t >= 1f) Destroy(gameObject);
            }
        }

        private class Fade : MonoBehaviour
        {
            private LineRenderer lr; private Color c; private float time, t, w0;
            public void Init(LineRenderer line, Color color, float duration) { lr = line; c = color; time = duration; w0 = 1f; Update(); }
            private void Update()
            {
                t += Time.deltaTime / time;
                lr.startColor = lr.endColor = new Color(c.r, c.g, c.b, Mathf.Clamp01(1f - t));
                lr.widthMultiplier = w0 * (1f - t * 0.5f);
                if (t >= 1f) Destroy(gameObject);
            }
        }
    }
}
