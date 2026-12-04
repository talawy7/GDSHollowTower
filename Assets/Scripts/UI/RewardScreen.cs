// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 5 Dec: Claude added sound calls (see Scripts/Audio).
// 27 Nov: Claude added Tala's card art (RewardData.cardArt) with animations:
//         cards rise in one by one, float, glow in their rarity color, lift and sparkle
//         on hover; the picked card flashes, bursts and flies into the witch.
//
// "Choose a reward" screen after the last wave of a floor (GDD: pick 1 of 3).
// The game pauses while it's open. Click a card (or press 1 / 2 / 3).
// All animation uses unscaled time because the game is paused.

using System;
using System.Collections.Generic;
using HollowTower.Core;
using HollowTower.Data;
using HollowTower.Run;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HollowTower.UI
{
    public class RewardScreen : MonoBehaviour
    {
        private List<RewardData> choices;
        private Action onDone;
        private bool picked;
        private bool art;

        public static bool IsOpen { get; private set; }

        // ---- art-mode state ----
        private const float CardHeight = 600f;
        private const float CardSpacing = 400f;
        private readonly List<CardView> cards = new List<CardView>();
        private readonly List<Particle> particles = new List<Particle>();
        private Image dim;
        private CanvasGroup header;
        private float openTime, pickTime = -1f;
        private int pickedIndex = -1;
        private Image shockwave;

        private class CardView
        {
            public RewardData reward;
            public RectTransform root, card;
            public CanvasGroup group;
            public Image glow, flash;
            public readonly List<Image> sparkles = new List<Image>();
            public CardHover hover;
            public Text key;
            public float baseX, hoverAmount;
        }

        private class Particle
        {
            public RectTransform rt;
            public Image img;
            public Vector2 velocity;
            public float age, life, spin;
        }

        public static void Show(List<RewardData> choices, Action onDone)
        {
            if (choices == null || choices.Count == 0) { onDone?.Invoke(); return; }
            var canvas = UIFactory.CreateCanvas("RewardScreen", 50);
            var screen = canvas.gameObject.AddComponent<RewardScreen>();
            screen.choices = choices;
            HollowTower.Audio.Sound.Play("SFX_Reward_Appear");
            screen.onDone = onDone;
            screen.art = choices.TrueForAll(r => r != null && r.cardArt != null);
            if (screen.art) screen.BuildArt();
            else screen.BuildPlain();
            IsOpen = true;
            GameInput.PushMenu();
        }

        // =====================================================================
        // Card art version (animated)
        // =====================================================================

        private void BuildArt()
        {
            var theme = UIFactory.Theme;
            openTime = Time.unscaledTime;

            dim = UIFactory.Dim(transform);
            SetAlpha(dim, 0f);

            var headerRt = UIFactory.Rect(transform, "Header");
            UIFactory.Stretch(headerRt);
            header = headerRt.gameObject.AddComponent<CanvasGroup>();
            header.alpha = 0f;
            header.blocksRaycasts = false;
            var title = UIFactory.Label(headerRt, "Choose your reward", 60, theme.title, TextAnchor.MiddleCenter);
            title.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            UIFactory.Center(title.rectTransform, new Vector2(1400, 90), new Vector2(0, 425));
            var star = UIFactory.Image(headerRt, "TitleStar", theme.title, null);
            star.sprite = MainMenuAnimator.Sparkle;
            star.raycastTarget = false;
            UIFactory.Center(star.rectTransform, new Vector2(44, 44), new Vector2(0, 370));
            var line = UIFactory.Image(headerRt, "TitleLine", WithAlpha(theme.title, 0.5f), null);
            line.raycastTarget = false;
            UIFactory.Center(line.rectTransform, new Vector2(520, 2), new Vector2(0, 370));
            var hint = UIFactory.Label(headerRt, "Rewards last until this run ends.   Click a card or press 1 / 2 / 3", 26, theme.textDim);
            hint.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            UIFactory.Center(hint.rectTransform, new Vector2(1400, 40), new Vector2(0, -440));

            float startX = -CardSpacing * (choices.Count - 1) * 0.5f;
            for (int i = 0; i < choices.Count; i++) cards.Add(BuildArtCard(choices[i], i, startX + i * CardSpacing));

            // Expanding light ring used when a card is picked.
            shockwave = UIFactory.Image(transform, "Shockwave", Color.white, null);
            shockwave.sprite = MainMenuAnimator.Soft;
            shockwave.raycastTarget = false;
            SetAlpha(shockwave, 0f);
        }

        private CardView BuildArtCard(RewardData r, int index, float x)
        {
            var sprite = r.cardArt;
            float w = CardHeight * sprite.rect.width / sprite.rect.height;
            var color = r.RarityColor;

            var root = UIFactory.Rect(transform, "Card_" + r.id);
            UIFactory.Center(root, new Vector2(w, CardHeight), new Vector2(x, -20));
            var view = new CardView { reward = r, root = root, baseX = x };
            view.group = root.gameObject.AddComponent<CanvasGroup>();
            view.group.alpha = 0f;

            // Rarity glow behind the card.
            view.glow = UIFactory.Image(root, "Glow", color, null);
            view.glow.sprite = MainMenuAnimator.Soft;
            view.glow.raycastTarget = false;
            UIFactory.Center(view.glow.rectTransform, new Vector2(w * 1.7f, CardHeight * 1.35f));

            // The card itself (clickable).
            var img = UIFactory.Image(root, "Art", Color.white, null);
            img.sprite = sprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            UIFactory.Stretch(img.rectTransform);
            view.card = img.rectTransform;
            var button = img.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => Pick(index));
            view.hover = img.gameObject.AddComponent<CardHover>();

            // White flash over the card when picked.
            view.flash = UIFactory.Image(root, "Flash", Color.white, null);
            view.flash.sprite = MainMenuAnimator.Soft;
            view.flash.raycastTarget = false;
            UIFactory.Center(view.flash.rectTransform, new Vector2(w * 1.3f, CardHeight * 1.1f));
            SetAlpha(view.flash, 0f);

            // Sparkles that twinkle around the edge on hover.
            Vector2[] spots = { new(-0.45f, 0.42f), new(0.46f, 0.30f), new(-0.48f, -0.18f), new(0.44f, -0.40f), new(0f, 0.52f), new(0.05f, -0.52f) };
            foreach (var s in spots)
            {
                var sp = UIFactory.Image(root, "Sparkle", Color.Lerp(color, Color.white, 0.5f), null);
                sp.sprite = MainMenuAnimator.Sparkle;
                sp.raycastTarget = false;
                UIFactory.Center(sp.rectTransform, new Vector2(46, 46), new Vector2(s.x * w, s.y * CardHeight));
                SetAlpha(sp, 0f);
                view.sparkles.Add(sp);
            }

            view.key = UIFactory.Label(root, $"[{index + 1}]", 26, UIFactory.Theme.textDim);
            UIFactory.Center(view.key.rectTransform, new Vector2(100, 40), new Vector2(0, -CardHeight * 0.5f - 30));
            return view;
        }

        private void UpdateArt()
        {
            float now = Time.unscaledTime;
            float t = now - openTime;
            float dt = Time.unscaledDeltaTime;

            // Fade in the dark background and the title.
            float intro = Mathf.Clamp01(t / 0.4f);
            if (pickTime < 0f)
            {
                SetAlpha(dim, UIFactory.Theme.screenDim.a * intro);
                header.alpha = Mathf.Clamp01((t - 0.15f) / 0.4f);
            }

            for (int i = 0; i < cards.Count; i++)
            {
                var c = cards[i];
                // Rise in, one after another (ease out with a little overshoot).
                float p = Mathf.Clamp01((t - 0.15f - i * 0.12f) / 0.55f);
                float e = EaseOutBack(p);
                float y = Mathf.LerpUnclamped(-700f, -20f, e);
                float rot = Mathf.LerpUnclamped((i - 1) * -10f, 0f, e);
                float scale = Mathf.LerpUnclamped(0.85f, 1f, e);
                float alpha = Mathf.Clamp01(p * 2.5f);

                // Gentle floating.
                y += Mathf.Sin(now * 1.6f + i * 1.7f) * 6f * p;
                rot += Mathf.Sin(now * 1.1f + i) * 0.8f * p;

                // Hover: lift, grow, brighter glow, sparkles.
                bool canHover = pickTime < 0f && p >= 1f;
                float targetHover = canHover && c.hover.IsOver ? 1f : 0f;
                c.hoverAmount = Mathf.MoveTowards(c.hoverAmount, targetHover, dt * 6f);
                float h = Smooth(c.hoverAmount);
                y += 28f * h;
                scale *= 1f + 0.07f * h;
                if (c.hover.IsOver && canHover) c.root.SetAsLastSibling();

                float pulse = 0.5f + 0.5f * Mathf.Sin(now * 2.4f + i);
                SetAlpha(c.glow, (0.22f + 0.1f * pulse + 0.45f * h) * alpha);
                for (int s = 0; s < c.sparkles.Count; s++)
                {
                    float tw = Mathf.Repeat(now * 0.9f + s * 0.37f + i * 0.21f, 1f);
                    float a = tw < 0.35f ? Mathf.Sin(tw / 0.35f * Mathf.PI) : 0f;
                    SetAlpha(c.sparkles[s], a * h);
                    float ss = 0.5f + a * 0.7f;
                    c.sparkles[s].rectTransform.localScale = new Vector3(ss, ss, 1f);
                    c.sparkles[s].rectTransform.localRotation = Quaternion.Euler(0, 0, now * 40f + s * 30f);
                }

                float x = c.baseX;
                if (pickTime >= 0f) ApplyPickAnimation(i, c, now - pickTime, ref x, ref y, ref rot, ref scale, ref alpha);

                c.root.anchoredPosition = new Vector2(x, y);
                c.root.localRotation = Quaternion.Euler(0, 0, rot);
                c.root.localScale = new Vector3(scale, scale, 1f);
                c.group.alpha = alpha;
                c.key.enabled = pickTime < 0f;
            }

            UpdateParticles(dt);

            if (pickTime >= 0f)
            {
                float pt = now - pickTime;
                // Light ring expanding from the picked card.
                float sw = Mathf.Clamp01((pt - 0.1f) / 0.6f);
                var swColor = cards[pickedIndex].reward.RarityColor;
                swColor.a = (1f - sw) * 0.6f * (sw > 0f ? 1f : 0f);
                shockwave.color = swColor;
                float size = Mathf.Lerp(200f, 1500f, Smooth(sw));
                shockwave.rectTransform.sizeDelta = new Vector2(size, size);
                shockwave.rectTransform.anchoredPosition = new Vector2(0, -20);

                // Fade everything out at the end.
                float outT = Mathf.Clamp01((pt - 0.85f) / 0.35f);
                SetAlpha(dim, UIFactory.Theme.screenDim.a * (1f - outT));
                header.alpha = 1f - Mathf.Clamp01(pt / 0.3f);
                if (pt >= 1.25f) Finish();
            }
        }

        /// <summary>Picked card: to the middle, flash, burst, then shrink and fly up. Others fall away.</summary>
        private void ApplyPickAnimation(int i, CardView c, float pt, ref float x, ref float y, ref float rot, ref float scale, ref float alpha)
        {
            if (i != pickedIndex)
            {
                float f = Smooth(Mathf.Clamp01(pt / 0.4f));
                y -= 260f * f;
                rot += (c.baseX < 0 ? 12f : -12f) * f;
                alpha *= 1f - f;
                return;
            }

            float toCenter = Smooth(Mathf.Clamp01(pt / 0.3f));
            x = Mathf.Lerp(c.baseX, 0f, toCenter);
            y = Mathf.Lerp(y, 0f, toCenter);
            rot = Mathf.Lerp(rot, 0f, toCenter);
            scale = Mathf.Lerp(scale, 1.15f, toCenter);

            // Flash peaks quickly, then fades.
            float flash = pt < 0.12f ? pt / 0.12f : Mathf.Clamp01(1f - (pt - 0.12f) / 0.45f);
            SetAlpha(c.flash, flash * 0.85f);
            SetAlpha(c.glow, 0.9f * Mathf.Clamp01(1f - (pt - 0.3f) / 0.6f));

            // Shrink and fly up into the witch.
            float fly = Mathf.Clamp01((pt - 0.6f) / 0.5f);
            float fe = fly * fly;
            scale *= Mathf.Lerp(1f, 0.25f, fe);
            y += 520f * fe;
            alpha *= 1f - fe;
        }

        private void SpawnBurst(Color color)
        {
            for (int k = 0; k < 30; k++)
            {
                var img = UIFactory.Image(transform, "Burst", Color.Lerp(color, Color.white, UnityEngine.Random.value * 0.5f), null);
                img.sprite = UnityEngine.Random.value < 0.5f ? MainMenuAnimator.Sparkle : MainMenuAnimator.Soft;
                img.raycastTarget = false;
                float size = UnityEngine.Random.Range(14f, 42f);
                UIFactory.Center(img.rectTransform, new Vector2(size, size), new Vector2(0, -20));
                float ang = UnityEngine.Random.value * Mathf.PI * 2f;
                float speed = UnityEngine.Random.Range(350f, 900f);
                particles.Add(new Particle
                {
                    rt = img.rectTransform, img = img,
                    velocity = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * speed,
                    life = UnityEngine.Random.Range(0.5f, 0.9f),
                    spin = UnityEngine.Random.Range(-360f, 360f),
                });
            }
        }

        private void UpdateParticles(float dt)
        {
            for (int k = particles.Count - 1; k >= 0; k--)
            {
                var p = particles[k];
                p.age += dt;
                if (p.age >= p.life) { Destroy(p.rt.gameObject); particles.RemoveAt(k); continue; }
                p.velocity *= Mathf.Exp(-3.5f * dt);
                p.rt.anchoredPosition += p.velocity * dt;
                p.rt.localRotation = Quaternion.Euler(0, 0, p.rt.localEulerAngles.z + p.spin * dt);
                SetAlpha(p.img, 1f - p.age / p.life);
            }
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.4f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        private static float Smooth(float x) => x * x * (3f - 2f * x);

        private static void SetAlpha(Graphic g, float a)
        {
            var c = g.color;
            c.a = a;
            g.color = c;
        }

        private static Color WithAlpha(Color c, float a) { c.a = a; return c; }

        // =====================================================================
        // Plain version (used when a reward has no card art yet)
        // =====================================================================

        private void BuildPlain()
        {
            var theme = UIFactory.Theme;
            UIFactory.Dim(transform);

            var title = UIFactory.Label(transform, "Choose your reward", 52, theme.title, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Center(title.rectTransform, new Vector2(1400, 90), new Vector2(0, 360));
            var sub = UIFactory.Label(transform, "Rewards last until this run ends.   (click a card or press 1 / 2 / 3)", 24, theme.textDim);
            UIFactory.Center(sub.rectTransform, new Vector2(1400, 40), new Vector2(0, 300));

            var row = UIFactory.Rect(transform, "Cards");
            UIFactory.Center(row, new Vector2(1500, 500), new Vector2(0, -40));
            UIFactory.HorizontalList(row, 50f);

            for (int i = 0; i < choices.Count; i++) BuildPlainCard(row, choices[i], i);
        }

        private void BuildPlainCard(Transform parent, RewardData r, int index)
        {
            var theme = UIFactory.Theme;
            var border = UIFactory.Image(parent, "Card_" + r.id, r.RarityColor);
            UIFactory.Size(border, 420, 500);
            var btn = border.gameObject.AddComponent<Button>();
            btn.targetGraphic = border;
            var c = btn.colors;
            c.normalColor = new Color(1, 1, 1, 0.75f);
            c.highlightedColor = Color.white;
            c.selectedColor = Color.white;
            c.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
            btn.colors = c;
            btn.onClick.AddListener(() => Pick(index));

            var inner = UIFactory.Image(border.transform, "Inner", theme.panel, theme.cardSprite);
            UIFactory.Stretch(inner.rectTransform, 4f);
            inner.raycastTarget = false;

            var rarity = UIFactory.Label(inner.transform, r.rarity.ToString().ToUpper(), 20, r.RarityColor, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(rarity.rectTransform, 0.88f, 0.97f);

            if (r.icon != null)
            {
                var icon = UIFactory.Image(inner.transform, "Icon", Color.white, null);
                icon.sprite = r.icon;
                icon.type = Image.Type.Simple;
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                Place(icon.rectTransform, 0.55f, 0.86f);
            }
            else
            {
                var glyph = UIFactory.Label(inner.transform, Glyph(r), 96, r.RarityColor, TextAnchor.MiddleCenter, FontStyle.Bold);
                Place(glyph.rectTransform, 0.55f, 0.86f);
            }

            var name = UIFactory.Label(inner.transform, r.displayName, 34, theme.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            Place(name.rectTransform, 0.42f, 0.55f);
            var desc = UIFactory.Label(inner.transform, r.description, 24, theme.textDim, TextAnchor.UpperCenter);
            Place(desc.rectTransform, 0.10f, 0.40f);
            var key = UIFactory.Label(inner.transform, $"[{index + 1}]", 22, theme.textDim);
            Place(key.rectTransform, 0.01f, 0.09f);
        }

        private static void Place(RectTransform rt, float yMin, float yMax)
        {
            rt.anchorMin = new Vector2(0f, yMin);
            rt.anchorMax = new Vector2(1f, yMax);
            rt.offsetMin = new Vector2(24, 0);
            rt.offsetMax = new Vector2(-24, 0);
        }

        /// <summary>Placeholder symbol until real icons are added.</summary>
        private static string Glyph(RewardData r)
        {
            if (r.modifiers.Count == 0) return "?";
            return r.modifiers[0].effect switch
            {
                RewardEffect.Heal => "+",
                RewardEffect.MaxHealth => "+",
                RewardEffect.HealPerKill => "+",
                RewardEffect.MoveSpeed => "»",
                RewardEffect.DodgeCooldown => "»",
                RewardEffect.DeliveryCooldown => "E",
                RewardEffect.ChainCharge => "Q",
                _ => "*",
            };
        }

        // =====================================================================
        // Shared
        // =====================================================================

        private void Update()
        {
            if (art) UpdateArt();

            var kb = Keyboard.current;
            if (kb == null || picked) return;
            if (art && Time.unscaledTime - openTime < 0.5f) return; // let the cards arrive first
            if (kb.digit1Key.wasPressedThisFrame) Pick(0);
            else if (kb.digit2Key.wasPressedThisFrame) Pick(1);
            else if (kb.digit3Key.wasPressedThisFrame) Pick(2);
        }

        private void Pick(int index)
        {
            if (picked || index < 0 || index >= choices.Count) return;
            if (art && Time.unscaledTime - openTime < 0.5f) return;
            picked = true;
            HollowTower.Audio.Sound.Play("SFX_Reward_Pick");
            RunManager.Instance.AddReward(choices[index]);

            if (art)
            {
                // Play the pick animation, then close (see UpdateArt).
                pickedIndex = index;
                pickTime = Time.unscaledTime;
                cards[index].root.SetAsLastSibling();
                SpawnBurst(choices[index].RarityColor);
                return;
            }
            Finish();
        }

        private void Finish()
        {
            if (!IsOpen) return;
            Close();
            if (pickedIndex >= 0) PlayerGainEffect(choices[pickedIndex].RarityColor);
            onDone?.Invoke();
        }

        /// <summary>Glow burst and ring on the witch when the reward reaches her.</summary>
        private static void PlayerGainEffect(Color color)
        {
            var player = FindAnyObjectByType<HollowTower.Player.PlayerController>();
            if (player == null) return;
            var health = player.GetComponent<Health>();
            Vector3 center = health != null ? HollowTower.Spells.SpellVisuals.CenterOf(health) : player.transform.position + Vector3.up;
            HollowTower.Spells.SpellVisuals.Burst(center, color, 2.2f);
            HollowTower.Spells.SpellVisuals.Ring(HollowTower.Spells.SpellVisuals.GroundBelow(center), color, 2.5f);
        }

        private void Close()
        {
            IsOpen = false;
            GameInput.PopMenu();
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            // Scene changed while open: make sure the game isn't left paused.
            if (IsOpen) { IsOpen = false; GameInput.PopMenu(); }
        }
    }

    /// <summary>Tells the reward screen whether the mouse is over a card.</summary>
    public class CardHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public bool IsOver { get; private set; }
        public void OnPointerEnter(PointerEventData e) => IsOver = true;
        public void OnPointerExit(PointerEventData e) => IsOver = false;
        private void OnDisable() => IsOver = false;
    }
}
