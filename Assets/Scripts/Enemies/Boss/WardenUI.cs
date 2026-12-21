// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: UI for the Warden fight.
//   WardenDialogue : the talk before the fight. His lines type out; F, Space, Enter or click goes on.
//                    At the end you pick one of two answers, he replies, and the fight starts.
//                    The game is paused while it's open (GameInput.PushMenu).
//   CinematicBars  : black bars at the top and bottom during his entrance cutscene.
//   BossHealthBar  : "THE WARDEN" bar at the top of the screen, with his current element
//                    and a mark at half health (phase 2).
// 12 Dec (Tala): his talk box is a Warden version of Tala's Scribe frame without any picture:
//   Resources/UI/Warden/WardenDialogFrame.png (ash parchment, crimson vines, "The Warden" banner, no photo
//   window). His line types across the left part; your two answers are dark red buttons on the right
//   (WardenButton.png). Without the art it falls back to subtitles at the bottom.
// 14 Dec (Kerem, sound only): each line of the talk is spoken (WardenVoice, line marked "// sound").
// 21 Dec (Tala, from a reference photo): BossTitleCard, the big "THE WARDEN" (pale lavender) and
//   "Keeper of the Hollow Tower" (warm gold) title on his landing. The subtitle line is lavender, not white.
// 21 Dec, later (Tala: "remove the box where the boss talks", "make the fonts white"): no parchment box any more;
//   his lines are white subtitles inside the bottom black bar, and the title card text is white too.

using System;
using HollowTower.Core;
using HollowTower.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HollowTower.Enemies.Boss
{
    [Serializable]
    public class WardenScript
    {
        [TextArea] public string[] lines =
        {
            "So. The little witch climbs all the way up my tower.",
            "Every soul on the floors below was a prisoner once. Every one of them tried what you are trying.",
            "I hold the only key out of the Hollow Tower. I have held it for three hundred years.",
            "Tell me, witch... why should I let you leave?",
        };
        public string answerA = "Because I'm innocent.";
        [TextArea] public string replyA = "Innocent? Nobody here is innocent. Only caught.";
        public string answerB = "You won't have a choice.";
        [TextArea] public string replyB = "Ha! Good. I was hoping you would say that.";
        [TextArea] public string lastLine = "Fire. Ice. Lightning. I know every element you carry, because I carry them too. Come!";
    }

    public class WardenDialogue : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }

        private static readonly Color NameColor = new Color(1f, 0.35f, 0.25f, 1f);

        private WardenScript script;
        private Action onDone;
        private Text lineText, hint;
        private RectTransform answers;
        private string full = "";
        private float typed;
        private int index;           // which line
        private int stage;           // 0 lines, 1 choosing, 2 reply, 3 last line
        private float openedAt;
        private bool art;

        public static void Open(WardenScript script, Action onDone)
        {
            if (IsOpen) { onDone?.Invoke(); return; }
            var canvas = UIFactory.CreateCanvas("WardenDialogue", 57);
            var d = canvas.gameObject.AddComponent<WardenDialogue>();
            IsOpen = true;
            GameInput.PushMenu();
            d.script = script ?? new WardenScript();
            d.onDone = onDone;
            d.openedAt = Time.unscaledTime;
            d.Build(); // 21 Dec: always subtitles in the black bar (the parchment box is no longer used)
            d.SetLine(d.script.lines.Length > 0 ? d.script.lines[0] : "...");
        }

        private static readonly Color Cream = new Color(0.97f, 0.93f, 0.9f, 1f);
        private static readonly Color Hover = new Color(1f, 0.75f, 0.45f, 1f);

        private void Build()
        {
            // Subtitles: no box, no picture (12 Dec).
            var root = UIFactory.Rect(transform, "Subtitles");
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 0f);
            root.anchoredPosition = new Vector2(0f, 0f);
            root.sizeDelta = new Vector2(1500f, 130f); // 21 Dec: fits the bottom black bar

            var name = UIFactory.Label(root, "THE WARDEN", 24, NameColor, TextAnchor.UpperCenter, FontStyle.Bold);
            Soft(name);
            name.enabled = false; // 21 Dec: the title card names him; the bar shows only his line
            var nr = name.rectTransform;
            nr.anchorMin = new Vector2(0f, 1f); nr.anchorMax = new Vector2(1f, 1f); nr.pivot = new Vector2(0.5f, 1f);
            nr.sizeDelta = new Vector2(0f, 32f); nr.anchoredPosition = Vector2.zero;

            lineText = UIFactory.Label(root, "", 36, Color.white, TextAnchor.MiddleCenter); // 21 Dec: white, centred in the bar
            Soft(lineText);
            var lr = lineText.rectTransform;
            lr.anchorMin = Vector2.zero; lr.anchorMax = Vector2.one;
            lr.offsetMin = new Vector2(0f, 26f); lr.offsetMax = new Vector2(0f, -8f); // 21 Dec

            hint = UIFactory.Label(root, "", 20, new Color(1f, 1f, 1f, 0.45f), TextAnchor.LowerCenter, FontStyle.Italic);
            var hr = hint.rectTransform;
            hr.anchorMin = new Vector2(0f, 0f); hr.anchorMax = new Vector2(1f, 0f); hr.pivot = new Vector2(0.5f, 0f);
            hr.sizeDelta = new Vector2(0f, 28f); hr.anchoredPosition = Vector2.zero;

            answers = UIFactory.Rect(transform, "Answers");
            answers.anchorMin = answers.anchorMax = answers.pivot = new Vector2(0.5f, 0f);
            answers.anchoredPosition = new Vector2(0f, 230f);
            answers.sizeDelta = new Vector2(900f, 130f);
            UIFactory.VerticalList(answers, 10f, 0, TextAnchor.LowerCenter);
        }

        private static void Soft(Text text)
        {
            var o = text.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.8f);
            o.effectDistance = new Vector2(1.5f, -1.5f);
            var sh = text.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.6f);
            sh.effectDistance = new Vector2(2f, -3f);
        }

        /// <summary>An answer as text: "◆ Because I'm innocent." that lights up on hover.</summary>
        private void TextAnswer(string label, Action onClick)
        {
            var txt = UIFactory.Label(answers, "\u25C6  " + label, 32, Cream, TextAnchor.MiddleCenter, FontStyle.Bold);
            Soft(txt);
            txt.raycastTarget = true;
            var b = txt.gameObject.AddComponent<Button>();
            b.targetGraphic = txt;
            var c = b.colors;
            c.normalColor = Color.white;
            c.highlightedColor = Hover;
            c.selectedColor = Color.white;
            c.pressedColor = new Color(0.8f, 0.5f, 0.3f);
            c.fadeDuration = 0.08f;
            b.colors = c;
            b.onClick.AddListener(() => onClick());
            UIFactory.Size(txt, 900, 50);
        }

        // ---------- the box (12 Dec) ----------
        // Placed in the picture's own pixels (2172 x 724, 0,0 = top-left), like the Scribe's box.
        private const float ArtW = 2172f, ArtH = 724f;
        private static readonly Color Ink = new Color(0.17f, 0.04f, 0.06f, 1f);
        private static readonly Color InkSoft = new Color(0.32f, 0.08f, 0.1f, 0.75f);

        private void BuildArt(Sprite frameArt)
        {
            art = true;
            var dim = UIFactory.Image(transform, "Dim", new Color(0f, 0f, 0f, 0.3f));
            UIFactory.Stretch(dim.rectTransform);

            float scale = 1100f / ArtW;
            var outer = UIFactory.Rect(transform, "Box");
            outer.anchorMin = outer.anchorMax = outer.pivot = new Vector2(0.5f, 0f);
            outer.anchoredPosition = new Vector2(0f, 14f);
            outer.sizeDelta = new Vector2(ArtW, ArtH) * scale;
            outer.gameObject.AddComponent<PopIn>();
            var box = UIFactory.Rect(outer, "Art");
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
            box.sizeDelta = new Vector2(ArtW, ArtH);
            box.localScale = Vector3.one * scale;

            var frame = UIFactory.Image(box, "Frame", Color.white, frameArt);
            frame.raycastTarget = false;
            UIFactory.Stretch(frame.rectTransform);

            lineText = UIFactory.Label(box, "", 52, Ink, TextAnchor.UpperLeft);
            Place(lineText.rectTransform, 190, 260, 1100, 300);
            lineText.resizeTextForBestFit = true; lineText.resizeTextMinSize = 34; lineText.resizeTextMaxSize = 52;
            lineText.lineSpacing = 1.05f;

            hint = UIFactory.Label(box, "", 34, InkSoft, TextAnchor.MiddleCenter, FontStyle.Italic);
            Place(hint.rectTransform, 1350, 300, 660, 120);

            answers = UIFactory.Rect(box, "Answers");
            Place(answers, 1350, 180, 660, 360);
            UIFactory.VerticalList(answers, 24f, 0, TextAnchor.MiddleCenter);
        }

        private static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private void ArtAnswer(string label, Action onClick)
        {
            var sprite = Resources.Load<Sprite>("UI/Warden/WardenButton");
            var img = UIFactory.Image(answers, "Answer", sprite != null ? Color.white : new Color(0.3f, 0.05f, 0.07f), sprite);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var c = b.colors;
            c.highlightedColor = new Color(1f, 0.75f, 0.75f);
            c.pressedColor = new Color(0.7f, 0.55f, 0.55f);
            b.colors = c;
            b.onClick.AddListener(() => onClick());
            var txt = UIFactory.Label(img.transform, label, 38, new Color(1f, 0.9f, 0.86f));
            UIFactory.Stretch(txt.rectTransform, 4f);
            txt.rectTransform.offsetMin = new Vector2(90, 4); txt.rectTransform.offsetMax = new Vector2(-90, -4);
            while (txt.preferredWidth > 643 - 180 && txt.fontSize > 18) txt.fontSize--;
            UIFactory.Size(img, 643, 85);
        }

        private void SetLine(string text)
        {
            full = text ?? "";
            typed = 0f;
            lineText.text = "";
            HollowTower.Audio.WardenVoice.Talk(script, full); // sound
        }

        private bool Typing => typed < full.Length;

        private void Update()
        {
            if (Typing)
            {
                typed = Mathf.Min(full.Length, typed + Time.unscaledDeltaTime * 45f);
                lineText.text = full.Substring(0, Mathf.FloorToInt(typed));
            }
            hint.text = stage == 1 ? "" : Typing ? "" : stage == 3 ? "F / Click: Fight!" : "F / Click: Continue";

            if (stage == 1) return; // waiting for a button
            if (Time.unscaledTime - openedAt < 0.3f) return;
            if (!Pressed()) return;

            if (Typing) { typed = full.Length; lineText.text = full; return; }
            Next();
        }

        private static bool Pressed()
        {
            var k = Keyboard.current; var m = Mouse.current;
            return (k != null && (k.fKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame))
                || (m != null && m.leftButton.wasPressedThisFrame);
        }

        private void Next()
        {
            if (stage == 0)
            {
                index++;
                if (index < script.lines.Length) { SetLine(script.lines[index]); return; }
                stage = 1;
                if (art) { ArtAnswer(script.answerA, () => Answer(script.replyA)); ArtAnswer(script.answerB, () => Answer(script.replyB)); }
                else { TextAnswer(script.answerA, () => Answer(script.replyA)); TextAnswer(script.answerB, () => Answer(script.replyB)); }
                return;
            }
            if (stage == 2) { stage = 3; SetLine(script.lastLine); return; }
            if (stage == 3) Close();
        }

        private void Answer(string reply)
        {
            for (int i = answers.childCount - 1; i >= 0; i--) Destroy(answers.GetChild(i).gameObject);
            stage = 2;
            SetLine(reply);
            openedAt = Time.unscaledTime; // don't skip the reply with the same click
        }

        private void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            GameInput.PopMenu();
            Destroy(gameObject);
            onDone?.Invoke();
        }

        private void OnDestroy()
        {
            if (IsOpen) { IsOpen = false; GameInput.PopMenu(); }
        }
    }

    public class BossHealthBar : MonoBehaviour
    {
        private WardenBoss boss;
        private RectTransform fill, chip;
        private Image fillImage;
        private Text elementText;
        private float shown = 1f, chipValue = 1f;
        private CanvasGroup group;

        public static BossHealthBar Show(WardenBoss boss)
        {
            var canvas = UIFactory.CreateCanvas("BossHealthBar", 40);
            var bar = canvas.gameObject.AddComponent<BossHealthBar>();
            bar.boss = boss;
            bar.Build();
            boss.OnElementChanged += bar.SetElement;
            bar.SetElement(boss.Element);
            return bar;
        }

        private void Build()
        {
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;

            var root = UIFactory.Rect(transform, "Root");
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0.5f, 1f);
            root.anchoredPosition = new Vector2(0f, -30f);
            root.sizeDelta = new Vector2(1000f, 90f);

            var title = UIFactory.Label(root, "THE WARDEN", 34, new Color(1f, 0.85f, 0.8f), TextAnchor.UpperCenter, FontStyle.Bold);
            var tr = title.rectTransform; tr.anchorMin = new Vector2(0f, 1f); tr.anchorMax = new Vector2(1f, 1f); tr.pivot = new Vector2(0.5f, 1f);
            tr.sizeDelta = new Vector2(0f, 40f); tr.anchoredPosition = Vector2.zero;

            elementText = UIFactory.Label(root, "", 24, Color.white, TextAnchor.UpperRight, FontStyle.Bold);
            var er = elementText.rectTransform; er.anchorMin = new Vector2(0f, 1f); er.anchorMax = new Vector2(1f, 1f); er.pivot = new Vector2(1f, 1f);
            er.sizeDelta = new Vector2(0f, 34f); er.anchoredPosition = new Vector2(0f, -4f);

            var back = UIFactory.Image(root, "Back", new Color(0.05f, 0.02f, 0.04f, 0.9f));
            var bk = back.rectTransform; bk.anchorMin = new Vector2(0f, 0f); bk.anchorMax = new Vector2(1f, 0f); bk.pivot = new Vector2(0.5f, 0f);
            bk.sizeDelta = new Vector2(0f, 30f); bk.anchoredPosition = Vector2.zero;
            var inner = UIFactory.Rect(back.transform, "Inner"); UIFactory.Stretch(inner, 3f);

            var chipImg = UIFactory.Image(inner, "Chip", new Color(1f, 0.9f, 0.8f, 0.85f));
            chip = chipImg.rectTransform; chip.anchorMin = Vector2.zero; chip.anchorMax = Vector2.one; chip.offsetMin = chip.offsetMax = Vector2.zero;
            fillImage = UIFactory.Image(inner, "Fill", new Color(0.75f, 0.08f, 0.1f));
            fill = fillImage.rectTransform; fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one; fill.offsetMin = fill.offsetMax = Vector2.zero;

            var mark = UIFactory.Image(inner, "Half", new Color(1f, 1f, 1f, 0.6f));
            var mr = mark.rectTransform; mr.anchorMin = new Vector2(0.5f, 0f); mr.anchorMax = new Vector2(0.5f, 1f); mr.sizeDelta = new Vector2(3f, 0f);
        }

        private void SetElement(WardenElement e)
        {
            if (elementText == null) return;
            Color c = WardenBoss.ColorOf(e);
            elementText.text = WardenBoss.NameOf(e).ToUpperInvariant();
            elementText.color = c;
            if (fillImage != null) fillImage.color = Color.Lerp(new Color(0.7f, 0.06f, 0.1f), c, 0.35f);
        }

        private void Update()
        {
            if (boss == null || boss.Health == null) { Hide(); return; }
            group.alpha = Mathf.MoveTowards(group.alpha, boss.Defeated ? 0f : 1f, Time.unscaledDeltaTime * 2f);
            float v = boss.Health.Max > 0f ? boss.Health.Current / boss.Health.Max : 0f;
            shown = Mathf.MoveTowards(shown, v, Time.unscaledDeltaTime * 2f);
            chipValue = chipValue > shown ? Mathf.MoveTowards(chipValue, shown, Time.unscaledDeltaTime * 0.4f) : shown;
            fill.anchorMax = new Vector2(shown, 1f);
            chip.anchorMax = new Vector2(chipValue, 1f);
            if (boss.Defeated && group.alpha <= 0f) Hide();
        }

        public void Hide()
        {
            if (boss != null) boss.OnElementChanged -= SetElement;
            Destroy(gameObject);
        }
    }

    public class CinematicBars : MonoBehaviour
    {
        private RectTransform top, bottom;
        private float target = 1f, k;
        private const float Height = 130f;

        public static CinematicBars Show()
        {
            var canvas = UIFactory.CreateCanvas("CinematicBars", 55);
            var bars = canvas.gameObject.AddComponent<CinematicBars>();
            bars.top = Bar(canvas.transform, new Vector2(0f, 1f));
            bars.bottom = Bar(canvas.transform, new Vector2(0f, 0f));
            return bars;
        }

        private static RectTransform Bar(Transform parent, Vector2 anchorY)
        {
            var img = UIFactory.Image(parent, "Bar", Color.black);
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(0f, anchorY.y);
            rt.anchorMax = new Vector2(1f, anchorY.y);
            rt.pivot = new Vector2(0.5f, anchorY.y);
            rt.sizeDelta = new Vector2(0f, 0f);
            return rt;
        }

        public void Hide() => target = 0f;

        private void Update()
        {
            k = Mathf.MoveTowards(k, target, Time.unscaledDeltaTime * 2.5f);
            float h = Height * Mathf.SmoothStep(0f, 1f, k);
            top.sizeDelta = new Vector2(0f, h);
            bottom.sizeDelta = new Vector2(0f, h);
            if (target <= 0f && k <= 0f) Destroy(gameObject);
        }
    }

    /// <summary>21 Dec: the boss name card ("THE WARDEN" / "Keeper of the Hollow Tower") shown when he lands.
    /// Fades and slides in, holds, then fades out. Runs on unscaled time.</summary>
    public class BossTitleCard : MonoBehaviour
    {
        public static readonly Color Lavender = Color.white; // 21 Dec (Tala): white, not lavender
        public static readonly Color Gold = Color.white;     // 21 Dec (Tala): white, not gold
        public const float Duration = 3.2f; // fade in 0.5 + hold 2.1 + fade out 0.6

        private CanvasGroup group;
        private RectTransform box;
        private float t;

        public static BossTitleCard Show(string name, string title)
        {
            var canvas = UIFactory.CreateCanvas("BossTitleCard", 56);
            var card = canvas.gameObject.AddComponent<BossTitleCard>();
            card.group = canvas.gameObject.AddComponent<CanvasGroup>();
            card.group.alpha = 0f;
            card.group.blocksRaycasts = false;

            card.box = UIFactory.Rect(canvas.transform, "Title");
            card.box.anchorMin = new Vector2(0.09f, 0.26f);
            card.box.anchorMax = new Vector2(0.75f, 0.5f);
            card.box.offsetMin = card.box.offsetMax = Vector2.zero;

            var n = UIFactory.Label(card.box, name, 112, Lavender, TextAnchor.LowerLeft, FontStyle.Bold);
            Glow(n, new Color(0.16f, 0.02f, 0.22f, 0.95f));
            var nr = n.rectTransform;
            nr.anchorMin = new Vector2(0f, 0.36f); nr.anchorMax = Vector2.one;
            nr.offsetMin = nr.offsetMax = Vector2.zero;
            n.horizontalOverflow = HorizontalWrapMode.Overflow;

            var s = UIFactory.Label(card.box, title, 46, Gold, TextAnchor.UpperLeft);
            Glow(s, new Color(0.22f, 0.06f, 0f, 0.9f));
            var sr = s.rectTransform;
            sr.anchorMin = Vector2.zero; sr.anchorMax = new Vector2(1f, 0.36f);
            sr.offsetMin = new Vector2(8f, 0f); sr.offsetMax = Vector2.zero;
            s.horizontalOverflow = HorizontalWrapMode.Overflow;
            return card;
        }

        private static void Glow(Text text, Color edge)
        {
            var o = text.gameObject.AddComponent<Outline>();
            o.effectColor = edge;
            o.effectDistance = new Vector2(2f, -2f);
            var sh = text.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.75f);
            sh.effectDistance = new Vector2(4f, -5f);
        }

        private void Update()
        {
            t += Time.unscaledDeltaTime;
            float a = t < 0.5f ? t / 0.5f : t > Duration - 0.6f ? (Duration - t) / 0.6f : 1f;
            group.alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(a));
            float slide = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.7f));
            box.anchoredPosition = new Vector2(Mathf.Lerp(-40f, 0f, slide), 0f);
            box.localScale = Vector3.one * Mathf.Lerp(1.06f, 1f, slide);
            if (t >= Duration) Destroy(gameObject);
        }
    }
}
