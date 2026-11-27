// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Brings the main menu picture to life, all in code (no extra art needed):
//   - slow "breathing" zoom + a little mouse parallax
//   - flickering glow on the flames (UITheme.menuFlameSpots)
//   - fog drifting around the tower's base (UITheme.menuFogColor / menuFogStrength)
//   - darker tower (UITheme.menuTowerShade / menuTowerShadeStrength)
//   - embers floating up
//   - twinkling stars on the title (UITheme.menuTwinkleSpots)
//   - a faint lightning flash in the clouds now and then
//   - fade in from black at the start
//   - drifting clouds, if the picture uses the MenuCloudFlow material
//   - parallax cloud layers (UITheme.menuCloudLayers): background and middle clouds
//     drift behind the tower (UITheme.menuForeground = picture with the sky cut out),
//     foreground clouds drift faster in front of the tower's base
// Uses unscaled time, so it keeps moving even when the game is paused.
// MainMenu adds this automatically when the menu picture is set in UITheme.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HollowTower.UI
{
    public class MainMenuAnimator : MonoBehaviour
    {
        [Header("Motion")]
        public float breatheScale = 0.015f;
        public float breatheSpeed = 0.22f;
        public float parallaxPixels = 14f;

        [Header("Effects")]
        public int emberCount = 45;
        public int fogBands = 7;
        public float lightningMinDelay = 7f, lightningMaxDelay = 16f;

        private RectTransform mover;    // the zoomed / moved layer (picture + everything on it)
        private RectTransform art;      // the picture's own rect (keeps the picture's aspect)
        private RectTransform overlay;  // full screen, not zoomed (embers, flash, fade)

        private Vector2 parallax;
        private readonly List<(Image img, RectTransform rt, float seed, float size)> flames = new List<(Image, RectTransform, float, float)>();
        private readonly List<(Image img, RectTransform rt, float seed)> twinkles = new List<(Image, RectTransform, float)>();
        private readonly List<Fog> fog = new List<Fog>();
        private readonly List<Ember> embers = new List<Ember>();
        private Image flash, fade, titleGlow, artImage;
        private static readonly int MenuTimeId = Shader.PropertyToID("_MenuTime");
        private float nextLightning, lightningTime = -10f, startTime;

        private class Cloud { public RectTransform rt; public Image img; public float x, y, w, h, speed; }
        private class CloudLayerState { public MenuCloudLayer cfg; public RectTransform rt; public readonly List<Cloud> clouds = new List<Cloud>(); }
        private readonly List<CloudLayerState> cloudLayers = new List<CloudLayerState>();
        private float artAspect = 16f / 9f; // picture width / height

        private class Fog { public RectTransform rt; public Image img; public float speed, y, alpha, seed; }
        private class Ember { public RectTransform rt; public Image img; public float life, age, speed, sway, seed, size; }

        private static Sprite soft, sparkle;

        /// <summary>Soft round glow (white center fading to transparent).</summary>
        public static Sprite Soft => soft != null ? soft : soft = MakeSprite(64, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return Mathf.Clamp01(1f - r) * Mathf.Clamp01(1f - r);
        });

        /// <summary>Four-point star for twinkles.</summary>
        public static Sprite Sparkle => sparkle != null ? sparkle : sparkle = MakeSprite(64, (x, y) =>
        {
            float core = Mathf.Exp(-(x * x + y * y) * 30f);
            float h = Mathf.Exp(-(y * y * 900f + x * x * 4f));
            float v = Mathf.Exp(-(x * x * 900f + y * y * 4f));
            return Mathf.Clamp01(core + h + v);
        });

        private static Sprite MakeSprite(int size, System.Func<float, float, float> alpha)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float fx = (x + 0.5f) / size * 2f - 1f, fy = (y + 0.5f) / size * 2f - 1f;
                    tex.SetPixel(x, y, new Color(1, 1, 1, alpha(fx, fy)));
                }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        public void Setup(RectTransform mover, RectTransform art, RectTransform overlay)
        {
            this.mover = mover;
            this.art = art;
            this.overlay = overlay;
            artImage = art.GetComponent<Image>();
            var theme = UIFactory.Theme;
            startTime = Time.unscaledTime;

            if (theme.menuBackground != null)
                artAspect = theme.menuBackground.rect.width / theme.menuBackground.rect.height;

            // Layers, back to front: far clouds, middle clouds, tower cut-out, glows, near clouds.
            bool hasClouds = theme.menuClouds != null && theme.menuClouds.Length > 0 && theme.menuCloudLayers != null;
            if (hasClouds)
                foreach (var layer in theme.menuCloudLayers)
                    if (!layer.inFront) CreateCloudLayer(art, layer);

            if (theme.menuForeground != null)
            {
                var front = UIFactory.Image(art, "TowerCutout", Color.white, null);
                front.sprite = theme.menuForeground;
                front.type = Image.Type.Simple;
                front.raycastTarget = false;
                UIFactory.Stretch(front.rectTransform);
            }

            // Shadow over the tower and ruins only (not the title, buttons or the lit windows).
            if (theme.menuTowerShade != null && theme.menuTowerShadeStrength > 0f)
            {
                var shade = UIFactory.Image(art, "TowerShade", new Color(1f, 1f, 1f, theme.menuTowerShadeStrength), null);
                shade.sprite = theme.menuTowerShade;
                shade.type = Image.Type.Simple;
                shade.raycastTarget = false;
                UIFactory.Stretch(shade.rectTransform);
            }

            // Title: a very soft light behind the lettering that slowly pulses.
            titleGlow = Glow(art, "TitleGlow", new Vector2(0.31f, 0.70f), new Vector2(0.42f, 0.30f), theme.menuGlow);

            foreach (var p in theme.menuFlameSpots)
            {
                var img = Glow(art, "Flame", p, new Vector2(0.075f, 0.13f), theme.menuFlame);
                flames.Add((img, img.rectTransform, Random.value * 100f, 1f));
            }

            if (hasClouds)
                foreach (var layer in theme.menuCloudLayers)
                    if (layer.inFront) CreateCloudLayer(art, layer);

            for (int i = 0; i < fogBands; i++)
            {
                var img = UIFactory.Image(art, "Fog", theme.menuFogColor, null);
                img.sprite = Soft;
                img.raycastTarget = false;
                var f = new Fog
                {
                    rt = img.rectTransform, img = img,
                    speed = Random.Range(0.006f, 0.014f) * (i % 2 == 0 ? 1f : -1f),
                    y = Mathf.Lerp(0.0f, 0.34f, i / Mathf.Max(1f, fogBands - 1f)) + Random.Range(-0.03f, 0.03f),
                    alpha = Random.Range(0.6f, 1f) * theme.menuFogStrength,
                    seed = Random.value,
                };
                f.rt.anchorMin = new Vector2(0, f.y - 0.12f);
                f.rt.anchorMax = new Vector2(0, f.y + 0.12f);
                fog.Add(f);
            }

            foreach (var p in theme.menuTwinkleSpots)
            {
                var img = UIFactory.Image(art, "Twinkle", Color.white, null);
                img.sprite = Sparkle;
                img.raycastTarget = false;
                SetArea(img.rectTransform, p, new Vector2(0.035f, 0.065f));
                twinkles.Add((img, img.rectTransform, Random.value * 10f));
            }

            for (int i = 0; i < emberCount; i++)
            {
                var img = UIFactory.Image(overlay, "Ember", theme.menuFlame, null);
                img.sprite = Soft;
                img.raycastTarget = false;
                var e = new Ember { rt = img.rectTransform, img = img };
                ResetEmber(e, randomAge: true);
                embers.Add(e);
            }

            flash = UIFactory.Image(overlay, "LightningFlash", new Color(0.9f, 0.85f, 1f, 0f), null);
            UIFactory.Stretch(flash.rectTransform);
            flash.raycastTarget = false;
            nextLightning = Time.unscaledTime + Random.Range(3f, 6f);

            fade = UIFactory.Image(overlay, "FadeIn", Color.black, null);
            UIFactory.Stretch(fade.rectTransform);
            fade.raycastTarget = false;
        }

        private void CreateCloudLayer(RectTransform parent, MenuCloudLayer cfg)
        {
            var state = new CloudLayerState { cfg = cfg, rt = UIFactory.Rect(parent, "Clouds_" + cfg.name) };
            UIFactory.Stretch(state.rt);
            for (int i = 0; i < cfg.count; i++)
            {
                var img = UIFactory.Image(state.rt, "Cloud", Color.white, null);
                img.raycastTarget = false;
                img.type = Image.Type.Simple;
                var c = new Cloud { rt = img.rectTransform, img = img };
                // Spread the first clouds over the whole width so the sky isn't empty at the start.
                float slot = (i + Random.Range(0.1f, 0.9f)) / cfg.count;
                RespawnCloud(c, cfg, Mathf.Lerp(-0.25f, 1f, slot));
                state.clouds.Add(c);
            }
            cloudLayers.Add(state);
        }

        /// <summary>New random cloud. x = null: just off the left edge.</summary>
        private void RespawnCloud(Cloud c, MenuCloudLayer cfg, float? x)
        {
            var sprites = UIFactory.Theme.menuClouds;
            var sprite = sprites[Random.Range(0, sprites.Length)];
            c.img.sprite = sprite;
            var col = cfg.tint;
            col.a = cfg.alpha * Random.Range(0.8f, 1f);
            c.img.color = col;
            c.h = Random.Range(cfg.heightRange.x, cfg.heightRange.y);
            c.w = c.h * (sprite.rect.width / sprite.rect.height) / artAspect;
            c.y = Random.Range(cfg.yRange.x, cfg.yRange.y);
            c.speed = cfg.speed * Random.Range(0.8f, 1.2f);
            c.x = x ?? -c.w - Random.Range(0.02f, 0.25f);
            PlaceCloud(c);
        }

        private static void PlaceCloud(Cloud c)
        {
            c.rt.anchorMin = new Vector2(c.x, c.y - c.h * 0.5f);
            c.rt.anchorMax = new Vector2(c.x + c.w, c.y + c.h * 0.5f);
            c.rt.offsetMin = c.rt.offsetMax = Vector2.zero;
        }

        private static Image Glow(Transform parent, string name, Vector2 center, Vector2 size, Color color)
        {
            var img = UIFactory.Image(parent, name, color, null);
            img.sprite = Soft;
            img.raycastTarget = false;
            SetArea(img.rectTransform, center, size);
            return img;
        }

        /// <summary>Places a rect by center and size, both as 0-1 of the parent.</summary>
        private static void SetArea(RectTransform rt, Vector2 center, Vector2 size)
        {
            rt.anchorMin = center - size * 0.5f;
            rt.anchorMax = center + size * 0.5f;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private void ResetEmber(Ember e, bool randomAge)
        {
            e.life = Random.Range(5f, 11f);
            e.age = randomAge ? Random.Range(0f, e.life) : 0f;
            e.speed = Random.Range(0.03f, 0.08f);
            e.sway = Random.Range(0.005f, 0.02f);
            e.seed = Random.value * 100f;
            e.size = Random.Range(5f, 14f);
            // Embers rise mostly from the tower side and the bottom.
            float x = Random.value < 0.7f ? Random.Range(0.45f, 1f) : Random.Range(0f, 0.45f);
            e.rt.anchorMin = e.rt.anchorMax = new Vector2(x, Random.Range(-0.05f, 0.3f));
            e.rt.sizeDelta = Vector2.one * e.size;
            e.img.color = Color.Lerp(UIFactory.Theme.menuFlame, UIFactory.Theme.menuGlow, Random.value * 0.6f);
        }

        private void Update()
        {
            if (mover == null) return;
            float t = Time.unscaledTime;
            float dt = Time.unscaledDeltaTime;
            if (artImage != null && artImage.material != null && artImage.material.HasProperty(MenuTimeId))
                artImage.material.SetFloat(MenuTimeId, t);

            // Breathing zoom + parallax (the 1.04 base keeps the picture's edges off screen).
            float scale = 1.04f + breatheScale * Mathf.Sin(t * breatheSpeed);
            mover.localScale = new Vector3(scale, scale, 1f);
            Vector2 target = Vector2.zero;
            if (Mouse.current != null && Screen.width > 0)
            {
                Vector2 m = Mouse.current.position.ReadValue();
                Vector2 n = new Vector2(m.x / Screen.width - 0.5f, m.y / Screen.height - 0.5f);
                target = -n * parallaxPixels * 2f;
            }
            parallax = Vector2.Lerp(parallax, target, 1f - Mathf.Exp(-3f * dt));
            mover.anchoredPosition = parallax + new Vector2(Mathf.Sin(t * 0.13f) * 6f, Mathf.Cos(t * 0.11f) * 4f);

            // Cloud layers drift left to right at their own speed and wrap around.
            foreach (var layer in cloudLayers)
            {
                layer.rt.anchoredPosition = parallax * (layer.cfg.parallax - 1f);
                foreach (var c in layer.clouds)
                {
                    c.x += c.speed * dt;
                    if (c.x > 1.02f) RespawnCloud(c, layer.cfg, null);
                    else PlaceCloud(c);
                }
            }

            // Title glow pulse.
            if (titleGlow != null) SetAlpha(titleGlow, 0.05f + 0.04f * (0.5f + 0.5f * Mathf.Sin(t * 0.8f)));

            // Flames flicker.
            foreach (var f in flames)
            {
                float n = Mathf.PerlinNoise(f.seed, t * 3.5f);
                SetAlpha(f.img, Mathf.Lerp(0.18f, 0.55f, n));
                float s = Mathf.Lerp(0.85f, 1.15f, Mathf.PerlinNoise(f.seed + 7f, t * 2.2f));
                f.rt.localScale = new Vector3(s, s, 1f);
            }

            // Fog drifts sideways and wraps around.
            foreach (var f in fog)
            {
                float x = Mathf.Repeat(f.seed + t * f.speed, 1.6f) - 0.3f;
                f.rt.anchorMin = new Vector2(x - 0.35f, f.rt.anchorMin.y);
                f.rt.anchorMax = new Vector2(x + 0.35f, f.rt.anchorMax.y);
                f.rt.offsetMin = f.rt.offsetMax = Vector2.zero;
                SetAlpha(f.img, f.alpha * (0.7f + 0.3f * Mathf.Sin(t * 0.3f + f.seed * 10f)));
            }

            // Title stars twinkle now and then.
            foreach (var tw in twinkles)
            {
                float phase = Mathf.Repeat(t * 0.35f + tw.seed, 1f);
                float a = phase < 0.25f ? Mathf.Sin(phase / 0.25f * Mathf.PI) : 0f;
                SetAlpha(tw.img, a * 0.9f);
                float s = 0.6f + a * 0.6f;
                tw.rt.localScale = new Vector3(s, s, 1f);
                tw.rt.localRotation = Quaternion.Euler(0, 0, t * 20f);
            }

            // Embers rise, sway and fade.
            foreach (var e in embers)
            {
                e.age += dt;
                if (e.age >= e.life) { ResetEmber(e, false); continue; }
                var p = e.rt.anchorMin;
                p.y += e.speed * dt;
                p.x += Mathf.Sin(t * 1.3f + e.seed) * e.sway * dt;
                e.rt.anchorMin = e.rt.anchorMax = p;
                float k = e.age / e.life;
                SetAlpha(e.img, Mathf.Sin(k * Mathf.PI) * (0.5f + 0.5f * Mathf.PerlinNoise(e.seed, t * 4f)));
            }

            // Lightning: a quick double flash.
            if (t >= nextLightning)
            {
                lightningTime = t;
                nextLightning = t + Random.Range(lightningMinDelay, lightningMaxDelay);
            }
            float lt = t - lightningTime;
            float fl = lt < 0.08f ? 1f : lt < 0.16f ? 0.2f : lt < 0.24f ? 0.7f : Mathf.Max(0f, 1f - (lt - 0.24f) * 3f) * 0.5f;
            SetAlpha(flash, lt < 0.6f ? fl * 0.09f : 0f);

            // Fade in from black.
            if (fade != null)
            {
                float a = 1f - Mathf.Clamp01((t - startTime) / 1.6f);
                SetAlpha(fade, a);
                if (a <= 0f) { Destroy(fade.gameObject); fade = null; }
            }
        }

        private static void SetAlpha(Image img, float a)
        {
            var c = img.color;
            c.a = a;
            img.color = c;
        }
    }
}
