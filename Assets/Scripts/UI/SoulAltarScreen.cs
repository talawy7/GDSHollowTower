// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// 14 Dec: Claude: the new Orb upgrades use the element's Orb icon.
// 1 Dec: art version (UITheme.altarFrame): tabs, title, Soul Ink, details and the Upgrade button sit on the drawn plates.
// Team changes: (none yet)
//
// Soul Altar: spend Soul Ink on permanent upgrades (replaces the GDD's workbench).
// Opens with Tab (the "Workbench" key) in the Cell, or with F at the altar statue (SoulAltarShrine, 4 Dec);
// Tab or Esc closes it.
// Tabs: Fire, Ice, Lightning (damage, effect strength), Reactions, Witch.
// Center: the upgrades of the tab. Right: details + Upgrade button.
// Uses the settings art (parchment, key buttons, ornate button) until the altar art exists.
// Upgrades are UpgradeData assets in Assets/Resources/Upgrades.

using System.Collections.Generic;
using HollowTower.Core;
using HollowTower.Data;
using HollowTower.Player;
using HollowTower.Run;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HollowTower.UI
{
    public class SoulAltarScreen : MonoBehaviour
    {
        private static SoulAltarScreen controller;
        public static bool IsOpen { get; private set; }
        /// <summary>True on the frame the altar closed, so the same Esc doesn't also open the pause menu.</summary>
        public static bool JustClosed => Time.frameCount - closedFrame <= 1;
        private static int closedFrame = -10;

        private Canvas canvas;
        private UpgradeCategory tab = UpgradeCategory.Fire;
        private UpgradeData selected;
        private RectTransform grid, info;
        private Text inkText;
        private readonly Dictionary<UpgradeCategory, Image> tabGlows = new Dictionary<UpgradeCategory, Image>();

        private static readonly Color Parchment = new Color(0.90f, 0.72f, 0.70f, 1f);
        private static readonly Color Plum = new Color(0.25f, 0.08f, 0.22f, 1f);
        private static readonly Color InkTeal = new Color(0.25f, 0.85f, 0.78f, 1f);

        private static UITheme Theme => UIFactory.Theme;
        private static Color TextDark => Theme.settingsText;
        private static Color TextLight => Theme.settingsTextOnDark;

        // ---------- opening ----------

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (controller != null) return;
            var go = new GameObject("SoulAltar");
            DontDestroyOnLoad(go);
            controller = go.AddComponent<SoulAltarScreen>();
        }

        private void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;
        private void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;

        private void HandleSceneLoaded(Scene s, LoadSceneMode m)
        {
            if (canvas != null) Destroy(canvas.gameObject);
            canvas = null;
            IsOpen = false;
        }

        /// <summary>The altar is only in the Cell: a scene with a player, no enemy waves, not in a run.</summary>
        private static bool InCell()
        {
            if (FindAnyObjectByType<PlayerController>() == null) return false;
            if (FindAnyObjectByType<WaveSpawner>() != null) return false;
            if (FindAnyObjectByType<HollowTower.Tutorial.TutorialManager>() != null) return false; // not in the lessons
            return !(RunManager.Exists && RunManager.Instance.InRun);
        }

        private void Update()
        {
            GameInput.EnsureInitialized();
            if (IsOpen)
            {
                bool close = GameInput.Pause.WasPressedThisFrame()
                             || UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.tabKey.wasPressedThisFrame;
                if (close && !GameInput.IsRebinding) Close();
                return;
            }
            if (GameInput.MenuOpen) return;
            if (GameInput.Workbench.WasPressedThisFrame() && InCell()) Open();
        }

        /// <summary>4 Dec: the altar statue in the Cell (SoulAltarShrine) opens it with F.</summary>
        public static void OpenFromShrine()
        {
            if (controller != null && !IsOpen && !GameInput.MenuOpen && InCell()) controller.Open();
        }

        private void Open()
        {
            canvas = UIFactory.CreateCanvas("SoulAltarCanvas", 55);
            DontDestroyOnLoad(canvas.gameObject); // removed on scene change
            IsOpen = true;
            GameInput.PushMenu();
            Build();
        }

        private void Close()
        {
            if (canvas != null) Destroy(canvas.gameObject);
            canvas = null;
            if (IsOpen) { IsOpen = false; GameInput.PopMenu(); closedFrame = Time.frameCount; }
        }

        // ---------- layout ----------

        // ---------- art version (UITheme.altarFrame + altarTabLit/altarTabIcons/altarCard/altarPill) ----------
        // Everything is placed in the picture's own pixels (1672 x 941, 0,0 = top-left).
        // Title, subtitle, "Soul Ink", "Tab or Esc to close" and "Upgrade" are drawn in the picture.
        private const float AW = 1672f, AH = 941f;
        private const float WindowSize = 0.8f; // 1 = fills the screen
        private static readonly float[] TabTops = { 265, 359, 452, 546, 640 };
        private bool art;
        private readonly Dictionary<UpgradeCategory, Text> tabLabels = new Dictionary<UpgradeCategory, Text>();
        private static readonly Color Cream = new Color(0.98f, 0.9f, 0.76f);
        private static readonly Color Gold = new Color(1f, 0.82f, 0.45f);
        private static readonly Color Ink = new Color(0.25f, 0.1f, 0.1f);

        private void BuildArt()
        {
            art = true;
            var t = canvas.transform;
            UIFactory.Dim(t);
            var pop = UIFactory.Rect(t, "Pop"); // PopIn resets the scale, so it animates a parent
            UIFactory.Stretch(pop);
            pop.gameObject.AddComponent<PopIn>();
            var root = UIFactory.Rect(pop, "Altar");
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0.5f);
            root.sizeDelta = new Vector2(AW, AH);
            root.localScale = Vector3.one * Mathf.Min(1920f / AW, 1080f / AH) * WindowSize;

            var bg = UIFactory.Image(root, "Frame", Color.white, Theme.altarFrame);
            UIFactory.Stretch(bg.rectTransform);

            inkText = UIFactory.Label(root, "", 30, Cream, TextAnchor.MiddleLeft);
            AP(inkText.rectTransform, 1452, 116, 80, 46);

            // Category tabs (left).
            int i = 0;
            foreach (UpgradeCategory c in System.Enum.GetValues(typeof(UpgradeCategory)))
            {
                var cat = c;
                float y = TabTops[Mathf.Min(i, TabTops.Length - 1)];
                var hot = UIFactory.Image(root, "Tab_" + c, Color.white, Theme.altarTabLit);
                AP(hot.rectTransform, 77, y - 2, 307, 86);
                var b = hot.gameObject.AddComponent<Button>();
                b.targetGraphic = hot;
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => ShowTab(cat));
                tabGlows[c] = hot;

                var icons = Theme.altarTabIcons;
                var icon = UIFactory.Image(root, "Icon_" + c, Color.white, icons != null && i < icons.Length ? icons[i] : CategoryIcon(c));
                icon.preserveAspect = true; icon.raycastTarget = false; icon.enabled = icon.sprite != null;
                AP(icon.rectTransform, 97, y + 2, 76, 76);
                var label = UIFactory.Label(root, c.ToString(), 34, Cream, TextAnchor.MiddleLeft);
                label.raycastTarget = false;
                AP(label.rectTransform, 192, y + 10, 185, 62);
                tabLabels[c] = label;
                i++;
            }

            // Upgrades (middle).
            grid = UIFactory.Rect(root, "Upgrades");
            AP(grid, 425, 262, 650, 540);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(196, 236);
            gl.spacing = new Vector2(18, 16);
            gl.childAlignment = TextAnchor.UpperCenter;
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 3;

            // Details (right panel).
            info = UIFactory.Rect(root, "Info");
            AP(info, 0, 0, AW, AH);

            ShowTab(tab);
        }

        /// <summary>Place by picture pixels (x, y = top-left corner).</summary>
        private static void AP(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private void BuildNodeArt(UpgradeData u)
        {
            int level = PermanentUpgrades.Level(u);
            bool isSel = u == selected;
            bool maxed = PermanentUpgrades.IsMaxed(u);

            // 5 Dec: every card has the same colour; only hovering changes it (the chosen one shows on the right).
            var card = UIFactory.Image(grid, "Node_" + u.id, Color.white, Theme.altarCard);
            var b = card.gameObject.AddComponent<Button>();
            b.targetGraphic = card;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            var cols = b.colors;
            cols.highlightedColor = new Color(0.95f, 0.88f, 0.85f);
            cols.selectedColor = Color.white; // clicking must not leave a "hover" colour behind
            b.colors = cols;
            b.onClick.AddListener(() => { selected = u; ShowTab(tab); });
            var ct = card.rectTransform;

            var glow = UIFactory.Image(ct, "Glow", CategoryColor(u.category), MainMenuAnimator.Soft);
            glow.raycastTarget = false; SetA(glow, level > 0 ? 0.45f : 0f);
            AP(glow.rectTransform, 38, 6, 120, 120);
            var icon = UIFactory.Image(ct, "Icon", level > 0 ? Color.white : new Color(0.8f, 0.76f, 0.76f), UpgradeIcon(u));
            icon.preserveAspect = true; icon.raycastTarget = false; icon.enabled = icon.sprite != null;
            AP(icon.rectTransform, 50, 18, 96, 96);
            if (icon.sprite == null)
            {
                var glyph = UIFactory.Label(ct, Glyph(u.stat), 60, Plum);
                AP(glyph.rectTransform, 50, 18, 96, 96);
            }

            var name = UIFactory.Label(ct, u.displayName, 23, Ink);
            name.resizeTextForBestFit = true; name.resizeTextMinSize = 16; name.resizeTextMaxSize = 23;
            AP(name.rectTransform, 10, 124, 176, 32);
            var pips = UIFactory.Label(ct, Pips(level, u.maxLevel), 18, CategoryColor(u.category));
            pips.gameObject.AddComponent<Shadow>().effectColor = WithA(Plum, 0.6f);
            AP(pips.rectTransform, 10, 154, 176, 26);

            var pill = UIFactory.Image(ct, "Cost", Color.white, Theme.altarPill);
            pill.raycastTarget = false;
            AP(pill.rectTransform, 50, 186, 96, 34);
            string costText = maxed ? "MAX" : $"{PermanentUpgrades.NextCost(u)} Ink";
            var cost = UIFactory.Label(pill.transform, costText, 19, maxed || PermanentUpgrades.CanBuy(u) ? Cream : new Color(1f, 0.55f, 0.5f));
            cost.raycastTarget = false;
            UIFactory.Stretch(cost.rectTransform);
        }

        private void ShowInfoArt(UpgradeData u)
        {
            int level = PermanentUpgrades.Level(u);
            bool maxed = PermanentUpgrades.IsMaxed(u);

            var glow = UIFactory.Image(info, "Glow", CategoryColor(u.category), MainMenuAnimator.Soft);
            glow.raycastTarget = false; SetA(glow, 0.5f);
            AP(glow.rectTransform, 1215, 240, 230, 220);
            var icon = UIFactory.Image(info, "Icon", Color.white, UpgradeIcon(u));
            icon.preserveAspect = true; icon.enabled = icon.sprite != null;
            AP(icon.rectTransform, 1250, 266, 160, 160);
            if (icon.sprite == null)
            {
                var glyph = UIFactory.Label(info, Glyph(u.stat), 90, Plum);
                AP(glyph.rectTransform, 1250, 266, 160, 160);
            }

            var name = UIFactory.Label(info, u.displayName, 40, Ink);
            AP(name.rectTransform, 1110, 432, 450, 52);
            var lvl = UIFactory.Label(info, $"Level {level} / {u.maxLevel}   {Pips(level, u.maxLevel)}", 26, Ink);
            AP(lvl.rectTransform, 1110, 480, 450, 36);
            var desc = UIFactory.Label(info, u.DescriptionAt(maxed ? level : level + 1), 26, Ink);
            AP(desc.rectTransform, 1122, 520, 426, 66);

            string now = level > 0 ? u.FormatBonus(level) : "—";
            string change = maxed ? $"Now: +{now}  (max)" : $"Now: {(level > 0 ? "+" + now : now)}        Next: +{u.FormatBonus(level + 1)}";
            var ch = UIFactory.Label(info, change, 26, Ink);
            AP(ch.rectTransform, 1110, 620, 460, 38);
            if (!maxed)
            {
                var price = UIFactory.Label(info, $"Cost: {PermanentUpgrades.NextCost(u)} Soul Ink", 26,
                    PermanentUpgrades.CanBuy(u) ? Ink : new Color(0.6f, 0.15f, 0.2f));
                AP(price.rectTransform, 1110, 662, 460, 38);
            }

            // The Upgrade button is drawn in the picture: an invisible button over it (dimmed when you can't buy).
            bool can = PermanentUpgrades.CanBuy(u);
            var hot = UIFactory.Image(info, "Buy", new Color(0.1f, 0.03f, 0.05f, can ? 0f : 0.45f), null);
            AP(hot.rectTransform, 1150, 722, 370, 64);
            var b = hot.gameObject.AddComponent<Button>();
            b.targetGraphic = hot;
            b.transition = Selectable.Transition.None;
            b.interactable = can;
            b.onClick.AddListener(() => Buy(u));
            if (maxed)
            {
                var m = UIFactory.Label(hot.transform, "Maxed", 30, Gold);
                UIFactory.Stretch(m.rectTransform);
            }
        }

        private void Build()
        {
            if (Theme.altarFrame != null) { BuildArt(); return; }
            var t = canvas.transform;
            UIFactory.Dim(t);

            // Window: plum frame + parchment.
            var frame = UIFactory.Image(t, "Frame", Plum, null);
            UIFactory.Center(frame.rectTransform, new Vector2(1560, 880));
            frame.gameObject.AddComponent<PopIn>();
            var page = UIFactory.Image(frame.transform, "Parchment", Parchment, null);
            UIFactory.Stretch(page.rectTransform, 10f);
            var root = page.rectTransform;

            var title = UIFactory.Label(root, "Soul Altar", 58, TextDark, TextAnchor.MiddleCenter);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -50), new Vector2(700, 80));
            var sub = UIFactory.Label(root, "Spend Soul Ink on upgrades that last forever.", 24, WithA(TextDark, 0.8f), TextAnchor.MiddleCenter);
            Place(sub.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -100), new Vector2(900, 34));

            // Soul Ink total (top-right).
            var ink = UIFactory.Image(root, "InkDrop", InkTeal, null);
            ink.sprite = MainMenuAnimator.Soft;
            Place(ink.rectTransform, new Vector2(1f, 1f), new Vector2(-50, -55), new Vector2(42, 42));
            inkText = UIFactory.Label(root, "", 34, TextDark, TextAnchor.MiddleRight);
            Place(inkText.rectTransform, new Vector2(1f, 1f), new Vector2(-250, -55), new Vector2(330, 50));

            // Tabs (left).
            var tabs = UIFactory.Rect(root, "Tabs");
            tabs.anchorMin = new Vector2(0, 0); tabs.anchorMax = new Vector2(0, 1);
            tabs.pivot = new Vector2(0, 1);
            tabs.anchoredPosition = new Vector2(36, -150);
            tabs.sizeDelta = new Vector2(270, -230);
            UIFactory.VerticalList(tabs, 14f);
            foreach (UpgradeCategory c in System.Enum.GetValues(typeof(UpgradeCategory))) BuildTab(tabs, c);

            // Upgrades (center).
            grid = UIFactory.Rect(root, "Upgrades");
            grid.anchorMin = new Vector2(0, 0); grid.anchorMax = new Vector2(0, 1);
            grid.pivot = new Vector2(0, 1);
            grid.anchoredPosition = new Vector2(340, -150);
            grid.sizeDelta = new Vector2(690, -230);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(215, 250);
            gl.spacing = new Vector2(22, 22);
            gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gl.constraintCount = 3;

            // Details (right).
            var infoFrame = UIFactory.Image(root, "InfoFrame", WithA(Plum, 0.15f), null);
            var ir = infoFrame.rectTransform;
            ir.anchorMin = new Vector2(1, 0); ir.anchorMax = new Vector2(1, 1);
            ir.pivot = new Vector2(1, 1);
            ir.anchoredPosition = new Vector2(-36, -150);
            ir.sizeDelta = new Vector2(440, -230);
            info = ir;

            var hint = UIFactory.Label(root, "Tab or Esc to close", 22, WithA(TextDark, 0.75f), TextAnchor.MiddleCenter);
            Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 38), new Vector2(600, 30));

            ShowTab(tab);
        }

        private void BuildTab(RectTransform parent, UpgradeCategory c)
        {
            var b = SpriteButton(parent, "", Theme.keyButtonSprite, 30, () => ShowTab(c));
            UIFactory.Size(b, -1, 78);
            var rt = (RectTransform)b.transform;

            var glow = UIFactory.Image(rt, "Selected", Theme.settingsHighlight, null);
            glow.sprite = MainMenuAnimator.Soft;
            glow.raycastTarget = false;
            UIFactory.Stretch(glow.rectTransform, -14f);
            glow.transform.SetAsFirstSibling();
            tabGlows[c] = glow;

            var icon = UIFactory.Image(rt, "Icon", Color.white, null);
            icon.sprite = CategoryIcon(c);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.enabled = icon.sprite != null;
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0, 0.5f);
            icon.rectTransform.sizeDelta = new Vector2(64, 64);
            icon.rectTransform.anchoredPosition = new Vector2(46, 0);

            var label = b.GetComponentInChildren<Text>();
            label.text = c.ToString();
            label.alignment = TextAnchor.MiddleLeft;
            label.rectTransform.offsetMin = new Vector2(92, 0);
        }

        private void ShowTab(UpgradeCategory c)
        {
            tab = c;
            if (art)
            {
                foreach (var kv in tabGlows) kv.Value.color = new Color(1f, 1f, 1f, kv.Key == c ? 1f : 0.003f); // lit plate only on the open tab
                foreach (var kv in tabLabels) kv.Value.color = kv.Key == c ? Color.white : Cream;
            }
            else foreach (var kv in tabGlows) kv.Value.color = WithA(Theme.settingsHighlight, kv.Key == c ? 0.55f : 0f);

            var list = new List<UpgradeData>();
            foreach (var u in PermanentUpgrades.All) if (u.category == c) list.Add(u);
            if (selected == null || selected.category != c) selected = list.Count > 0 ? list[0] : null;

            for (int i = grid.childCount - 1; i >= 0; i--) Destroy(grid.GetChild(i).gameObject);
            foreach (var u in list) BuildNode(u);
            if (list.Count == 0)
            {
                var none = UIFactory.Label(grid, "No upgrades here yet.", 26, TextDark);
                UIFactory.Size(none, 400, 60);
            }
            ShowInfo();
            inkText.text = art ? $"{SaveSystem.Data.soulInk}" : $"Soul Ink  {SaveSystem.Data.soulInk}";
        }

        private void BuildNode(UpgradeData u)
        {
            if (art) { BuildNodeArt(u); return; }
            int level = PermanentUpgrades.Level(u);
            bool isSel = u == selected;

            Color cardColor = art ? (isSel ? new Color(0.86f, 0.6f, 0.5f, 0.97f) : new Color(0.97f, 0.8f, 0.66f, 0.97f))
                                  : (isSel ? WithA(Plum, 0.35f) : WithA(Plum, 0.12f));
            var card = UIFactory.Image(grid, "Node_" + u.id, cardColor, null); // solid in art mode so the moon drawing doesn't show through
            var b = card.gameObject.AddComponent<Button>();
            b.targetGraphic = card;
            var cols = b.colors;
            cols.highlightedColor = new Color(1.3f, 1.2f, 1.3f);
            cols.selectedColor = cols.normalColor;
            b.colors = cols;
            b.onClick.AddListener(() => { selected = u; ShowTab(tab); });

            var glow = UIFactory.Image(card.transform, "Glow", CategoryColor(u.category), null);
            glow.sprite = MainMenuAnimator.Soft;
            glow.raycastTarget = false;
            SetA(glow, level > 0 ? 0.45f : 0f);
            float iy = art ? -56 : -78, isz = art ? 88 : 118;
            Place(glow.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, iy), new Vector2(isz * 1.4f, isz * 1.4f));

            var icon = UIFactory.Image(card.transform, "Icon", level > 0 ? Color.white : new Color(0.75f, 0.7f, 0.75f, 1f), null);
            icon.sprite = UpgradeIcon(u);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, iy), new Vector2(isz, isz));
            if (icon.sprite == null)
            {
                icon.enabled = false;
                var glyph = UIFactory.Label(card.transform, Glyph(u.stat), 64, Plum);
                Place(glyph.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, iy), new Vector2(isz, isz));
            }

            var name = UIFactory.Label(card.transform, u.displayName, art ? 24 : 26, TextDark);
            Place(name.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, art ? 66 : 82), new Vector2(205, 34));

            var pips = UIFactory.Label(card.transform, Pips(level, u.maxLevel), 22, CategoryColor(u.category));
            pips.gameObject.AddComponent<Shadow>().effectColor = WithA(Plum, 0.6f);
            Place(pips.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, art ? 40 : 50), new Vector2(205, 28));

            string costText = PermanentUpgrades.IsMaxed(u) ? "MAX" : $"{PermanentUpgrades.NextCost(u)} ink";
            var cost = UIFactory.Label(card.transform, costText, 22,
                PermanentUpgrades.IsMaxed(u) || PermanentUpgrades.CanBuy(u) ? TextDark : new Color(0.6f, 0.15f, 0.2f));
            Place(cost.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, art ? 16 : 20), new Vector2(205, 28));
        }

        private void ShowInfo()
        {
            for (int i = info.childCount - 1; i >= 0; i--) Destroy(info.GetChild(i).gameObject);
            var u = selected;
            if (u == null) return;
            if (art) { ShowInfoArt(u); return; }
            int level = PermanentUpgrades.Level(u);
            bool maxed = PermanentUpgrades.IsMaxed(u);

            var glow = UIFactory.Image(info, "Glow", CategoryColor(u.category), null);
            glow.sprite = MainMenuAnimator.Soft;
            glow.raycastTarget = false;
            SetA(glow, 0.5f);
            Place(glow.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -105), new Vector2(230, 230));
            var icon = UIFactory.Image(info, "Icon", Color.white, null);
            icon.sprite = UpgradeIcon(u);
            icon.preserveAspect = true;
            icon.enabled = icon.sprite != null;
            Place(icon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -105), new Vector2(160, 160));
            if (icon.sprite == null)
            {
                var glyph = UIFactory.Label(info, Glyph(u.stat), 90, Plum);
                Place(glyph.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -105), new Vector2(160, 160));
            }

            var name = UIFactory.Label(info, u.displayName, 36, TextDark);
            Place(name.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -215), new Vector2(420, 46));
            var lvl = UIFactory.Label(info, $"Level {level} / {u.maxLevel}   {Pips(level, u.maxLevel)}", 24, WithA(TextDark, 0.85f));
            Place(lvl.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -252), new Vector2(420, 32));

            var desc = UIFactory.Label(info, u.DescriptionAt(maxed ? level : level + 1), 26, TextDark, TextAnchor.UpperCenter);
            Place(desc.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -320), new Vector2(390, 90));

            string now = level > 0 ? u.FormatBonus(level) : "—";
            string change = maxed ? $"Now: +{now}  (max)" : $"Now: {(level > 0 ? "+" + now : now)}      Next: +{u.FormatBonus(level + 1)}";
            var ch = UIFactory.Label(info, change, 26, TextDark);
            Place(ch.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 175), new Vector2(420, 36));

            if (!maxed)
            {
                int cost = PermanentUpgrades.NextCost(u);
                bool can = PermanentUpgrades.CanBuy(u);
                var price = UIFactory.Label(info, $"Cost: {cost} Soul Ink", 26, can ? TextDark : new Color(0.6f, 0.15f, 0.2f));
                Place(price.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 132), new Vector2(420, 34));
            }

            var buy = SpriteButton(info, maxed ? "Maxed" : "Upgrade",
                Theme.ornateButtonSprite != null ? Theme.ornateButtonSprite : Theme.keyButtonSprite, 32, () => Buy(u));
            Place((RectTransform)buy.transform, new Vector2(0.5f, 0f), new Vector2(0, 62), new Vector2(330, 66));
            buy.interactable = PermanentUpgrades.CanBuy(u);
        }

        private void Buy(UpgradeData u)
        {
            if (!PermanentUpgrades.Buy(u)) return;
            if (RunManager.Exists) RunManager.Instance.ApplyPermanentUpgradesNow();
            ShowTab(tab);
            HollowTower.Spells.SpellVisuals.Burst(PlayerCenter(), CategoryColor(u.category), 1.8f);
        }

        private static Vector3 PlayerCenter()
        {
            var p = FindAnyObjectByType<PlayerController>();
            return p != null ? p.transform.position + Vector3.up : Vector3.zero;
        }

        // ---------- helpers ----------

        private static Sprite CategoryIcon(UpgradeCategory c)
        {
            var e = ElementFor(c);
            if (e != null) return e.icon;
            if (c == UpgradeCategory.Reactions)
            {
                var fire = ElementFor(UpgradeCategory.Fire);
                return fire != null ? fire.chainReactionIcon : null;
            }
            return null;
        }

        private static Sprite UpgradeIcon(UpgradeData u)
        {
            if (u.icon != null) return u.icon;
            var e = ElementFor(u.category);
            if (e != null) return u.stat == UpgradeStat.ElementPotency ? e.novaIcon : u.stat == UpgradeStat.OrbDamage ? e.orbIcon : e.normalAttackIcon;
            var fire = ElementFor(UpgradeCategory.Fire);
            var ice = ElementFor(UpgradeCategory.Ice);
            var lightning = ElementFor(UpgradeCategory.Lightning);
            switch (u.stat)
            {
                case UpgradeStat.ShatterDamage: return ice != null ? ice.novaIcon : null;
                case UpgradeStat.OverloadDamage: return fire != null ? fire.chainReactionIcon : null;
                case UpgradeStat.ChargedFreezeDamage: return lightning != null ? lightning.orbIcon : null;
                case UpgradeStat.DeliveryCooldown: return fire != null ? fire.projectileIcon : null;
                case UpgradeStat.ChainCharge: return lightning != null ? lightning.chainReactionIcon : null;
                default: return null;
            }
        }

        private static ElementData ElementFor(UpgradeCategory c)
        {
            if (c != UpgradeCategory.Fire && c != UpgradeCategory.Ice && c != UpgradeCategory.Lightning) return null;
            var want = c == UpgradeCategory.Fire ? ElementType.Fire : c == UpgradeCategory.Ice ? ElementType.Ice : ElementType.Lightning;
            var loadout = FindAnyObjectByType<SpellLoadout>();
            if (loadout != null)
                foreach (var e in loadout.Slots) if (e != null && e.type == want) return e;
            foreach (var e in Resources.FindObjectsOfTypeAll<ElementData>()) if (e.type == want) return e;
            return null;
        }

        private static Color CategoryColor(UpgradeCategory c) => c switch
        {
            UpgradeCategory.Fire => new Color(1f, 0.55f, 0.25f),
            UpgradeCategory.Ice => new Color(0.55f, 0.8f, 1f),
            UpgradeCategory.Lightning => new Color(0.75f, 0.55f, 1f),
            UpgradeCategory.Reactions => new Color(1f, 0.75f, 0.9f),
            _ => InkTeal,
        };

        private static string Glyph(UpgradeStat s) => s switch
        {
            UpgradeStat.MaxHealth => "+",
            UpgradeStat.MoveSpeed => "»",
            UpgradeStat.DodgeCooldown => "»",
            UpgradeStat.SoulInkGain => "*",
            _ => "*",
        };

        /// <summary>Level dots: bought ones bright, the rest faded.</summary>
        private static string Pips(int level, int max)
        {
            string on = new string('•', level), off = new string('•', Mathf.Max(0, max - level));
            return $"<size=40>{on}<color=#00000040>{off}</color></size>";
        }

        private static Button SpriteButton(Transform parent, string label, Sprite sprite, int fontSize, System.Action onClick)
        {
            var img = UIFactory.Image(parent, "Button_" + label, sprite != null ? Color.white : Plum, sprite);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var c = b.colors;
            c.highlightedColor = new Color(1f, 0.85f, 0.95f);
            c.pressedColor = new Color(0.8f, 0.72f, 0.8f);
            c.disabledColor = new Color(0.6f, 0.55f, 0.6f, 0.7f);
            c.selectedColor = c.normalColor; // 5 Dec: no leftover hover colour after a click
            b.colors = c;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            b.onClick.AddListener(() => onClick());
            var t = UIFactory.Label(img.transform, label, fontSize, TextLight);
            UIFactory.Stretch(t.rectTransform, 4f);
            return b;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            // Keep the pivot centered on the given point for nicer placement.
            rt.pivot = new Vector2(0.5f, 0.5f);
        }

        private static Color WithA(Color c, float a) { c.a = a; return c; }
        private static void SetA(Graphic g, float a) { var c = g.color; c.a = a; g.color = c; }
    }
}
