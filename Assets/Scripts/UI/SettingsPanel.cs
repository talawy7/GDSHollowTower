// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 27 Nov: Claude added Tala's settings art (frame, side tabs, key buttons,
//         dropdowns, checkboxes, slider) from UITheme. Without the art it uses the plain style.
//
// Settings window used by the main menu and the pause menu. Tabs:
//   Audio     master / music / effects volume
//   Video     fullscreen, resolution, quality, vsync
//   Gameplay  damage numbers, camera distance
//   Controls  click a key to change it (Esc cancels), reset to defaults
// Every change is applied and saved immediately (GameSettings / GameInput).
// Dropdowns: left click = next option, right click = previous.

using System;
using System.Collections.Generic;
using HollowTower.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HollowTower.UI
{
    public class SettingsPanel : MonoBehaviour
    {
        private enum Tab { Audio, Video, Gameplay, Controls }

        private RectTransform content;
        private readonly Dictionary<Tab, Button> tabButtons = new Dictionary<Tab, Button>();
        private readonly Dictionary<Tab, Image> tabSelected = new Dictionary<Tab, Image>();
        private Action onClose;
        private Tab current;
        private bool art;

        public static SettingsPanel Current { get; private set; }

        private static UITheme Theme => UIFactory.Theme;

        /// <summary>Opens the settings on top of 'parent' (a canvas).</summary>
        public static SettingsPanel Open(Transform parent, Action onClose)
        {
            var root = UIFactory.Rect(parent, "Settings");
            UIFactory.Stretch(root);
            var panel = root.gameObject.AddComponent<SettingsPanel>();
            panel.onClose = onClose;
            panel.art = Theme.settingsFrame != null && Theme.keyButtonSprite != null;
            if (panel.art) panel.BuildArt();
            else panel.BuildPlain();
            Current = panel;
            return panel;
        }

        // ---------- window ----------

        private void BuildPlain()
        {
            var theme = Theme;
            UIFactory.Dim(transform);
            var window = UIFactory.Panel(transform, new Vector2(1100, 900));

            var title = UIFactory.Label(window, "Settings", 46, theme.title, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.anchorMin = new Vector2(0, 1);
            title.rectTransform.anchorMax = new Vector2(1, 1);
            title.rectTransform.pivot = new Vector2(0.5f, 1);
            title.rectTransform.sizeDelta = new Vector2(0, 80);
            title.rectTransform.anchoredPosition = new Vector2(0, -10);

            var tabs = UIFactory.Rect(window, "Tabs");
            tabs.anchorMin = new Vector2(0, 1);
            tabs.anchorMax = new Vector2(1, 1);
            tabs.pivot = new Vector2(0.5f, 1);
            tabs.sizeDelta = new Vector2(-80, 60);
            tabs.anchoredPosition = new Vector2(0, -95);
            UIFactory.HorizontalList(tabs, 12f);
            foreach (Tab t in Enum.GetValues(typeof(Tab)))
            {
                Tab tab = t;
                var b = UIFactory.Button(tabs, t.ToString(), () => ShowTab(tab), 26);
                UIFactory.Size(b, 230, 56);
                tabButtons[t] = b;
            }

            content = UIFactory.Rect(window, "Content");
            content.anchorMin = new Vector2(0, 0);
            content.anchorMax = new Vector2(1, 1);
            content.offsetMin = new Vector2(60, 110);
            content.offsetMax = new Vector2(-60, -175);

            var back = UIFactory.Button(window, "Back", Close, 30);
            var brt = (RectTransform)back.transform;
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0);
            brt.pivot = new Vector2(0.5f, 0);
            brt.sizeDelta = new Vector2(300, 70);
            brt.anchoredPosition = new Vector2(0, 25);

            ShowTab(Tab.Audio);
        }

        /// <summary>Window from Tala's art: the frame has the side tabs, title and Back drawn in.</summary>
        private void BuildArt()
        {
            var theme = Theme;
            UIFactory.Dim(transform);

            var frame = UIFactory.Image(transform, "SettingsFrame", Color.white, null);
            frame.sprite = theme.settingsFrame;
            frame.type = Image.Type.Simple;
            float aspect = theme.settingsFrame.rect.width / theme.settingsFrame.rect.height;
            UIFactory.Center(frame.rectTransform, new Vector2(1560, 1560 / aspect));
            var window = frame.rectTransform;

            Tab[] order = { Tab.Audio, Tab.Video, Tab.Gameplay, Tab.Controls };
            for (int i = 0; i < order.Length && i < theme.settingsTabAreas.Length; i++)
            {
                Tab tab = order[i];
                var area = theme.settingsTabAreas[i];
                // Soft light behind the selected tab.
                var sel = UIFactory.Image(window, "Selected_" + tab, theme.settingsHighlight, null);
                sel.sprite = MainMenuAnimator.Soft;
                sel.raycastTarget = false;
                PlaceCentered(sel.rectTransform, area, 1.15f, 1.6f);
                tabSelected[tab] = sel;
                tabButtons[tab] = HotArea(window, "Tab_" + tab, area, () => ShowTab(tab));
            }
            HotArea(window, "Back", theme.settingsBackArea, Close);

            content = UIFactory.Rect(window, "Content");
            var c = theme.settingsContentArea;
            content.anchorMin = new Vector2(c.x, c.y);
            content.anchorMax = new Vector2(c.x + c.width, c.y + c.height);
            content.offsetMin = content.offsetMax = Vector2.zero;

            ShowTab(Tab.Audio);
        }

        /// <summary>Invisible button over something drawn in the art, with a soft glow on hover.</summary>
        private static Button HotArea(RectTransform parent, string name, Rect area, Action onClick)
        {
            var glow = UIFactory.Image(parent, name, Theme.settingsHighlight, null);
            glow.sprite = MainMenuAnimator.Soft;
            PlaceCentered(glow.rectTransform, area, 1.1f, 1.5f);
            var b = glow.gameObject.AddComponent<Button>();
            b.targetGraphic = glow;
            var colors = b.colors;
            colors.normalColor = new Color(1, 1, 1, 0f);
            colors.highlightedColor = new Color(1, 1, 1, 0.35f);
            colors.selectedColor = new Color(1, 1, 1, 0f);
            colors.pressedColor = new Color(1, 1, 1, 0.6f);
            colors.fadeDuration = 0.15f;
            b.colors = colors;
            b.onClick.AddListener(() => onClick());
            return b;
        }

        private static void PlaceCentered(RectTransform rt, Rect area, float growX, float growY)
        {
            rt.anchorMin = new Vector2(area.x - area.width * 0.5f * growX, area.y - area.height * 0.5f * growY);
            rt.anchorMax = new Vector2(area.x + area.width * 0.5f * growX, area.y + area.height * 0.5f * growY);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // ---------- tabs ----------

        private void ShowTab(Tab tab)
        {
            GameInput.CancelRebind();
            current = tab;
            if (art)
            {
                foreach (var kv in tabSelected) kv.Value.color = WithAlpha(Theme.settingsHighlight, kv.Key == tab ? 0.3f : 0f);
            }
            else
            {
                foreach (var kv in tabButtons)
                    kv.Value.GetComponentInChildren<Text>().color = kv.Key == tab ? Theme.accent : Theme.text;
            }

            for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
            var list = UIFactory.Rect(content, "List");
            UIFactory.Stretch(list);
            var layout = UIFactory.VerticalList(list, tab == Tab.Controls ? (art ? 5f : 6f) : (art ? 18f : 14f));
            if (art) layout.padding = new RectOffset(0, 0, 10, 0);

            var s = GameSettings.Current;
            switch (tab)
            {
                case Tab.Audio:
                    SliderRow(list, "Master Volume", s.masterVolume, v => { s.masterVolume = v; Changed(); });
                    SliderRow(list, "Music Volume", s.musicVolume, v => { s.musicVolume = v; Changed(); });
                    SliderRow(list, "Effects Volume", s.sfxVolume, v => { s.sfxVolume = v; Changed(); });
                    break;

                case Tab.Video:
                    ToggleRow(list, "Fullscreen", s.fullscreen, v => { s.fullscreen = v; Changed(screen: true); });
                    BuildResolutionRow(list);
                    var q = new List<string>(QualitySettings.names);
                    SelectorRow(list, "Quality", q, QualitySettings.GetQualityLevel(), i => { s.qualityLevel = i; Changed(); });
                    ToggleRow(list, "V-Sync", s.vSync, v => { s.vSync = v; Changed(); });
                    if (Application.isEditor)
                        NoteRow(list, "(Fullscreen and resolution only change in a built game, not in the editor.)");
                    break;

                case Tab.Gameplay:
                    ToggleRow(list, "Damage Numbers", s.showDamageNumbers, v => { s.showDamageNumbers = v; Changed(); });
                    SliderRow(list, "Camera Distance", Mathf.InverseLerp(7f, 20f, s.cameraDistance),
                        v => { s.cameraDistance = Mathf.Lerp(7f, 20f, v); Changed(); });
                    NoteRow(list, "Tip: Ctrl + mouse wheel (or Page Up / Page Down) zooms during play.");
                    break;

                case Tab.Controls:
                    GameInput.EnsureInitialized();
                    foreach (var r in GameInput.RebindableList) RebindRow(list, r);
                    var resetRow = UIFactory.Rect(list, "ResetRow");
                    UIFactory.Size(resetRow, -1, art ? 62 : 50);
                    var reset = MakeButton(resetRow, "Reset to Defaults", () => { GameInput.ResetBindings(); ShowTab(Tab.Controls); });
                    UIFactory.Center((RectTransform)reset.transform, new Vector2(art ? 420 : 400, art ? 62 : 50));
                    NoteRow(list, "Click a key, then press the new key. Esc cancels. Mouse wheel and Ctrl+wheel can't be changed.");
                    break;
            }
        }

        private static void Changed(bool screen = false)
        {
            GameSettings.Apply(screen);
            GameSettings.Save();
        }

        private static Color WithAlpha(Color c, float a) { c.a = a; return c; }

        /// <summary>Thin outline in the text's own color: makes thin serif letters easier to read.</summary>
        private static void Thicken(Text t, float alpha = 0.55f)
        {
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = WithAlpha(t.color, alpha);
            o.effectDistance = new Vector2(0.7f, -0.7f);
        }

        // ---------- rows ----------

        private int LabelSize => art ? 30 : 28;
        private float ControlWidth => art ? 400f : -1f;

        /// <summary>Label on the left, (art) a thin line with a diamond, then the control holder on the right.</summary>
        private RectTransform Row(Transform parent, string label, float height, out RectTransform control, float controlWidth = -1f)
        {
            var row = UIFactory.Rect(parent, "Row_" + label);
            UIFactory.HorizontalList(row, art ? 14f : 20f);
            UIFactory.Size(row, -1, height);
            var t = UIFactory.Label(row, label, LabelSize, art ? Theme.settingsText : Theme.text, TextAnchor.MiddleLeft,
                                    FontStyle.Normal);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            UIFactory.Size(t, art ? 320 : 380, height);

            if (art)
            {
                // Divider line with a little diamond near the control, like the mockup.
                var line = UIFactory.Rect(row, "Line");
                UIFactory.Size(line, -1, height, 1);
                var bar = UIFactory.Image(line, "Bar", WithAlpha(Theme.settingsText, 0.35f), null);
                bar.raycastTarget = false;
                bar.rectTransform.anchorMin = new Vector2(0, 0.5f);
                bar.rectTransform.anchorMax = new Vector2(1, 0.5f);
                bar.rectTransform.sizeDelta = new Vector2(0, 2);
                var dia = UIFactory.Image(line, "Diamond", WithAlpha(Theme.settingsText, 0.8f), null);
                dia.sprite = MainMenuAnimator.Sparkle;
                dia.raycastTarget = false;
                dia.rectTransform.anchorMin = dia.rectTransform.anchorMax = new Vector2(0.75f, 0.5f);
                dia.rectTransform.sizeDelta = new Vector2(22, 22);

                control = UIFactory.Rect(row, "Control");
                UIFactory.Size(control, controlWidth > 0 ? controlWidth : ControlWidth, height);
            }
            else
            {
                control = UIFactory.Rect(row, "Control");
                UIFactory.Size(control, -1, height, 1);
            }
            return row;
        }

        private void SliderRow(Transform parent, string label, float value, Action<float> onChange)
        {
            Row(parent, label, art ? 58 : 54, out var holder);
            Text percent = null;
            void ShowPercent(float v) { if (percent != null) percent.text = Mathf.RoundToInt(v * 100f) + "%"; }

            Slider slider;
            if (art) slider = ArtSlider(holder, value, v => { ShowPercent(v); onChange(v); });
            else slider = UIFactory.Slider(holder, 0f, 1f, value, v => { ShowPercent(v); onChange(v); });
            var srt = (RectTransform)slider.transform;
            srt.anchorMin = new Vector2(0, 0.5f);
            srt.anchorMax = new Vector2(1, 0.5f);
            srt.offsetMin = new Vector2(0, art ? -16 : -20);
            srt.offsetMax = new Vector2(art ? -78 : -100, art ? 16 : 20);

            percent = UIFactory.Label(holder, "", 26, art ? Theme.settingsText : Theme.textDim, TextAnchor.MiddleRight);
            percent.rectTransform.anchorMin = new Vector2(1, 0);
            percent.rectTransform.anchorMax = new Vector2(1, 1);
            percent.rectTransform.pivot = new Vector2(1, 0.5f);
            percent.rectTransform.sizeDelta = new Vector2(art ? 74 : 90, 0);
            ShowPercent(value);
        }

        private void ToggleRow(Transform parent, string label, bool value, Action<bool> onChange)
        {
            Row(parent, label, art ? 58 : 54, out var holder);
            Toggle t;
            if (art)
            {
                var box = UIFactory.Image(holder, "CheckBox", Color.white, null);
                box.sprite = Theme.checkBoxSprite;
                t = box.gameObject.AddComponent<Toggle>();
                var check = UIFactory.Image(box.transform, "CheckMark", Color.white, null);
                check.sprite = Theme.checkMarkSprite;
                check.raycastTarget = false;
                UIFactory.Stretch(check.rectTransform);
                t.targetGraphic = box;
                t.graphic = check;
                t.isOn = value;
                t.onValueChanged.AddListener(v => onChange(v));
                var c = t.colors;
                c.highlightedColor = new Color(1f, 0.9f, 0.95f);
                c.pressedColor = new Color(0.85f, 0.8f, 0.85f);
                t.colors = c;
            }
            else t = UIFactory.Toggle(holder, value, onChange);
            var rt = (RectTransform)t.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 0.5f);
            rt.sizeDelta = art ? new Vector2(46, 46) : new Vector2(44, 44);
            rt.anchoredPosition = Vector2.zero;
        }

        private void SelectorRow(Transform parent, string label, IList<string> options, int index, Action<int> onChange)
        {
            Row(parent, label, art ? 58 : 54, out var holder);
            if (!art)
            {
                UIFactory.Selector(holder, options, index, onChange);
                UIFactory.Stretch((RectTransform)holder.GetChild(0));
                return;
            }

            // Dropdown look: left click = next option, right click = previous.
            var box = UIFactory.Image(holder, "Dropdown", Color.white, null);
            box.sprite = Theme.dropdownSprite;
            box.type = Image.Type.Sliced;
            var rt = box.rectTransform;
            rt.anchorMin = new Vector2(0, 0.5f);
            rt.anchorMax = new Vector2(1, 0.5f);
            rt.sizeDelta = new Vector2(0, 50);
            var text = UIFactory.Label(box.transform, "", 28, Theme.settingsTextOnDark, TextAnchor.MiddleLeft);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(22, 0);
            text.rectTransform.offsetMax = new Vector2(-60, 0);

            int currentIndex = Mathf.Clamp(index, 0, Mathf.Max(0, options.Count - 1));
            void Show() => text.text = options.Count > 0 ? options[currentIndex] : "-";
            Show();
            var b = box.gameObject.AddComponent<Button>();
            b.targetGraphic = box;
            var c = b.colors;
            c.highlightedColor = new Color(1f, 0.88f, 0.95f);
            c.pressedColor = new Color(0.8f, 0.75f, 0.8f);
            b.colors = c;
            var cycler = box.gameObject.AddComponent<ClickCycler>();
            cycler.onStep = d =>
            {
                if (options.Count == 0) return;
                currentIndex = (currentIndex + d + options.Count) % options.Count;
                Show();
                onChange?.Invoke(currentIndex);
            };
        }

        private void NoteRow(Transform parent, string text)
        {
            var t = UIFactory.Label(parent, text, art ? 20 : 22, art ? Theme.settingsText : Theme.textDim,
                                    art ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
            UIFactory.Size(t, -1, 40);
        }

        private void BuildResolutionRow(Transform parent)
        {
            var s = GameSettings.Current;
            var sizes = new List<Vector2Int>();
            foreach (var r in Screen.resolutions)
            {
                var v = new Vector2Int(r.width, r.height);
                if (!sizes.Contains(v)) sizes.Add(v);
            }
            if (sizes.Count == 0) sizes.Add(new Vector2Int(Screen.width, Screen.height));

            var names = sizes.ConvertAll(v => $"{v.x} × {v.y}");
            int wantW = s.resolutionWidth > 0 ? s.resolutionWidth : Screen.width;
            int wantH = s.resolutionHeight > 0 ? s.resolutionHeight : Screen.height;
            int index = sizes.FindIndex(v => v.x == wantW && v.y == wantH);
            if (index < 0) index = sizes.Count - 1;

            SelectorRow(parent, "Resolution", names, index, i =>
            {
                s.resolutionWidth = sizes[i].x;
                s.resolutionHeight = sizes[i].y;
                Changed(screen: true);
            });
        }

        private void RebindRow(Transform parent, GameInput.Rebindable r)
        {
            Row(parent, r.label, art ? 38f : 42f, out var holder, 250f);
            Button button = null;
            button = MakeKeyButton(holder, GameInput.DisplayName(r), () =>
            {
                UIFactory.SetButtonText(button, "press a key...");
                GameInput.StartRebind(r, () =>
                {
                    if (button != null) UIFactory.SetButtonText(button, GameInput.DisplayName(r));
                });
            });
            var rt = (RectTransform)button.transform;
            if (art)
            {
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 0.5f);
                rt.sizeDelta = new Vector2(250, 40);
                rt.anchoredPosition = Vector2.zero;
            }
            else UIFactory.Stretch(rt);
        }

        // ---------- art controls ----------

        private Button MakeKeyButton(Transform parent, string label, Action onClick)
        {
            if (!art) return UIFactory.Button(parent, label, onClick, 24);
            return SpriteButton(parent, label, Theme.keyButtonSprite, 26, onClick);
        }

        private Button MakeButton(Transform parent, string label, Action onClick)
        {
            if (!art) return UIFactory.Button(parent, label, onClick, 24);
            return SpriteButton(parent, label, Theme.ornateButtonSprite != null ? Theme.ornateButtonSprite : Theme.keyButtonSprite, 30, onClick);
        }

        private static Button SpriteButton(Transform parent, string label, Sprite sprite, int fontSize, Action onClick)
        {
            var img = UIFactory.Image(parent, "Button_" + label, Color.white, sprite);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var c = b.colors;
            c.normalColor = Color.white;
            c.highlightedColor = new Color(1f, 0.85f, 0.95f);
            c.selectedColor = Color.white;
            c.pressedColor = new Color(0.8f, 0.72f, 0.8f);
            c.fadeDuration = 0.1f;
            b.colors = c;
            b.onClick.AddListener(() => onClick());
            var t = UIFactory.Label(img.transform, label, fontSize, Theme.settingsTextOnDark, TextAnchor.MiddleCenter);
            UIFactory.Stretch(t.rectTransform, 2f);
            return b;
        }

        private static Slider ArtSlider(Transform parent, float value, Action<float> onChange)
        {
            var theme = Theme;
            var root = UIFactory.Rect(parent, "Slider");
            var s = root.gameObject.AddComponent<Slider>();

            var track = UIFactory.Image(root, "Track", Color.white, theme.sliderTrackSprite);
            UIFactory.Stretch(track.rectTransform);
            track.raycastTarget = true;

            // The fill sits inside the track's inner groove.
            var fillArea = UIFactory.Rect(root, "Fill Area");
            fillArea.anchorMin = Vector2.zero;
            fillArea.anchorMax = Vector2.one;
            fillArea.offsetMin = new Vector2(14, 8);
            fillArea.offsetMax = new Vector2(-14, -8);
            var fill = UIFactory.Image(fillArea, "Fill", Color.white, null);
            fill.sprite = theme.sliderFillSprite;
            fill.type = Image.Type.Simple;
            fill.rectTransform.sizeDelta = Vector2.zero;

            var handleArea = UIFactory.Rect(root, "Handle Slide Area");
            UIFactory.Stretch(handleArea);
            handleArea.offsetMin = new Vector2(16, 0);
            handleArea.offsetMax = new Vector2(-16, 0);
            var handle = UIFactory.Image(handleArea, "Handle", Color.white, null);
            handle.sprite = theme.sliderHandleSprite;
            handle.type = Image.Type.Simple;
            handle.rectTransform.sizeDelta = new Vector2(44, 12); // height: stretched to the slider + 12

            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = Slider.Direction.LeftToRight;
            s.minValue = 0f;
            s.maxValue = 1f;
            s.value = value;
            var c = s.colors;
            c.highlightedColor = new Color(1f, 0.9f, 0.95f);
            s.colors = c;
            s.onValueChanged.AddListener(v => onChange(v));
            return s;
        }

        // ---------- closing ----------

        public void Close()
        {
            GameInput.CancelRebind();
            if (Current == this) Current = null;
            Destroy(gameObject);
            onClose?.Invoke();
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }
    }

    /// <summary>Left click steps +1, right click steps -1 (used by the dropdowns).</summary>
    public class ClickCycler : MonoBehaviour, IPointerClickHandler
    {
        public Action<int> onStep;

        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) onStep?.Invoke(1);
            else if (e.button == PointerEventData.InputButton.Right) onStep?.Invoke(-1);
        }
    }
}
