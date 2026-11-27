// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Builds Unity UI (uGUI) elements from code: canvas, panels, labels, buttons,
// sliders, toggles, "< option >" selectors and a yes/no dialog.
// Every menu uses this, so they all share one look (see UITheme).
// Building in code means no scene or prefab wiring is needed for menus.

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HollowTower.UI
{
    public static class UIFactory
    {
        private static UITheme theme;

        public static UITheme Theme
        {
            get
            {
                if (theme == null) theme = Resources.Load<UITheme>("UITheme");
                if (theme == null) theme = ScriptableObject.CreateInstance<UITheme>();
                return theme;
            }
        }

        public static Font Font => Theme.font != null ? Theme.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // ---------- setup ----------

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var go = new GameObject("EventSystem");
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }

        public static Canvas CreateCanvas(string name, int sortOrder)
        {
            EnsureEventSystem();
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        // ---------- basic pieces ----------

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
        }

        public static void Center(RectTransform rt, Vector2 size, Vector2 offset = default)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = offset;
        }

        public static Image Image(Transform parent, string name, Color color, Sprite sprite = null)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            if (sprite != null) { img.sprite = sprite; img.type = UnityEngine.UI.Image.Type.Sliced; }
            return img;
        }

        /// <summary>Full-screen dark layer that also blocks clicks to things behind it.</summary>
        public static Image Dim(Transform parent)
        {
            var img = Image(parent, "Dim", Theme.screenDim);
            Stretch(img.rectTransform);
            return img;
        }

        /// <summary>Framed panel: border + inner panel. Returns the inner panel.</summary>
        public static RectTransform Panel(Transform parent, Vector2 size, Vector2 offset = default)
        {
            var border = Image(parent, "PanelBorder", Theme.panelBorder);
            Center(border.rectTransform, size + new Vector2(6, 6), offset);
            var inner = Image(border.transform, "Panel", Theme.panel, Theme.panelSprite);
            Stretch(inner.rectTransform, 3f);
            return inner.rectTransform;
        }

        public static Text Label(Transform parent, string text, int size, Color color,
                                 TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var rt = Rect(parent, "Label");
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = style;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Makes children stack top-to-bottom with spacing.</summary>
        public static VerticalLayoutGroup VerticalList(RectTransform rt, float spacing, int padding = 0,
                                                       TextAnchor align = TextAnchor.UpperCenter)
        {
            var v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(padding, padding, padding, padding);
            v.childAlignment = align;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static HorizontalLayoutGroup HorizontalList(RectTransform rt, float spacing, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childAlignment = align;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false; // children keep their own height (centered)
            return h;
        }

        /// <summary>Fixed size for an element inside a layout group.</summary>
        public static LayoutElement Size(Component c, float width = -1, float height = -1, float flexibleWidth = -1)
        {
            var le = c.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            if (width >= 0) le.preferredWidth = width;
            if (height >= 0) { le.preferredHeight = height; le.flexibleHeight = 0f; }
            if (flexibleWidth >= 0) le.flexibleWidth = flexibleWidth;
            return le;
        }

        // ---------- controls ----------

        public static Button Button(Transform parent, string label, Action onClick, int fontSize = 28)
        {
            var img = Image(parent, "Button_" + label, Color.white, Theme.buttonSprite);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var colors = b.colors;
            colors.normalColor = Theme.button;
            colors.highlightedColor = Theme.buttonHover;
            colors.selectedColor = Theme.buttonHover;
            colors.pressedColor = Theme.buttonPressed;
            colors.disabledColor = Theme.buttonDisabled;
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            b.colors = colors;
            if (onClick != null) b.onClick.AddListener(() => onClick());

            var t = Label(img.transform, label, fontSize, Theme.text);
            Stretch(t.rectTransform, 6f);
            return b;
        }

        public static void SetButtonText(Button b, string text)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = text;
        }

        public static Slider Slider(Transform parent, float min, float max, float value, Action<float> onChange)
        {
            var root = Rect(parent, "Slider");
            var s = root.gameObject.AddComponent<Slider>();

            var bg = Image(root, "Background", Theme.buttonPressed);
            bg.rectTransform.anchorMin = new Vector2(0f, 0.35f);
            bg.rectTransform.anchorMax = new Vector2(1f, 0.65f);
            bg.rectTransform.offsetMin = bg.rectTransform.offsetMax = Vector2.zero;

            var fillArea = Rect(root, "Fill Area");
            fillArea.anchorMin = new Vector2(0f, 0.35f);
            fillArea.anchorMax = new Vector2(1f, 0.65f);
            fillArea.offsetMin = new Vector2(5, 0);
            fillArea.offsetMax = new Vector2(-12, 0);
            var fill = Image(fillArea, "Fill", Theme.accent);
            fill.rectTransform.sizeDelta = new Vector2(10, 0);

            var handleArea = Rect(root, "Handle Slide Area");
            Stretch(handleArea);
            handleArea.offsetMin = new Vector2(10, 0);
            handleArea.offsetMax = new Vector2(-10, 0);
            var handle = Image(handleArea, "Handle", Theme.text);
            handle.rectTransform.sizeDelta = new Vector2(20, 0);

            s.fillRect = fill.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue = min;
            s.maxValue = max;
            s.value = value;
            if (onChange != null) s.onValueChanged.AddListener(v => onChange(v));
            return s;
        }

        public static Toggle Toggle(Transform parent, bool value, Action<bool> onChange)
        {
            var bg = Image(parent, "Toggle", Theme.buttonPressed);
            var t = bg.gameObject.AddComponent<Toggle>();
            var check = Image(bg.transform, "Checkmark", Theme.accent);
            Stretch(check.rectTransform, 6f);
            t.targetGraphic = bg;
            t.graphic = check;
            t.isOn = value;
            if (onChange != null) t.onValueChanged.AddListener(v => onChange(v));
            return t;
        }

        /// <summary>"&lt; option &gt;" picker. Returns a setter so the caller can change the shown option.</summary>
        public static Action<int> Selector(Transform parent, IList<string> options, int index, Action<int> onChange)
        {
            var row = Rect(parent, "Selector");
            HorizontalList(row, 8f);
            int current = Mathf.Clamp(index, 0, Mathf.Max(0, options.Count - 1));

            Text valueLabel = null;
            void Show() { if (valueLabel != null) valueLabel.text = options.Count > 0 ? options[current] : "-"; }
            void Step(int d)
            {
                if (options.Count == 0) return;
                current = (current + d + options.Count) % options.Count;
                Show();
                onChange?.Invoke(current);
            }

            Size(Button(row, "<", () => Step(-1), 26), 50, 44);
            var valueBox = Image(row, "Value", Theme.buttonPressed);
            Size(valueBox, -1, 44, 1);
            valueLabel = Label(valueBox.transform, "", 24, Theme.text);
            Stretch(valueLabel.rectTransform, 4f);
            Size(Button(row, ">", () => Step(1), 26), 50, 44);
            Show();

            return i => { current = Mathf.Clamp(i, 0, Mathf.Max(0, options.Count - 1)); Show(); };
        }

        /// <summary>Yes / No popup on top of everything in 'parent'.</summary>
        public static GameObject Confirm(Transform parent, string message, string yes, string no, Action onYes, Action onNo = null)
        {
            var root = Rect(parent, "ConfirmDialog");
            Stretch(root);
            Dim(root);
            var panel = Panel(root, new Vector2(760, 330));
            var msg = Label(panel, message, 28, Theme.text);
            msg.rectTransform.anchorMin = new Vector2(0f, 0.35f);
            msg.rectTransform.anchorMax = new Vector2(1f, 1f);
            msg.rectTransform.offsetMin = new Vector2(40, 0);
            msg.rectTransform.offsetMax = new Vector2(-40, -30);

            var row = Rect(panel, "Buttons");
            row.anchorMin = new Vector2(0f, 0f);
            row.anchorMax = new Vector2(1f, 0.35f);
            row.offsetMin = new Vector2(60, 30);
            row.offsetMax = new Vector2(-60, -10);
            HorizontalList(row, 30f);
            var yesB = Button(row, yes, () => { UnityEngine.Object.Destroy(root.gameObject); onYes?.Invoke(); });
            Size(yesB, 260, 70);
            yesB.GetComponentInChildren<Text>().color = Theme.danger;
            Size(Button(row, no, () => { UnityEngine.Object.Destroy(root.gameObject); onNo?.Invoke(); }), 260, 70);
            return root.gameObject;
        }
    }
}
