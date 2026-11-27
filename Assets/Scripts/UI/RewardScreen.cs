// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// "Choose a reward" screen after the last wave of a floor (GDD: pick 1 of 3).
// The game pauses while it's open. Click a card (or press 1 / 2 / 3).
// Card look comes from UITheme (cardSprite) + each reward's icon and rarity color.

using System;
using System.Collections.Generic;
using HollowTower.Core;
using HollowTower.Data;
using HollowTower.Run;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HollowTower.UI
{
    public class RewardScreen : MonoBehaviour
    {
        private List<RewardData> choices;
        private Action onDone;
        private bool picked;

        public static bool IsOpen { get; private set; }

        public static void Show(List<RewardData> choices, Action onDone)
        {
            if (choices == null || choices.Count == 0) { onDone?.Invoke(); return; }
            var canvas = UIFactory.CreateCanvas("RewardScreen", 50);
            var screen = canvas.gameObject.AddComponent<RewardScreen>();
            screen.choices = choices;
            screen.onDone = onDone;
            screen.Build();
            IsOpen = true;
            GameInput.PushMenu();
        }

        private void Build()
        {
            var theme = UIFactory.Theme;
            UIFactory.Dim(transform);

            var title = UIFactory.Label(transform, "The ink answers. Choose one.", 52, theme.title, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Center(title.rectTransform, new Vector2(1400, 90), new Vector2(0, 360));
            var sub = UIFactory.Label(transform, "Rewards last until this run ends.   (click a card or press 1 / 2 / 3)", 24, theme.textDim);
            UIFactory.Center(sub.rectTransform, new Vector2(1400, 40), new Vector2(0, 300));

            var row = UIFactory.Rect(transform, "Cards");
            UIFactory.Center(row, new Vector2(1500, 500), new Vector2(0, -40));
            UIFactory.HorizontalList(row, 50f);

            for (int i = 0; i < choices.Count; i++) BuildCard(row, choices[i], i);
        }

        private void BuildCard(Transform parent, RewardData r, int index)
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
                RewardEffect.MaxHealth => "♥",
                RewardEffect.HealPerKill => "♥",
                RewardEffect.MoveSpeed => "»",
                RewardEffect.DodgeCooldown => "»",
                RewardEffect.DeliveryCooldown => "E",
                RewardEffect.ChainCharge => "Q",
                RewardEffect.FireDamage => "▲",
                RewardEffect.IceDamage => "◆",
                RewardEffect.LightningDamage => "ϟ",
                _ => "✦",
            };
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || picked) return;
            if (kb.digit1Key.wasPressedThisFrame) Pick(0);
            else if (kb.digit2Key.wasPressedThisFrame) Pick(1);
            else if (kb.digit3Key.wasPressedThisFrame) Pick(2);
        }

        private void Pick(int index)
        {
            if (picked || index < 0 || index >= choices.Count) return;
            picked = true;
            RunManager.Instance.AddReward(choices[index]);
            Close();
            onDone?.Invoke();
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
}
