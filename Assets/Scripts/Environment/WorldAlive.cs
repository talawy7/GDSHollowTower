// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 21 Dec (Tala: "your existing torches and fog could flicker and drift more" - yes): makes the floors feel alive.
// It adds itself to every scene (nothing to place, no scene is changed):
//   Flames  every point light on a torch / brazier / fire / candle / flame object (by name, or with BrazierFire /
//           CandleFlicker) flickers more: two layers of noise, small sudden dips, a little range change and a tiny
//           sway of the light's position. It replaces the softer flicker those lights had.
//   Fog     every renderer called ...Fog... / ...Mist... / ...Haze... slowly drifts (a few tens of cm, 15-30 s
//           cycles) and breathes in size by a few percent, each one on its own rhythm.

using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowTower.Environment
{
    public static class WorldAlive
    {
        private static readonly string[] FlameWords = { "torch", "brazier", "fire", "candle", "flame", "lantern" };
        private static readonly string[] FogWords = { "fog", "mist", "haze" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded -= OnScene;
            SceneManager.sceneLoaded += OnScene;
            Apply();
        }

        private static void OnScene(Scene s, LoadSceneMode m) => Apply();

        private static void Apply()
        {
            foreach (var l in Object.FindObjectsByType<Light>())
            {
                if (l.type != LightType.Point || l.GetComponent<LivelyFlame>() != null) continue;
                if (!IsFlame(l.transform)) continue;
                var cf = l.GetComponent<CandleFlicker>(); if (cf != null) cf.enabled = false;
                l.gameObject.AddComponent<LivelyFlame>();
            }
            foreach (var r in Object.FindObjectsByType<Renderer>())
            {
                if (r is ParticleSystemRenderer || r.GetComponent<FogDrift>() != null) continue;
                string n = r.name.ToLowerInvariant();
                bool fog = false;
                foreach (var w in FogWords) if (n.Contains(w)) { fog = true; break; }
                if (fog) r.gameObject.AddComponent<FogDrift>();
            }
        }

        private static bool IsFlame(Transform t)
        {
            for (int i = 0; i < 3 && t != null; i++, t = t.parent)
            {
                if (t.GetComponent<BrazierFire>() != null || t.GetComponent<CandleFlicker>() != null) return true;
                string n = t.name.ToLowerInvariant();
                foreach (var w in FlameWords) if (n.Contains(w)) return true;
            }
            return false;
        }
    }

    /// <summary>Stronger, richer flicker for a flame's light (set after any other script each frame).</summary>
    [DefaultExecutionOrder(900)]
    public class LivelyFlame : MonoBehaviour
    {
        private Light l; private float baseI, baseRange, seed, dip; private Vector3 basePos;

        private void Start()
        {
            l = GetComponent<Light>();
            baseI = l.intensity; baseRange = l.range; basePos = transform.localPosition; seed = Random.value * 100f;
        }

        private void LateUpdate()
        {
            if (l == null) return;
            float t = Time.time;
            float slow = Mathf.PerlinNoise(seed, t * 2.2f) - 0.5f;
            float fast = Mathf.PerlinNoise(seed + 7f, t * 11f) - 0.5f;
            if (dip <= 0f && Random.value < Time.deltaTime * 0.35f) dip = 1f; // now and then the flame gutters
            dip = Mathf.MoveTowards(dip, 0f, Time.deltaTime * 4f);
            float k = 1f + slow * 0.55f + fast * 0.3f - dip * 0.35f;
            l.intensity = baseI * Mathf.Max(0.3f, k);
            l.range = baseRange * (1f + slow * 0.12f);
            transform.localPosition = basePos + new Vector3(fast, Mathf.Abs(slow), -fast) * 0.06f;
        }
    }

    /// <summary>Slow drift and breathing for a fog / mist / haze layer.</summary>
    public class FogDrift : MonoBehaviour
    {
        private Vector3 basePos, baseScale; private float seed, period;

        private void Start()
        {
            basePos = transform.localPosition; baseScale = transform.localScale;
            seed = Random.value * 50f; period = Random.Range(15f, 30f);
        }

        private void Update()
        {
            float w = Time.time * Mathf.PI * 2f / period + seed;
            transform.localPosition = basePos + new Vector3(Mathf.Sin(w) * 0.4f, Mathf.Sin(w * 0.7f + 1f) * 0.12f, Mathf.Cos(w * 0.8f) * 0.4f);
            float b = 1f + 0.04f * Mathf.Sin(w * 1.3f + 2f);
            transform.localScale = new Vector3(baseScale.x * b, baseScale.y, baseScale.z * b);
        }
    }
}
