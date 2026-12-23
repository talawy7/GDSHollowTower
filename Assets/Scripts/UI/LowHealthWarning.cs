// AI-assisted: Claude (Anthropic) wrote this script.
// Team changes: (none yet)
// 18 Dec (Tala: "low health warning"): when the witch is under 25 % health:
//   - a red glow pulses around the edges of the screen, in time with a heartbeat
//   - a soft heartbeat plays (lub-dub), faster and a bit louder the lower her health
//   The heartbeat sound is made in code (no sound file needed) and follows the Effects volume in Settings.
//   It stays off in menus, in the Cell, while she is dead and when her health is fine.
//   Creates itself in every scene that has the player; nothing to place in scenes.
// 18 Dec (Tala: "don't make the screen that red, it's distracting"): much softer: a thin dark-red edge at about a
//   third of the strength, with only a gentle pulse.

using HollowTower.Core;
using HollowTower.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HollowTower.UI
{
    public class LowHealthWarning : MonoBehaviour
    {
        private const float Threshold = 0.25f;

        private Health health;
        private Image glow;
        private CanvasGroup group;
        private AudioSource source;
        private AudioClip beat;
        private float strength, nextBeat, pulse;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded += (s, m) => Spawn();
            Spawn();
        }

        private static void Spawn()
        {
            if (FindAnyObjectByType<LowHealthWarning>() != null) return;
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc == null) return;
            var go = new GameObject("LowHealthWarning");
            go.AddComponent<LowHealthWarning>().health = pc.GetComponent<Health>();
        }

        private void Start()
        {
            // Screen-edge glow on its own canvas, under menus.
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            group.alpha = 0f;
            var img = new GameObject("Glow").AddComponent<Image>();
            img.transform.SetParent(transform, false);
            img.raycastTarget = false;
            img.sprite = MakeVignette();
            img.color = new Color(0.45f, 0.01f, 0.02f, 1f); // 18 Dec: darker red
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            glow = img;

            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = HollowTower.Audio.SoundManager.Group("SFX"); // 23 Dec: through the mixer
            source.ignoreListenerPause = false;
            beat = MakeHeartbeat();
        }

        private void Update()
        {
            if (health == null)
            {
                var pc = FindAnyObjectByType<PlayerController>();
                if (pc != null) health = pc.GetComponent<Health>();
            }
            bool cell = SceneManager.GetActiveScene().name == "Cell";
            bool low = health != null && !health.IsDead && !cell && !GameInput.MenuOpen && Time.timeScale > 0.01f
                       && health.Current <= health.Max * Threshold;
            float frac = health != null && health.Max > 0f ? Mathf.Clamp01(health.Current / health.Max) : 1f;
            float danger = low ? Mathf.Lerp(1f, 0.55f, frac / Threshold) : 0f; // 1 at 0 hp, 0.55 at 25 %

            strength = Mathf.MoveTowards(strength, danger, Time.unscaledDeltaTime * 2f);
            pulse = Mathf.MoveTowards(pulse, 0f, Time.unscaledDeltaTime * 2.2f);

            if (low && Time.unscaledTime >= nextBeat)
            {
                float interval = Mathf.Lerp(0.6f, 1.05f, frac / Threshold); // faster when lower
                nextBeat = Time.unscaledTime + interval;
                pulse = 1f;
                if (source != null && beat != null)
                    source.PlayOneShot(beat, Mathf.Lerp(0.55f, 0.35f, frac / Threshold) * GameSettings.SfxVolume);
            }
            if (!low) nextBeat = Mathf.Min(nextBeat, Time.unscaledTime + 0.2f);

            if (group != null) group.alpha = strength * (0.22f + 0.12f * pulse); // 18 Dec: soft, max about 0.34
        }

        /// <summary>A white frame that is clear in the middle and solid at the edges (tinted red by the Image).</summary>
        private static Sprite MakeVignette()
        {
            const int w = 256, h = 144;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "LowHealthVignette" };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = (x + 0.5f) / w * 2f - 1f, v = (y + 0.5f) / h * 2f - 1f;
                    float d = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)) * 0.6f + new Vector2(u, v).magnitude * 0.4f;
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1.08f, d)); // 18 Dec: only the outer edge
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        /// <summary>A soft low "lub-dub" made from two short decaying low tones.</summary>
        private static AudioClip MakeHeartbeat()
        {
            const int rate = 44100;
            int n = (int)(rate * 0.5f);
            var data = new float[n];
            void Thump(float start, float freq, float amp)
            {
                int s0 = (int)(start * rate);
                for (int i = 0; i < (int)(0.16f * rate) && s0 + i < n; i++)
                {
                    float t = i / (float)rate;
                    float env = Mathf.Exp(-t * 28f) * Mathf.Min(1f, t * 400f);
                    float f = freq * (1f - t * 1.5f); // pitch drops a little, like a thump
                    data[s0 + i] += Mathf.Sin(2f * Mathf.PI * f * t) * env * amp;
                }
            }
            Thump(0f, 62f, 0.9f);     // lub
            Thump(0.17f, 55f, 0.65f); // dub
            var clip = AudioClip.Create("Heartbeat", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
