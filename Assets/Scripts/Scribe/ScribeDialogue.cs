// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 5 Dec: Claude added sound calls (see Scripts/Audio).
// 29 Nov: Claude added conversations: a list of answers that changes as you talk.
//
// Dialogue box for the Scribe (GDD 5.x): her picture, her name and mood, her line
// (typed out letter by letter), and a list of answers (ScribeBrain.GetChoices): thank her,
// ask for advice, ask about the tower or about her, be rude, say goodbye.
// If she gives a boon, a card shows above the box.
// The game pauses while it's open. F or click finishes the typing; Esc leaves.
// Portrait: UITheme.scribePortrait (empty = a placeholder glow).
// 29 Nov: art version (UITheme.scribeFrame/scribeButton/scribeFaces): the drawn box, and her face
// changes with her mood, what you say and what she says (15 faces, see FaceFor).
// 1 Dec: 15 faces (Scribe_<Face>.png), shown in the box's own ornate window.
// 14 Dec (Tala): she is now called Morgana (name and boon title). Her ending: after a win, talking to her
//   in the Cell plays OpenEnding(): she writes your name, you ask her to come, she refuses (her sister's soul),
//   then you choose "Leave the tower." (WinScreen.ShowEscaped, then the main menu) or "Stay with Morgana."
//   (no escape screen, you stay in the Cell). Esc keeps the ending for the next talk.
// 14 Dec (Tala's new UI): the boon card uses her card art (UITheme.boonCard): "Morgana's Boon" and the text
//   are written on the parchment. Without the art it is the old plain card.
// 22 Dec (Tala): the AI mode. A "Say something to Morgana..." field under her line: Enter sends it to MorganaLLM
//   (a language model) while she shows "Morgana is writing..."; her answer, mood, face and any boon come back
//   through ScribeBrain.ApplyModel (the code decides). No key, no internet or a bad answer -> a written line.

using HollowTower.Core;
using HollowTower.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HollowTower.Scribe
{
    public class ScribeDialogue : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public static bool JustClosed => Time.frameCount - closedFrame <= 1;
        private static int closedFrame = -10;

        private Text lineText, moodText;
        private string fullLine = "";
        private float typed;
        private RectTransform answers;
        private bool answered;
        private Image face;
        private bool art;
        private float openTime;
        private InputField sayField;   // 22 Dec: type to Morgana (AI mode)
        private bool waiting;          // 22 Dec: waiting for the model

        private static readonly Color Parchment = new Color(0.90f, 0.72f, 0.70f, 1f);
        private static readonly Color Plum = new Color(0.25f, 0.08f, 0.22f, 1f);
        private static readonly Color Teal = new Color(0.3f, 0.9f, 0.82f, 1f);

        public static void Open()
        {
            if (IsOpen) return;
            var canvas = UIFactory.CreateCanvas("ScribeDialogue", 56);
            var d = canvas.gameObject.AddComponent<ScribeDialogue>();
            IsOpen = true;
            GameInput.PushMenu();
            d.openTime = Time.unscaledTime;
            d.Build(ScribeBrain.Talk());
        }

        // ---------- first time: where am I? ----------
        public const string TutorialScene = "Tutorial";

        private static readonly string[] IntroLines =
        {
            "Awake at last. You're in the Hollow Tower, child. A prison for those accused of forbidden magic.",
            "Every floor above is full of things that were once prisoners. The Warden holds the only key out.",
            "And die up there? The tower drags you back to this cell. It never lets go.",
            "You don't even know what your own magic can do, do you? Let me show you what I remember.",
        };
        private static readonly string[] IntroFaces = { "Neutral", "Wary", "Concerned", "Interested" };
        private int introIndex = -1;

        // ---------- the ending (after the Warden) ----------
        private static readonly string[] EndingLines =
        {
            "You've come back... and the Warden's key rests in your hand. I had stopped believing in such endings.",
            "Then let the ink remember. Your name, beneath hers, and beside it the one word this book has never held: Free.",
            "No. Somewhere above these cells her soul still drifts, a candle no one came to carry home.",
            "Her page lies open, the last line unwritten. I will not close this book until I find her.",
            "So go. Walk into the light and do not look back. One of us should feel the wind again.",
            "You would stay... in the dark, with me? Then we will search together, floor by floor and stone by stone, until her name is finished.",
        };
        private static readonly string[] EndingFaces = { "Surprised", "Proud", "Sad", "Determined", "Relieved", "Happy" };
        private const int EndingChoiceStep = 4;
        private int endingIndex = -1;

        /// <summary>Her last talk after a win (SaveData.endingPending).</summary>
        public static void OpenEnding()
        {
            if (IsOpen) return;
            var canvas = UIFactory.CreateCanvas("ScribeDialogue", 56);
            var d = canvas.gameObject.AddComponent<ScribeDialogue>();
            IsOpen = true;
            GameInput.PushMenu();
            d.openTime = Time.unscaledTime;
            d.endingIndex = 0;
            d.Build(new ScribeReply { text = EndingLines[0] });
            d.SetEndingFace();
        }

        private void SetEndingFace()
        {
            if (art) SetFace(System.Array.IndexOf(FaceNames, EndingFaces[Mathf.Clamp(endingIndex, 0, EndingFaces.Length - 1)]));
        }

        private void EndingNext()
        {
            endingIndex++;
            SetLine(EndingLines[endingIndex]);
            SetEndingFace();
            ShowChoices();
        }

        private void EndingDone(bool escaped)
        {
            SaveSystem.Data.endingPending = false;
            SaveSystem.Save();
            endingIndex = -1;
            Close();
            if (escaped) WinScreen.ShowEscaped();
        }

        /// <summary>The Scribe speaks first, the first time you wake in the Cell.</summary>
        public static void OpenIntro()
        {
            if (IsOpen) return;
            var canvas = UIFactory.CreateCanvas("ScribeDialogue", 56);
            var d = canvas.gameObject.AddComponent<ScribeDialogue>();
            IsOpen = true;
            GameInput.PushMenu();
            d.openTime = Time.unscaledTime;
            d.introIndex = 0;
            d.Build(new ScribeReply { text = IntroLines[0] });
            d.SetIntroFace();
        }

        private void SetIntroFace()
        {
            if (art) SetFace(System.Array.IndexOf(FaceNames, IntroFaces[Mathf.Clamp(introIndex, 0, IntroFaces.Length - 1)]));
        }

        private void IntroNext()
        {
            introIndex++;
            SetLine(IntroLines[introIndex]);
            SetIntroFace();
            ShowChoices();
        }

        private void IntroAnswer(bool teach)
        {
            SaveSystem.Data.introDone = true;
            SaveSystem.Save();
            introIndex = -1;
            if (teach) { StartLessons(); return; }
            SetLine("Suit yourself. If you change your mind, ask me. I'm not going anywhere.");
            if (art) SetFace(System.Array.IndexOf(FaceNames, "Irritated"));
            answered = true;
            for (int i = answers.childCount - 1; i >= 0; i--) Destroy(answers.GetChild(i).gameObject);
            Answer("(Leave)", Close, false);
        }

        private void StartLessons()
        {
            Close();
            if (Application.CanStreamedLevelBeLoaded(TutorialScene)) LoadingScreen.Load(TutorialScene);
            else Debug.LogWarning("[Scribe] The Tutorial scene is missing. Use Hollow Tower > Create Tutorial Scene.");
        }

        private void Build(ScribeReply reply)
        {
            var theme = UIFactory.Theme;
            var t = transform;
            var dim = UIFactory.Dim(t);
            dim.color = new Color(0, 0, 0, 0.35f);

            if (theme.scribeFrame != null)
            {
                BuildArt(reply);
                if (!string.IsNullOrEmpty(reply.boonText)) BuildBoonCard(reply.boonText);
                return;
            }

            // Box at the bottom.
            var frame = UIFactory.Image(t, "Box", Plum, null);
            var fr = frame.rectTransform;
            fr.anchorMin = fr.anchorMax = fr.pivot = new Vector2(0.5f, 0f);
            fr.anchoredPosition = new Vector2(0, 40);
            fr.sizeDelta = new Vector2(1560, 380);
            frame.gameObject.AddComponent<PopIn>();
            var page = UIFactory.Image(frame.transform, "Parchment", Parchment, null);
            UIFactory.Stretch(page.rectTransform, 8f);
            var box = page.rectTransform;

            // Portrait.
            var ring = UIFactory.Image(box, "PortraitGlow", Teal, null);
            ring.sprite = MainMenuAnimator.Soft;
            Place(ring.rectTransform, new Vector2(0, 0.5f), new Vector2(160, 0), new Vector2(300, 300));
            var portrait = UIFactory.Image(box, "Portrait", Color.white, null);
            portrait.preserveAspect = true;
            Place(portrait.rectTransform, new Vector2(0, 0.5f), new Vector2(160, 0), new Vector2(240, 240));
            if (theme.scribePortrait != null) portrait.sprite = theme.scribePortrait;
            else
            {
                portrait.sprite = MainMenuAnimator.Soft;
                portrait.color = new Color(0.15f, 0.05f, 0.18f, 0.95f);
                var quill = UIFactory.Image(portrait.transform, "Spark", Teal, null);
                quill.sprite = MainMenuAnimator.Sparkle;
                UIFactory.Stretch(quill.rectTransform, 60f);
            }

            // Name and mood.
            var name = UIFactory.Label(box, "Morgana", 40, theme.settingsText, TextAnchor.MiddleLeft);
            Place(name.rectTransform, new Vector2(0, 1), new Vector2(510, -42), new Vector2(400, 50));
            moodText = UIFactory.Label(box, MoodLabel(ScribeBrain.Mood), 24, MoodColor(ScribeBrain.Mood), TextAnchor.MiddleLeft);
            Place(moodText.rectTransform, new Vector2(0, 1), new Vector2(790, -44), new Vector2(300, 40));

            // Her line.
            lineText = UIFactory.Label(box, "", 32, theme.settingsText, TextAnchor.UpperLeft);
            var lr = lineText.rectTransform;
            lr.anchorMin = new Vector2(0, 0); lr.anchorMax = new Vector2(1, 1);
            lr.offsetMin = new Vector2(320, 100); // 22 Dec: room for the say field
            lr.offsetMax = new Vector2(-560, -85);
            SetLine(reply.text);

            // Answers (right side).
            var divider = UIFactory.Image(box, "Divider", new Color(Plum.r, Plum.g, Plum.b, 0.25f), null);
            divider.rectTransform.anchorMin = new Vector2(1, 0); divider.rectTransform.anchorMax = new Vector2(1, 1);
            divider.rectTransform.pivot = new Vector2(1, 0.5f);
            divider.rectTransform.sizeDelta = new Vector2(2, -40);
            divider.rectTransform.anchoredPosition = new Vector2(-530, 0);
            answers = UIFactory.Rect(box, "Answers");
            answers.anchorMin = new Vector2(1, 0); answers.anchorMax = new Vector2(1, 1);
            answers.pivot = new Vector2(1, 0.5f);
            answers.anchoredPosition = new Vector2(-24, 0);
            answers.sizeDelta = new Vector2(480, -36);
            UIFactory.VerticalList(answers, 8f, 0, TextAnchor.MiddleCenter);
            BuildSay(box, 26);
            Place(sayField.GetComponent<RectTransform>(), new Vector2(0, 0), new Vector2(652, 52), new Vector2(664, 56));
            ShowChoices();

            // Boon card.
            if (!string.IsNullOrEmpty(reply.boonText)) BuildBoonCard(reply.boonText);
        }

        // ---------- art version ----------
        // Everything is placed in the picture's own pixels (2172 x 724, 0,0 = top-left) and then scaled down.
        private const float ArtW = 2172f, ArtH = 724f;

        private void BuildArt(ScribeReply reply)
        {
            art = true;
            var theme = UIFactory.Theme;
            float scale = 1100f / ArtW;   // box width on a 1920 screen (change this number to resize)
            // Outer box = real size on screen (PopIn animates its scale), inner "Art" = picture pixels scaled down.
            var outer = UIFactory.Rect(transform, "Box");
            outer.anchorMin = outer.anchorMax = outer.pivot = new Vector2(0.5f, 0f);
            outer.anchoredPosition = new Vector2(0, 14);
            outer.sizeDelta = new Vector2(ArtW, ArtH) * scale;
            outer.gameObject.AddComponent<PopIn>();
            var box = UIFactory.Rect(outer, "Art");
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
            box.anchoredPosition = Vector2.zero;
            box.sizeDelta = new Vector2(ArtW, ArtH);
            box.localScale = Vector3.one * scale;

            // Face behind the frame (the frame has a hole for it).
            face = UIFactory.Image(box, "Face", Color.white, null);
            face.raycastTarget = false;
            ArtPlace(face.rectTransform, 152, 99, 343, 495);
            SetFace(FaceFor(ScribeBrain.Mood, null, ScribeBrain.LastLineId));

            var frame = UIFactory.Image(box, "Frame", Color.white, theme.scribeFrame);
            UIFactory.Stretch(frame.rectTransform);

            // Mood (her name is drawn in the picture).
            moodText = UIFactory.Label(box, "", 34, theme.settingsText, TextAnchor.MiddleCenter);
            moodText.fontStyle = FontStyle.Italic;
            ArtPlace(moodText.rectTransform, 1080, 160, 190, 56);
            moodText.text = ArtMood(ScribeBrain.Mood);

            // Her line.
            lineText = UIFactory.Label(box, "", 42, theme.settingsText, TextAnchor.UpperLeft);
            ArtPlace(lineText.rectTransform, 566, 250, 730, 200);
            lineText.resizeTextForBestFit = true; lineText.resizeTextMinSize = 22; lineText.resizeTextMaxSize = 42; // 14 Dec: 22 so long lines fit
            SetLine(reply.text);

            // Answers on the right.
            answers = UIFactory.Rect(box, "Answers");
            ArtPlace(answers, 1350, 160, 660, 390);
            UIFactory.VerticalList(answers, 12f, 0, TextAnchor.MiddleCenter);
            BuildSay(box, 32);
            ArtPlace(sayField.GetComponent<RectTransform>(), 566, 470, 730, 72);
            ShowChoices();
        }

        private static void ArtPlace(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private void ArtAnswer(string label, System.Action onClick, bool rude)
        {
            var theme = UIFactory.Theme;
            var img = UIFactory.Image(answers, "Answer_" + label, Color.white, theme.scribeButton);
            if (theme.scribeButton == null) img.color = Plum;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var c = b.colors;
            c.highlightedColor = new Color(1f, 0.82f, 0.82f);
            c.pressedColor = new Color(0.75f, 0.65f, 0.65f);
            b.colors = c;
            b.onClick.AddListener(() => onClick());
            var txt = UIFactory.Label(img.transform, label, 38, rude ? new Color(1f, 0.72f, 0.68f) : new Color(0.98f, 0.9f, 0.76f));
            UIFactory.Stretch(txt.rectTransform, 4f);
            txt.rectTransform.offsetMin = new Vector2(90, 4); txt.rectTransform.offsetMax = new Vector2(-90, -4);
            // Long answers get a smaller font so they stay on one line.
            txt.fontSize = 38;
            while (txt.preferredWidth > 643 - 180 && txt.fontSize > 18) txt.fontSize--;
            UIFactory.Size(img, 643, 85);
        }

        private void SetFace(int i)
        {
            var faces = UIFactory.Theme.scribeFaces;
            if (face == null || faces == null || faces.Length == 0) return;
            if (i < 0 || i >= faces.Length || faces[i] == null) i = 0;
            face.sprite = faces[i];
        }

        // Face names, in the order of UITheme.scribeFaces.
        public static readonly string[] FaceNames =
        {
            "Neutral", "Interested", "Happy", "Amused", "Wary", "Angry", "Irritated", "Sad",
            "Tired", "Surprised", "Confused", "Proud", "Concerned", "Determined", "Relieved",
        };

        private static int F(string name) => System.Array.IndexOf(FaceNames, name);

        /// <summary>Her face: from what you said, then from what she said, then from her mood.</summary>
        private static int FaceFor(ScribeMood mood, ScribeChoiceId? said, string line)
        {
            line ??= "";
            bool ally = mood == ScribeMood.Ally, worried = mood == ScribeMood.Worried;

            // What you said to her.
            if (said == ScribeChoiceId.Rude)
                return F(ally ? "Amused" : mood == ScribeMood.Stranger ? "Irritated" : mood == ScribeMood.Wary ? "Angry" : "Sad");
            if (said == ScribeChoiceId.Thank)
                return F(mood == ScribeMood.Stranger ? "Neutral" : mood == ScribeMood.Wary ? "Surprised" : worried ? "Relieved" : "Happy");

            // What she is saying.
            if (line.StartsWith("refuse")) return F(ally ? "Sad" : "Irritated");
            if (line.StartsWith("exhausted")) return F("Tired");
            if (line.StartsWith("smudged")) return F("Confused");
            if (line == "story_08" || line == "lorec_10") return F("Determined");
            if (line.StartsWith("story_")) return F(line == "story_01" || line == "story_02" ? "Neutral" : "Sad");
            if (line.StartsWith("whyhelp")) return F(ally ? "Happy" : "Sad");
            if (line.StartsWith("newrecord")) return F(worried ? "Relieved" : "Proud");
            if (line.StartsWith("bosshint")) return F(worried ? "Concerned" : "Determined");
            if (line.StartsWith("encouragement")) return F(ally ? "Proud" : "Determined");
            if (line.StartsWith("worried")) return F("Concerned");
            if (line.StartsWith("death")) return F(ally || worried ? "Concerned" : mood == ScribeMood.Wary ? "Irritated" : "Neutral");
            if (line.StartsWith("callback_rude")) return F(ally ? "Amused" : "Irritated");
            if (line.StartsWith("callback_thanked")) return F(mood == ScribeMood.Stranger ? "Neutral" : "Happy");
            if (line.StartsWith("callback_left")) return F("Confused");
            if (line.StartsWith("advice")) return F(worried ? "Concerned" : "Determined");
            if (line.StartsWith("rude")) return F(ally ? "Amused" : "Irritated");

            // Otherwise her mood.
            return F(mood switch
            {
                ScribeMood.Wary => "Wary",
                ScribeMood.Interested => "Interested",
                ScribeMood.Ally => "Happy",
                ScribeMood.Worried => "Concerned",
                _ => "Neutral",
            });
        }

        private static string ArtMood(ScribeMood m) => m switch
        {
            ScribeMood.Stranger => "Stranger",
            ScribeMood.Wary => "Wary",
            ScribeMood.Interested => "Interested",
            ScribeMood.Ally => "Ally",
            ScribeMood.Worried => "Worried",
            _ => "",
        };

        private void BuildBoonCard(string text)
        {
            var theme = UIFactory.Theme;
            if (theme.boonCard != null) { BuildBoonCardArt(text, theme); return; }
            var glow = UIFactory.Image(transform, "BoonGlow", Teal, null);
            glow.sprite = MainMenuAnimator.Soft;
            glow.raycastTarget = false;
            var gr = glow.rectTransform;
            gr.anchorMin = gr.anchorMax = gr.pivot = new Vector2(0.5f, 0f);
            gr.anchoredPosition = new Vector2(0, 440);
            gr.sizeDelta = new Vector2(820, 260);

            var card = UIFactory.Image(transform, "BoonCard", Plum, null);
            var cr = card.rectTransform;
            cr.anchorMin = cr.anchorMax = cr.pivot = new Vector2(0.5f, 0f);
            cr.anchoredPosition = new Vector2(0, 460);
            cr.sizeDelta = new Vector2(640, 160);
            card.gameObject.AddComponent<PopIn>();
            var inner = UIFactory.Image(card.transform, "Inner", Parchment, null);
            UIFactory.Stretch(inner.rectTransform, 6f);
            var title = UIFactory.Label(inner.transform, "Morgana's boon", 30, Plum);
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0, -32), new Vector2(600, 40));
            var body = UIFactory.Label(inner.transform, text, 26, theme.settingsText);
            Place(body.rectTransform, new Vector2(0.5f, 0f), new Vector2(0, 50), new Vector2(600, 70));
        }

        /// <summary>14 Dec: Tala's boon card picture, with the title and text written on it.</summary>
        private void BuildBoonCardArt(string text, UITheme theme)
        {
            var glow = UIFactory.Image(transform, "BoonGlow", new Color(1f, 0.75f, 0.45f, 0.35f), null);
            glow.sprite = MainMenuAnimator.Soft;
            glow.raycastTarget = false;
            var gr = glow.rectTransform;
            gr.anchorMin = gr.anchorMax = gr.pivot = new Vector2(0.5f, 0f);
            gr.anchoredPosition = new Vector2(0, 430);
            gr.sizeDelta = new Vector2(900, 380);

            var card = UIFactory.Image(transform, "BoonCard", Color.white, theme.boonCard);
            card.type = Image.Type.Simple;
            card.raycastTarget = false;
            var cr = card.rectTransform;
            cr.anchorMin = cr.anchorMax = cr.pivot = new Vector2(0.5f, 0f);
            cr.anchoredPosition = new Vector2(0, 440);
            float w = 680f;
            cr.sizeDelta = new Vector2(w, w * theme.boonCard.rect.height / theme.boonCard.rect.width);
            card.gameObject.AddComponent<PopIn>();

            var title = UIFactory.Label(card.transform, "Morgana's Boon", 40, theme.dialogTextOnParchment);
            Anchor(title.rectTransform, 0.499f, 0.594f, 0.62f, 0.17f);
            var body = UIFactory.Label(card.transform, text, 26, new Color(0.18f, 0.09f, 0.07f, 1f));
            Anchor(body.rectTransform, 0.5f, 0.285f, 0.80f, 0.30f);
            body.resizeTextForBestFit = true; body.resizeTextMinSize = 18; body.resizeTextMaxSize = 26;
        }

        private static void Anchor(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(x - w * 0.5f, y - h * 0.5f);
            rt.anchorMax = new Vector2(x + w * 0.5f, y + h * 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private void ShowChoices()
        {
            for (int i = answers.childCount - 1; i >= 0; i--) Destroy(answers.GetChild(i).gameObject);
            if (sayField != null)
                sayField.gameObject.SetActive(endingIndex < 0 && introIndex < 0 && !answered && !waiting && ScribeBrain.CanAskMore);
            if (endingIndex >= 0)
            {
                if (endingIndex == 1) Answer("Come with me.", EndingNext, false);
                else if (endingIndex == EndingChoiceStep)
                {
                    Answer("Leave the tower.", () => EndingDone(true), false);
                    Answer("Stay with Morgana.", EndingNext, false);
                }
                else if (endingIndex >= EndingLines.Length - 1) Answer("(Leave)", () => EndingDone(false), false);
                else Answer("Continue.", EndingNext, false);
                return;
            }
            if (introIndex >= 0)
            {
                if (introIndex < IntroLines.Length - 1) Answer("Continue.", IntroNext, false);
                else
                {
                    Answer("Teach me.", () => IntroAnswer(true), false);
                    Answer("I'll figure it out myself.", () => IntroAnswer(false), false);
                }
                return;
            }
            foreach (var choice in ScribeBrain.GetChoices())
            {
                var c = choice;
                Answer(c.label, () => Pick(c.id), c.id == ScribeChoiceId.Rude);
            }
        }

        private void Pick(ScribeChoiceId id)
        {
            if (answered) return;
            if (id == ScribeChoiceId.Teach) { StartLessons(); return; }
            string reply = ScribeBrain.Choose(id, out bool ends);
            SetLine(reply);
            if (art) { moodText.text = ArtMood(ScribeBrain.Mood); SetFace(FaceFor(ScribeBrain.Mood, id, ScribeBrain.LastLineId)); }
            else { moodText.text = MoodLabel(ScribeBrain.Mood); moodText.color = MoodColor(ScribeBrain.Mood); }
            if (ends)
            {
                answered = true;
                if (sayField != null) sayField.gameObject.SetActive(false); // 22 Dec
                for (int i = answers.childCount - 1; i >= 0; i--) Destroy(answers.GetChild(i).gameObject);
                Answer("(Leave)", Close, false);
            }
            else ShowChoices();
        }

        private void Answer(string label, System.Action onClick, bool rude)
        {
            if (art) { ArtAnswer(label, onClick, rude); return; }
            var theme = UIFactory.Theme;
            var img = UIFactory.Image(answers, "Answer_" + label, theme.keyButtonSprite != null ? Color.white : Plum, theme.keyButtonSprite);
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var c = b.colors;
            c.highlightedColor = new Color(1f, 0.85f, 0.95f);
            c.pressedColor = new Color(0.8f, 0.72f, 0.8f);
            b.colors = c;
            b.onClick.AddListener(() => onClick());
            var txt = UIFactory.Label(img.transform, label, 26, rude ? new Color(1f, 0.7f, 0.7f) : theme.settingsTextOnDark);
            UIFactory.Stretch(txt.rectTransform, 4f);
            UIFactory.Size(img, 470, 46);
        }

        private void SetLine(string text)
        {
            fullLine = text ?? "";
            typed = 0f;
            lineText.text = "";
            HollowTower.Audio.Sound.Play("SFX_Scribe_PageTurn", 0.6f, 0.05f, 0.2f);
        }

        private void Update()
        {
            // 22 Dec: waiting for the model: animated dots.
            if (waiting)
                lineText.text = "Morgana is writing" + new string('.', 1 + Mathf.FloorToInt(Time.unscaledTime * 3f) % 3);
            // Type the line out.
            if (typed < fullLine.Length)
            {
                typed += Time.unscaledDeltaTime * 55f;
                bool skip = GameInput.Interact.WasPressedThisFrame()
                            || UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.fKey.wasPressedThisFrame;
                if (skip && Time.unscaledTime - openTime > 0.15f) typed = fullLine.Length;
                lineText.text = fullLine.Substring(0, Mathf.Min(fullLine.Length, Mathf.FloorToInt(typed)));
                HollowTower.Audio.Sound.Play("SFX_Scribe_TextBlip", 0.25f, 0.1f, 0.07f);
            }
            if (GameInput.Pause.WasPressedThisFrame())
            {
                if (introIndex >= 0) { SaveSystem.Data.introDone = true; SaveSystem.Save(); }
                else if (endingIndex >= 0) { } // the ending waits for the next talk
                else if (!answered) ScribeBrain.LeaveSilently();
                Close();
            }
        }

        // ---------- 22 Dec: AI mode (MorganaLLM) ----------

        private void BuildSay(Transform parent, int fontSize)
        {
            var bg = UIFactory.Image(parent, "SayToMorgana", new Color(0.12f, 0.04f, 0.08f, 0.85f), null);
            sayField = bg.gameObject.AddComponent<InputField>();
            var text = UIFactory.Label(bg.transform, "", fontSize, new Color(0.98f, 0.92f, 0.84f), TextAnchor.MiddleLeft);
            text.supportRichText = false;
            UIFactory.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(18, 4); text.rectTransform.offsetMax = new Vector2(-18, -4);
            var hint = UIFactory.Label(bg.transform, "Say something to Morgana... (Enter)", fontSize, new Color(0.98f, 0.92f, 0.84f, 0.45f), TextAnchor.MiddleLeft);
            hint.fontStyle = FontStyle.Italic;
            UIFactory.Stretch(hint.rectTransform);
            hint.rectTransform.offsetMin = new Vector2(18, 4); hint.rectTransform.offsetMax = new Vector2(-18, -4);
            sayField.textComponent = text;
            sayField.placeholder = hint;
            sayField.characterLimit = 160;
            sayField.lineType = InputField.LineType.SingleLine;
            sayField.onEndEdit.AddListener(OnSayEnd);
        }

        private void OnSayEnd(string said)
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool enter = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
            if (!enter) return; // clicked away: keep the text
            Send(said);
        }

        private void Send(string said)
        {
            if (waiting || answered || string.IsNullOrWhiteSpace(said) || !ScribeBrain.CanAskMore) return;
            waiting = true;
            sayField.text = "";
            sayField.gameObject.SetActive(false);
            for (int i = answers.childCount - 1; i >= 0; i--) Destroy(answers.GetChild(i).gameObject);
            fullLine = ""; typed = 0f;
            MorganaLLM.Ask(said.Trim(), ScribeBrain.MemorySummary(), OnModel);
        }

        private void OnModel(MorganaLLM.Reply r)
        {
            if (this == null) return; // the dialogue was closed while she was writing
            waiting = false;
            string boonText = null;
            string line;
            if (r != null) { line = r.reply; boonText = ScribeBrain.ApplyModel(r.intent, r.boon); }
            else line = ScribeBrain.ModelFallback();
            SetLine(line);
            if (art) { moodText.text = ArtMood(ScribeBrain.Mood); SetFace(FaceFor(ScribeBrain.Mood, null, ScribeBrain.LastLineId)); }
            else { moodText.text = MoodLabel(ScribeBrain.Mood); moodText.color = MoodColor(ScribeBrain.Mood); }
            if (!string.IsNullOrEmpty(boonText)) BuildBoonCard(boonText);
            ShowChoices();
        }

        private void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            closedFrame = Time.frameCount;
            GameInput.PopMenu();
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (IsOpen) { IsOpen = false; GameInput.PopMenu(); }
        }

        private static string MoodLabel(ScribeMood m) => m switch
        {
            ScribeMood.Stranger => "· stranger",
            ScribeMood.Wary => "· wary",
            ScribeMood.Interested => "· interested",
            ScribeMood.Ally => "· ally",
            ScribeMood.Worried => "· worried",
            _ => "",
        };

        private static Color MoodColor(ScribeMood m) => m switch
        {
            ScribeMood.Ally => new Color(0.2f, 0.5f, 0.4f),
            ScribeMood.Interested => new Color(0.35f, 0.3f, 0.55f),
            ScribeMood.Worried => new Color(0.6f, 0.25f, 0.25f),
            _ => new Color(0.35f, 0.25f, 0.33f),
        };

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
