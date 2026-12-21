// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 9 Dec: Claude made the element slots skip a missing slot instead of throwing every frame.
// 10 Dec: Claude: during the Warden fight the floor line says "The Warden", not "Cleared".
// 11 Dec: Claude: removed the Dodge (Space) icon next to the skill icons (Tala asked). Dodge itself is unchanged.
// 12 Dec: Claude: no health bar in the tutorial room (Tala: the player doesn't need it there; you can't die there).
// 14 Dec: Claude: Soul Ink shows your real total (saved ink + this run's ink). Before, the Cell still showed the last
//   run's ink (Tala: "it says 20 but the upgrade page says 30").
// 14 Dec: Claude: top-right uses Tala's new plates (UITheme.hudInkPlate / hudFloorPlate): the Soul Ink plate with the
//   star and the teal soul flame, and a small plate under it for The Cell / floor / wave that grows with the text.
// 14 Dec: on the Boss level "Cleared" only shows once the Warden is dead (not after the waves).
//
// The in-game HUD (GDD 5.x), built with Unity UI and Tala's icons. It creates itself
// in any scene that has a player — nothing to place.
//   Top-left      health bar (with a lighter "recent damage" part that drains)
//   Top-right     Soul Ink this run, floor / wave
//   Bottom-center the 2 skill slots (element icons; scroll or 1/2 switches),
//                 Normal Attack (LMB), Delivery style (E) with cooldown sweep,
//                 Chain Reaction (Q) with charge fill
//   Hold E        the 3 delivery styles pop up above the E slot; the picked one is big
// Icons come from each ElementData (Hollow Tower > Use Skill Icons).
// The old text panel is still there for testing: F1.
// 14 Dec (Tala): the tutorial room is called "Morgana's Memory".
// 18 Dec (Tala: "the 2 button doesn't work", "1 changes element, remove 2 from the HUD"): the second skill slot
//   no longer shows a "2" (since 14 Dec, 1 changes the element and the mouse wheel switches skills).
// 21 Dec (Tala: "health bar not full" at 100/100): the red fill art is a bit shorter than the dark slot it sits in
//   (fill 24.9%-93.1% of the image, slot 24.3%-93.6%), and full health was also clipped at hpFillRange.y. Now the
//   fill (and trail) are stretched to cover the whole slot, and full health shows the whole fill.
// 21 Dec (Tala: "make them 3"): 3 element slots (Fire, Ice, Lightning) instead of 2.
// 21 Dec (Tala: "more alive"): the Soul Ink number pops bigger and glows gold each time it goes up; the health bar
//   shakes, punches a little bigger and its numbers flash red when she is hurt; the Q slot does a big glow pop the
//   moment Q is charged.

using HollowTower.Core;
using HollowTower.Data;
using HollowTower.Player;
using HollowTower.Run;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HollowTower.UI
{
    public class GameHUD : MonoBehaviour
    {
        public static bool Active => instance != null && instance.root != null && instance.root.gameObject.activeSelf;
        private static GameHUD instance;

        // player
        private PlayerController player;
        private Health health;
        private SpellLoadout loadout;
        private DeliveryAbility delivery;
        private ChainReactionAbility chain;
        private WaveSpawner waves;
        private HollowTower.Enemies.Boss.WardenEncounter warden; // 10 Dec
        private float wardenLookAt;

        // ui
        private Canvas canvas;
        private RectTransform root;
        private Image hpFill, hpTrail;
        private Text hpText, inkText, floorText;
        private RectTransform floorPlate; // 14 Dec: the small plate behind floorText (art version)
        private readonly Slot[] elementSlots = new Slot[SpellLoadout.SlotCount]; // 21 Dec: 3
        private Slot normalSlot, deliverySlot, chainSlot;
        private RectTransform chooser, qChooser;
        private readonly Slot[] qChooserSlots = new Slot[2];
        private RectTransform skillBar;   // hidden in the Cell (no spells there)
        private RectTransform healthBox;  // hidden in the Cell too
        private bool inTutorial;          // 12 Dec: and in the tutorial room
        private readonly Slot[] chooserSlots = new Slot[3];
        private float trail = 1f;
        // 21 Dec: "alive" HUD
        private Vector2 healthBoxPos; private float lastHp = -1f, hpShake, hpFlash;
        private int lastInk = -1; private float inkPop; private Color inkBaseColor;
        private bool wasQReady; private float qPop;

        private static Sprite circle;

        private class Slot
        {
            public RectTransform rt;
            public Image icon, glow, shade;
            public Text key, timer;
        }

        // ---------- creation ----------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            TryCreate();
        }

        private static void OnSceneLoaded(Scene s, LoadSceneMode m) => TryCreate();

        private static void TryCreate()
        {
            if (instance != null) return;
            var p = FindAnyObjectByType<PlayerController>();
            if (p == null) return;
            var go = new GameObject("GameHUD");
            instance = go.AddComponent<GameHUD>();
            instance.Build(p);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private static Sprite white;
        private static Sprite White => white != null ? white
            : white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));

        /// <summary>Hard-edged filled circle, used for the cooldown sweeps.</summary>
        private static Sprite Circle
        {
            get
            {
                if (circle != null) return circle;
                const int n = 128;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1f - d) * n * 0.5f)));
                    }
                tex.Apply();
                circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
                return circle;
            }
        }

        private void Build(PlayerController p)
        {
            player = p;
            health = p.GetComponent<Health>();
            loadout = p.GetComponent<SpellLoadout>();
            delivery = p.GetComponent<DeliveryAbility>();
            chain = p.GetComponent<ChainReactionAbility>();
            waves = FindAnyObjectByType<WaveSpawner>();

            var theme = UIFactory.Theme;
            canvas = UIFactory.CreateCanvas("GameHUDCanvas", 20);
            canvas.transform.SetParent(transform, false);
            root = UIFactory.Rect(canvas.transform, "HUD");
            UIFactory.Stretch(root);

            BuildHealth(theme);
            inTutorial = FindAnyObjectByType<HollowTower.Tutorial.TutorialManager>() != null; // 12 Dec: no health bar there
            BuildTopRight(theme);
            BuildBottom(theme);
        }

        private void BuildHealth(UITheme theme)
        {
            var box = UIFactory.Rect(root, "Health");
            healthBox = box;
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0, 1);

            if (theme.hpFrame != null)
            {
                // Art version: heart medallion + thorny bar. Back, fill and frame are the same size,
                // the fill only covers the bar part (hpFillRange = where the bar starts/ends, 0-1).
                float w = 470f;
                float h = w * theme.hpFrame.rect.height / theme.hpFrame.rect.width;
                box.anchoredPosition = new Vector2(14, -6);
                healthBoxPos = box.anchoredPosition;
                box.sizeDelta = new Vector2(w, h);
                if (theme.hpBack != null) { var bk = UIFactory.Image(box, "Back", Color.white, theme.hpBack); UIFactory.Stretch(bk.rectTransform); bk.raycastTarget = false; }
                hpTrail = ArtBar(box, "Trail", theme.hpFill, new Color(1f, 0.85f, 0.75f, 0.55f));
                hpFill = ArtBar(box, "Fill", theme.hpFill, Color.white);
                StretchToSlot(hpTrail.rectTransform); StretchToSlot(hpFill.rectTransform); // 21 Dec
                var fr = UIFactory.Image(box, "Frame", Color.white, theme.hpFrame);
                UIFactory.Stretch(fr.rectTransform); fr.raycastTarget = false;
                hpText = UIFactory.Label(box, "", 22, theme.settingsTextOnDark, TextAnchor.MiddleCenter);
                hpText.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.9f);
                var tr = hpText.rectTransform;
                tr.anchorMin = new Vector2(theme.hpFillRange.x, 0.3f); tr.anchorMax = new Vector2(theme.hpFillRange.y, 0.72f);
                tr.offsetMin = tr.offsetMax = Vector2.zero;
                return;
            }

            box.anchoredPosition = new Vector2(36, -30);
            healthBoxPos = box.anchoredPosition;
            box.sizeDelta = new Vector2(460, 40);

            var back = UIFactory.Image(box, "Back", Color.white, theme.sliderTrackSprite);
            if (theme.sliderTrackSprite == null) back.color = theme.panel;
            UIFactory.Stretch(back.rectTransform);

            var inner = UIFactory.Rect(box, "Inner");
            UIFactory.Stretch(inner);
            inner.offsetMin = new Vector2(16, 10);
            inner.offsetMax = new Vector2(-16, -10);
            hpTrail = Bar(inner, "Trail", new Color(1f, 0.75f, 0.7f, 0.85f));
            hpFill = Bar(inner, "Fill", new Color(0.78f, 0.13f, 0.2f, 1f));

            hpText = UIFactory.Label(box, "", 24, theme.settingsTextOnDark, TextAnchor.MiddleCenter);
            hpText.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.9f);
            UIFactory.Stretch(hpText.rectTransform);
        }

        private bool artBar;

        private Image ArtBar(Transform parent, string name, Sprite sprite, Color color)
        {
            artBar = true;
            var img = UIFactory.Image(parent, name, color, sprite);
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = 0;
            UIFactory.Stretch(img.rectTransform);
            img.raycastTarget = false;
            return img;
        }

        // 21 Dec: where the red is in the fill image, and where the dark slot is (0-1 of the image width)
        private const float FillArtStart = 0.2488f, FillArtEnd = 0.9306f, SlotStart = 0.240f, SlotEnd = 0.940f;

        /// <summary>Stretches a fill image sideways so its red part covers the whole slot.</summary>
        private static void StretchToSlot(RectTransform rt)
        {
            float s = (SlotEnd - SlotStart) / (FillArtEnd - FillArtStart);
            float min = SlotStart - FillArtStart * s;
            rt.anchorMin = new Vector2(min, 0f);
            rt.anchorMax = new Vector2(min + s, 1f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        /// <summary>0-1 health -> fillAmount. The art bar only fills between hpFillRange.x and .y.</summary>
        private float ToFill(float v)
        {
            if (!artBar) return v;
            if (v >= 0.999f) return 1f; // 21 Dec: full health = the whole bar
            var r = UIFactory.Theme.hpFillRange;
            return v <= 0f ? 0f : Mathf.Lerp(r.x, r.y, v);
        }

        private static Image Bar(Transform parent, string name, Color color)
        {
            var img = UIFactory.Image(parent, name, color, null);
            img.sprite = White; // Filled images need a sprite
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillOrigin = 0;
            UIFactory.Stretch(img.rectTransform);
            img.raycastTarget = false;
            return img;
        }

        private void BuildTopRight(UITheme theme)
        {
            if (theme.hudInkPlate != null && theme.hudFloorPlate != null) { BuildTopRightArt(theme); return; }
            var box = UIFactory.Rect(root, "TopRight");
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(1, 1);
            box.anchoredPosition = new Vector2(-36, -26);
            box.sizeDelta = new Vector2(700, 90);

            var drop = UIFactory.Image(box, "InkGlow", new Color(0.3f, 0.95f, 0.85f, 0.9f), null);
            drop.sprite = MainMenuAnimator.Soft;
            drop.rectTransform.anchorMin = drop.rectTransform.anchorMax = new Vector2(1, 1);
            drop.rectTransform.sizeDelta = new Vector2(34, 34);
            drop.rectTransform.anchoredPosition = new Vector2(-17, -20);

            inkText = UIFactory.Label(box, "", 30, theme.text, TextAnchor.MiddleRight);
            inkText.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.9f);
            inkText.rectTransform.anchorMin = new Vector2(0, 0.5f);
            inkText.rectTransform.anchorMax = new Vector2(1, 1);
            inkText.rectTransform.offsetMin = Vector2.zero;
            inkText.rectTransform.offsetMax = new Vector2(-44, 0);

            floorText = UIFactory.Label(box, "", 24, theme.textDim, TextAnchor.MiddleRight);
            floorText.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.9f);
            floorText.rectTransform.anchorMin = new Vector2(0, 0);
            floorText.rectTransform.anchorMax = new Vector2(1, 0.5f);
            floorText.rectTransform.offsetMin = Vector2.zero;
            floorText.rectTransform.offsetMax = new Vector2(-6, 0);
        }

        /// <summary>14 Dec: Tala's new top-right plates.</summary>
        private void BuildTopRightArt(UITheme theme)
        {
            Color cream = theme.dialogTextOnDark;
            var plate = UIFactory.Image(root, "SoulInkPlate", Color.white, theme.hudInkPlate);
            plate.type = Image.Type.Simple;
            plate.raycastTarget = false;
            var pr = plate.rectTransform;
            pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(1, 1);
            pr.anchoredPosition = new Vector2(-22, -18);
            pr.sizeDelta = new Vector2(392, 78);
            plate.gameObject.AddComponent<InkFlamePulse>();

            inkText = UIFactory.Label(pr, "", 31, cream, TextAnchor.MiddleCenter);
            var ir = inkText.rectTransform;
            ir.anchorMin = new Vector2(80f / 392f, 0.18f);
            ir.anchorMax = new Vector2(318f / 392f, 0.86f);
            ir.offsetMin = ir.offsetMax = Vector2.zero;
            inkText.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);

            var small = UIFactory.Image(root, "FloorPlate", Color.white, theme.hudFloorPlate);
            small.type = Image.Type.Sliced;
            small.raycastTarget = false;
            floorPlate = small.rectTransform;
            floorPlate.anchorMin = floorPlate.anchorMax = floorPlate.pivot = new Vector2(1, 1);
            floorPlate.anchoredPosition = new Vector2(-58, -98);
            floorPlate.sizeDelta = new Vector2(180, 40);
            small.pixelsPerUnitMultiplier = 2f; // the plate is drawn at 2x

            floorText = UIFactory.Label(floorPlate, "", 22, new Color(cream.r, cream.g, cream.b, 0.92f), TextAnchor.MiddleCenter);
            UIFactory.Stretch(floorText.rectTransform);
            floorText.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        private void BuildBottom(UITheme theme)
        {
            var bar = UIFactory.Rect(root, "SkillBar");
            skillBar = bar;
            bar.anchorMin = bar.anchorMax = bar.pivot = new Vector2(0.5f, 0);
            bar.anchoredPosition = new Vector2(0, 46);
            bar.sizeDelta = new Vector2(900, 140);

            // x positions (center of each slot)
            elementSlots[0] = MakeSlot(bar, "Element1", new Vector2(-478, 60), 96, "1");
            elementSlots[1] = MakeSlot(bar, "Element2", new Vector2(-370, 60), 96, ""); // 18 Dec: no "2" (the 2 key does nothing)
            elementSlots[2] = MakeSlot(bar, "Element3", new Vector2(-262, 60), 96, ""); // 21 Dec: third element
            normalSlot = MakeSlot(bar, "Normal", new Vector2(-110, 60), 118, "LMB");
            deliverySlot = MakeSlot(bar, "Delivery", new Vector2(30, 60), 118, "E");
            chainSlot = MakeSlot(bar, "Chain", new Vector2(170, 60), 118, "Q");
            // 11 Dec: no Dodge (Space) slot any more (Tala asked to remove it); dodging still works.

            // Delivery chooser (hold E): 3 icons above the E slot.
            chooser = UIFactory.Rect(bar, "DeliveryChooser");
            chooser.anchorMin = chooser.anchorMax = new Vector2(0.5f, 0);
            chooser.anchoredPosition = new Vector2(30, 210);
            chooser.sizeDelta = new Vector2(400, 140);
            float[] xs = { -125, 0, 125 };
            float[] ys = { -10, 18, -10 };
            for (int i = 0; i < 3; i++)
            {
                chooserSlots[i] = MakeSlot(chooser, "Option" + i, new Vector2(xs[i], ys[i]), 104, "");
                chooserSlots[i].rt.anchorMin = chooserSlots[i].rt.anchorMax = new Vector2(0.5f, 0.5f);
            }
            chooser.gameObject.SetActive(false);

            // Q chooser (hold Q): Chain Reaction / Fusion Strike above the Q slot.
            qChooser = UIFactory.Rect(bar, "QChooser");
            qChooser.anchorMin = qChooser.anchorMax = new Vector2(0.5f, 0);
            qChooser.anchoredPosition = new Vector2(170, 210);
            qChooser.sizeDelta = new Vector2(300, 140);
            for (int i = 0; i < 2; i++)
            {
                qChooserSlots[i] = MakeSlot(qChooser, "QOption" + i, new Vector2(i == 0 ? -64 : 64, 0), 104, i == 0 ? "Chain" : "Fusion");
                qChooserSlots[i].rt.anchorMin = qChooserSlots[i].rt.anchorMax = new Vector2(0.5f, 0.5f);
            }
            qChooser.gameObject.SetActive(false);
        }

        private Slot MakeSlot(RectTransform parent, string name, Vector2 pos, float size, string key)
        {
            var theme = UIFactory.Theme;
            var rt = UIFactory.Rect(parent, name);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = pos;
            var s = new Slot { rt = rt };

            s.glow = UIFactory.Image(rt, "Glow", Color.white, null);
            s.glow.sprite = MainMenuAnimator.Soft;
            s.glow.raycastTarget = false;
            UIFactory.Center(s.glow.rectTransform, new Vector2(size * 1.6f, size * 1.6f));
            SetAlpha(s.glow, 0f);

            s.icon = UIFactory.Image(rt, "Icon", Color.white, null);
            s.icon.preserveAspect = true;
            s.icon.raycastTarget = false;
            UIFactory.Stretch(s.icon.rectTransform);

            // Dark cooldown sweep over the round part of the icon.
            s.shade = UIFactory.Image(rt, "Shade", new Color(0.03f, 0.01f, 0.05f, 0.72f), null);
            s.shade.sprite = Circle;
            s.shade.type = Image.Type.Filled;
            s.shade.fillMethod = Image.FillMethod.Radial360;
            s.shade.fillOrigin = (int)Image.Origin360.Top;
            s.shade.fillClockwise = false;
            s.shade.fillAmount = 0f;
            s.shade.raycastTarget = false;
            UIFactory.Center(s.shade.rectTransform, new Vector2(size * 0.84f, size * 0.84f));

            s.timer = UIFactory.Label(rt, "", Mathf.RoundToInt(size * 0.3f), Color.white, TextAnchor.MiddleCenter);
            s.timer.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 1f);
            UIFactory.Stretch(s.timer.rectTransform);

            if (!string.IsNullOrEmpty(key))
            {
                s.key = UIFactory.Label(rt, key, 22, theme.text, TextAnchor.MiddleCenter);
                s.key.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 1f);
                s.key.rectTransform.anchorMin = new Vector2(0, 0);
                s.key.rectTransform.anchorMax = new Vector2(1, 0);
                s.key.rectTransform.pivot = new Vector2(0.5f, 1f);
                s.key.rectTransform.sizeDelta = new Vector2(40, 28);
                s.key.rectTransform.anchoredPosition = new Vector2(0, -2);
            }
            return s;
        }

        // ---------- update ----------

        private void Update()
        {
            if (player == null)
            {
                // Player gone (scene change): rebuild for the next scene.
                Destroy(gameObject);
                return;
            }

            // Hide under menus and when dead.
            bool show = !GameInput.MenuOpen && (health == null || !health.IsDead);
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (!show) return;

            float t = Time.unscaledTime;
            UpdateTopRight();

            // No fighting in the Cell, so no spell bar or health bar either.
            bool inCell = RunManager.Exists && RunManager.Instance.InCell;
            if (skillBar != null && skillBar.gameObject.activeSelf == inCell) skillBar.gameObject.SetActive(!inCell);
            bool hideHp = inCell || inTutorial;
            if (healthBox != null && healthBox.gameObject.activeSelf == hideHp) healthBox.gameObject.SetActive(!hideHp);
            if (inCell) return;
            UpdateHealth();

            var element = loadout != null ? loadout.Current : null;
            Color ec = element != null ? element.color : Color.white;

            // Element slots: the active one is big and glowing, the other dimmed.
            for (int i = 0; i < elementSlots.Length; i++) // 21 Dec: 3 slots
            {
                var s = elementSlots[i];
                if (s == null || s.icon == null || s.rt == null) continue; // 9 Dec: never spam errors if a slot is missing
                var e = loadout != null && loadout.Slots != null && i < loadout.Slots.Count ? loadout.Slots[i] : null;
                s.icon.sprite = e != null ? e.icon : null;
                s.icon.enabled = s.icon.sprite != null;
                bool active = loadout != null && loadout.CurrentIndex == i;
                float sc = active ? 1.12f : 0.85f;
                s.rt.localScale = Vector3.Lerp(s.rt.localScale, new Vector3(sc, sc, 1f), 1f - Mathf.Exp(-12f * Time.unscaledDeltaTime));
                s.icon.color = active ? Color.white : new Color(0.6f, 0.55f, 0.65f, 0.8f);
                SetGlow(s, e != null ? e.color : Color.white, active ? 0.45f + 0.1f * Mathf.Sin(t * 2.5f) : 0f);
            }

            // Normal attack.
            normalSlot.icon.sprite = element != null ? element.normalAttackIcon : null;
            normalSlot.icon.enabled = normalSlot.icon.sprite != null;

            // Delivery (E): icon of the selected style, cooldown sweep and seconds.
            if (delivery != null)
            {
                deliverySlot.icon.sprite = element != null ? element.GetDeliveryIcon(delivery.Selected) : null;
                deliverySlot.icon.enabled = deliverySlot.icon.sprite != null;
                deliverySlot.shade.fillAmount = delivery.Cooldown01;
                deliverySlot.timer.text = delivery.Ready ? "" : Mathf.CeilToInt(delivery.CooldownLeft).ToString();
                SetGlow(deliverySlot, ec, delivery.Ready ? 0.25f + 0.15f * Mathf.Sin(t * 3f) : 0f);
                UpdateChooser(element, ec, t);
            }

            // Chain Reaction (Q): fills up as you deal damage, pulses when ready.
            if (chain != null)
            {
                chainSlot.icon.sprite = QIcon(element, chain.Selected);
                chainSlot.icon.enabled = chainSlot.icon.sprite != null;
                chainSlot.shade.fillAmount = 1f - chain.Charge01;
                chainSlot.timer.text = chain.Ready ? "" : Mathf.RoundToInt(chain.Charge01 * 100f) + "%";
                chainSlot.timer.fontSize = 24;
                if (chain.Ready && !wasQReady) qPop = 1f; // 21 Dec: just charged
                wasQReady = chain.Ready;
                qPop = Mathf.MoveTowards(qPop, 0f, Time.unscaledDeltaTime * 2.2f);
                float pulse = chain.Ready ? 0.55f + 0.3f * Mathf.Sin(t * 5f) : 0f;
                SetGlow(chainSlot, ec, Mathf.Max(pulse, qPop));
                float sc = (chain.Ready ? 1f + 0.05f * Mathf.Sin(t * 5f) : 1f) + 0.35f * qPop * qPop;
                chainSlot.rt.localScale = new Vector3(sc, sc, 1f);
                UpdateQChooser(element, ec, t);
            }

        }

        private static Sprite QIcon(ElementData element, ChainReactionAbility.QSkill skill)
        {
            if (element == null) return null;
            if (skill == ChainReactionAbility.QSkill.FusionStrike && element.fusionIcon != null) return element.fusionIcon;
            return element.chainReactionIcon;
        }

        private void UpdateQChooser(ElementData element, Color ec, float t)
        {
            bool open = chain.IsChoosing;
            if (qChooser.gameObject.activeSelf != open) qChooser.gameObject.SetActive(open);
            if (!open) return;
            for (int i = 0; i < 2; i++)
            {
                var skill = i == 0 ? ChainReactionAbility.QSkill.ChainReaction : ChainReactionAbility.QSkill.FusionStrike;
                var s = qChooserSlots[i];
                s.icon.sprite = QIcon(element, skill);
                s.icon.enabled = s.icon.sprite != null;
                bool sel = chain.Selected == skill;
                float sc = sel ? 1.25f : 0.8f;
                s.rt.localScale = Vector3.Lerp(s.rt.localScale, new Vector3(sc, sc, 1f), 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                s.icon.color = sel ? Color.white : new Color(0.6f, 0.55f, 0.65f, 0.7f);
                SetGlow(s, ec, sel ? 0.55f + 0.15f * Mathf.Sin(t * 4f) : 0f);
                s.shade.fillAmount = 1f - chain.Charge01;
            }
        }

        private void UpdateChooser(ElementData element, Color ec, float t)
        {
            bool open = delivery.IsChoosing;
            if (chooser.gameObject.activeSelf != open) chooser.gameObject.SetActive(open);
            if (!open) return;
            DeliveryType[] order = { DeliveryType.Projectile, DeliveryType.Orb, DeliveryType.Nova };
            for (int i = 0; i < 3; i++)
            {
                var s = chooserSlots[i];
                s.icon.sprite = element != null ? element.GetDeliveryIcon(order[i]) : null;
                s.icon.enabled = s.icon.sprite != null;
                bool sel = delivery.Selected == order[i];
                float sc = sel ? 1.25f : 0.8f;
                s.rt.localScale = Vector3.Lerp(s.rt.localScale, new Vector3(sc, sc, 1f), 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime));
                s.icon.color = sel ? Color.white : new Color(0.6f, 0.55f, 0.65f, 0.7f);
                SetGlow(s, ec, sel ? 0.55f + 0.15f * Mathf.Sin(t * 4f) : 0f);
                s.shade.fillAmount = delivery.Cooldown01;
            }
        }

        private void UpdateHealth()
        {
            if (health == null) return;
            float target = health.Max > 0f ? health.Current / health.Max : 0f;
            hpFill.fillAmount = ToFill(target);
            // The light part catches up slowly, so you can see how much you just lost.
            trail = target > trail ? target : Mathf.MoveTowards(trail, target, Time.deltaTime * 0.6f);
            hpTrail.fillAmount = ToFill(trail);
            hpText.text = $"{Mathf.CeilToInt(health.Current)} / {Mathf.CeilToInt(health.Max)}";

            // 21 Dec: shake and flash white when she is hurt
            if (lastHp >= 0f && health.Current < lastHp - 0.01f)
            {
                float hurt = Mathf.Clamp01((lastHp - health.Current) / Mathf.Max(1f, health.Max) * 6f);
                hpShake = Mathf.Max(hpShake, 0.5f + 0.5f * hurt);
                hpFlash = 1f;
            }
            lastHp = health.Current;
            float dt = Time.unscaledDeltaTime;
            hpShake = Mathf.MoveTowards(hpShake, 0f, dt * 3.5f);
            hpFlash = Mathf.MoveTowards(hpFlash, 0f, dt * 4f);
            if (healthBox != null)
                healthBox.anchoredPosition = healthBoxPos + (hpShake > 0f ? Random.insideUnitCircle * 9f * hpShake : Vector2.zero);
            if (healthBox != null) healthBox.localScale = Vector3.one * (1f + 0.06f * hpFlash); // a little punch
            hpText.color = Color.Lerp(UIFactory.Theme.settingsTextOnDark, new Color(1f, 0.45f, 0.4f), hpFlash);
        }

        private void UpdateTopRight()
        {
            var run = RunManager.Exists ? RunManager.Instance : null;
            // Saved ink + what this run has picked up (it is added to the save when the run ends).
            int ink = SaveSystem.Data.soulInk + (run != null && run.InRun ? run.SoulInkThisRun : 0);
            inkText.text = $"Soul Ink  {ink}";
            // 21 Dec: pop and glow gold when it goes up
            if (lastInk < 0) inkBaseColor = inkText.color;
            if (lastInk >= 0 && ink > lastInk) inkPop = 1f;
            lastInk = ink;
            inkPop = Mathf.MoveTowards(inkPop, 0f, Time.unscaledDeltaTime * 2.5f);
            inkText.rectTransform.localScale = Vector3.one * (1f + 0.28f * inkPop * inkPop);
            inkText.color = Color.Lerp(inkBaseColor, new Color(1f, 0.86f, 0.45f, inkBaseColor.a), inkPop);

            if (waves == null) waves = FindAnyObjectByType<WaveSpawner>();
            string where;
            if (waves == null) where = FindAnyObjectByType<HollowTower.Tutorial.TutorialManager>() != null ? "Morgana's Memory" : "The Cell";
            else if (run != null && run.InBoss) where = "Boss";
            else if (run != null && run.FloorCount > 0) where = $"Floor {run.CurrentFloorNumber}/{run.FloorCount}";
            else where = "Test floor";
            if (waves != null)
            {
                if (waves.Floor != null && !string.IsNullOrEmpty(waves.Floor.displayName)) where += "  ·  " + waves.Floor.displayName;
                if (warden == null && Time.unscaledTime >= wardenLookAt) // look again once a second at most
                {
                    warden = FindAnyObjectByType<HollowTower.Enemies.Boss.WardenEncounter>();
                    wardenLookAt = Time.unscaledTime + 1f;
                }
                if (warden != null && warden.Started && !warden.Done) where += "  ·  The Warden";
                else if (waves.Cleared && (warden == null || warden.Done)) where += "  ·  Cleared";
                else if (waves.CurrentWave > 0) where += $"  ·  Wave {waves.CurrentWave}/{waves.WaveCount}";
            }
            floorText.text = where;
            if (floorPlate != null) floorPlate.sizeDelta = new Vector2(Mathf.Max(170f, floorText.preferredWidth + 70f), 40f);
        }

        private static void SetGlow(Slot s, Color c, float a)
        {
            c.a = Mathf.Clamp01(a);
            s.glow.color = c;
        }

        private static void SetAlpha(Graphic g, float a)
        {
            var c = g.color;
            c.a = a;
            g.color = c;
        }
    }
    /// <summary>14 Dec: a soft teal glow that breathes over the soul flame on the Soul Ink plate.</summary>
    public class InkFlamePulse : MonoBehaviour
    {
        private Image glow;

        private void Start()
        {
            glow = UIFactory.Image(transform, "FlameGlow", new Color(0.35f, 1f, 0.9f, 0.4f), MainMenuAnimator.Soft);
            glow.type = Image.Type.Simple;
            glow.raycastTarget = false;
            var r = glow.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(352f / 392f, 0.5f);
            r.sizeDelta = new Vector2(84, 84);
            r.anchoredPosition = Vector2.zero;
        }

        private void Update()
        {
            if (glow == null) return;
            float t = Time.unscaledTime;
            var c = glow.color;
            c.a = 0.28f + 0.14f * Mathf.Sin(t * 2.2f) + 0.05f * Mathf.Sin(t * 7.3f);
            glow.color = c;
        }
    }
}
