// AI-assisted: Claude (Anthropic) wrote this script.
// Team changes: (none yet)
// 14 Dec (Tala): the win screens, souls-like style.
//   ShowFelled():  called when the Warden dies. Time slows, a dark band crosses the screen and
//                  "WARDEN FELLED" fades in in gold (with a soft echo that grows and fades), then
//                  the screen goes black, the run is saved as won and you wake up in the Cell.
//                  There, talking to Morgana plays her ending (ScribeDialogue.OpenEnding).
//   ShowEscaped(): called when you choose "Leave the tower." at the end of her talk.
//                  "YOU ESCAPED THE HOLLOW TOWER", then the main menu (any key or click skips).
//                  If you choose to stay with her, this is not shown.

using System.Collections;
using HollowTower.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HollowTower.UI
{
    public class WinScreen : MonoBehaviour
    {
        public static bool Showing { get; private set; }

        private static readonly Color Gold = new Color(0.95f, 0.8f, 0.45f, 1f);
        private static readonly Color Cream = new Color(0.93f, 0.88f, 0.8f, 1f);

        private Image black, band, lineL, lineR;
        private Text title, echo, sub;

        public static void ShowFelled()
        {
            if (Showing) return;
            Make("WARDEN FELLED", "The chains fall silent.", 104).StartCoroutine(FelledRoutine());
        }

        public static void ShowEscaped()
        {
            if (Showing) return;
            Make("YOU ESCAPED THE HOLLOW TOWER", "Behind you, in a book of forgotten names, one word still glows: Free.", 76).StartCoroutine(EscapedRoutine());
        }

        private static WinScreen instance;

        private static WinScreen Make(string titleText, string subText, int size)
        {
            Showing = true;
            var canvas = UIFactory.CreateCanvas("WinScreen", 95);
            DontDestroyOnLoad(canvas.gameObject);
            var w = canvas.gameObject.AddComponent<WinScreen>();
            instance = w;
            var t = canvas.transform;

            w.black = UIFactory.Image(t, "Black", new Color(0f, 0f, 0f, 0f));
            UIFactory.Stretch(w.black.rectTransform);

            w.band = UIFactory.Image(t, "Band", new Color(0f, 0f, 0f, 0f));
            var br = w.band.rectTransform;
            br.anchorMin = new Vector2(0f, 0.5f); br.anchorMax = new Vector2(1f, 0.5f);
            br.sizeDelta = new Vector2(0f, 300f); br.anchoredPosition = Vector2.zero;

            w.lineL = Line(t, -1); w.lineR = Line(t, 1);

            w.echo = Label(t, titleText, size, new Vector2(0f, 20f));
            w.title = Label(t, titleText, size, new Vector2(0f, 20f));
            Soft(w.title);
            w.sub = Label(t, subText, 34, new Vector2(0f, -78f));
            w.sub.fontStyle = FontStyle.Italic;
            Soft(w.sub);
            w.SetAlpha(0f, 0f);
            return w;
        }

        private static Text Label(Transform parent, string text, int size, Vector2 pos)
        {
            var l = UIFactory.Label(parent, text, size, Gold);
            var rt = l.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1800f, size * 1.6f);
            rt.anchoredPosition = pos;
            l.horizontalOverflow = HorizontalWrapMode.Overflow;
            return l;
        }

        private static Image Line(Transform parent, int side)
        {
            var img = UIFactory.Image(parent, "Line", Gold);
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(520f, 2f);
            rt.anchoredPosition = new Vector2(side * 420f, -40f);
            return img;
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

        /// <summary>a = band, title and lines; s = the subtitle.</summary>
        private void SetAlpha(float a, float s)
        {
            band.color = new Color(0f, 0f, 0f, 0.72f * a);
            title.color = new Color(Gold.r, Gold.g, Gold.b, a);
            lineL.color = lineR.color = new Color(Gold.r, Gold.g, Gold.b, 0.6f * a);
            sub.color = new Color(Cream.r, Cream.g, Cream.b, s);
        }

        private void SetBlack(float a) => black.color = new Color(0f, 0f, 0f, a);

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
        }

        private static IEnumerator FelledRoutine()
        {
            var w = instance;
            // Slow motion, then everything stops while the words appear.
            Time.timeScale = 0.3f;
            yield return Wait(0.8f);
            GameInput.PushMenu();

            for (float t = 0f; t < 1.4f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 1.4f);
                w.SetAlpha(k, Mathf.Clamp01((t - 0.6f) / 0.8f));
                w.title.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.08f, 1f, k);
                w.echo.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.25f, k);
                w.echo.color = new Color(Gold.r, Gold.g, Gold.b, 0.35f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            w.SetAlpha(1f, 1f);
            w.echo.color = Color.clear;
            yield return Wait(3f);

            for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime)
            {
                w.SetBlack(t / 1.5f);
                yield return null;
            }
            w.SetBlack(1f);
            w.SetAlpha(0f, 0f);
            yield return Wait(0.4f);

            GameInput.PopMenu();
            Time.timeScale = 1f;
            var rm = HollowTower.Run.RunManager.Instance;
            rm.WinRun();
            rm.ReturnToCell();
            yield return Wait(0.3f);
            Showing = false;
            Destroy(w.gameObject);
        }

        private static IEnumerator EscapedRoutine()
        {
            var w = instance;
            GameInput.PushMenu();
            for (float t = 0f; t < 1.5f; t += Time.unscaledDeltaTime) { w.SetBlack(t / 1.5f); yield return null; }
            w.SetBlack(1f);
            w.band.enabled = false;

            for (float t = 0f; t < 2f; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 2f);
                w.SetAlpha(k, Mathf.Clamp01((t - 0.8f) / 1f));
                w.title.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.06f, 1f, k);
                yield return null;
            }
            w.SetAlpha(1f, 1f);

            // Stay until a key or click (at least 2 s), or 8 s at most.
            for (float t = 0f; t < 8f; t += Time.unscaledDeltaTime)
            {
                bool pressed = (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                               || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
                if (pressed && t > 2f) break;
                yield return null;
            }
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime) { w.SetAlpha(1f - t, 1f - t); yield return null; }

            GameInput.PopMenu();
            Time.timeScale = 1f;
            HollowTower.Run.RunManager.Instance.QuitToMainMenu();
            yield return Wait(0.3f);
            Showing = false;
            Destroy(w.gameObject);
        }
    }
}
