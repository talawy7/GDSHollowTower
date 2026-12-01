// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Loading screen between scenes (art: UITheme.loadingBack + loadingBar).
// Use LoadingScreen.Load("Floor1") instead of SceneManager.LoadScene.
// Fades in, loads the scene in the background while the red bar fills, then fades out.
// Shows for at least MinTime so it never just flickers.

using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HollowTower.UI
{
    public class LoadingScreen : MonoBehaviour
    {
        private const float FadeIn = 0.3f, FadeOut = 0.4f, MinTime = 1.0f;

        public static bool Busy { get; private set; }

        private CanvasGroup group;
        private Image bar;

        /// <summary>Loads a scene behind the loading screen.</summary>
        public static void Load(string scene)
        {
            if (Busy) return;
            var canvas = UIFactory.CreateCanvas("LoadingScreen", 1000);
            DontDestroyOnLoad(canvas.gameObject);
            var ls = canvas.gameObject.AddComponent<LoadingScreen>();
            ls.Build();
            ls.StartCoroutine(ls.Run(scene));
        }

        private void Build()
        {
            var theme = UIFactory.Theme;
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = true;

            var back = UIFactory.Image(transform, "Back", Color.white, theme.loadingBack);
            if (theme.loadingBack == null) back.color = new Color(0.04f, 0.01f, 0.02f);
            UIFactory.Stretch(back.rectTransform);
            back.preserveAspect = false;

            if (theme.loadingBar != null)
            {
                bar = UIFactory.Image(transform, "Bar", Color.white, theme.loadingBar);
                bar.type = Image.Type.Filled;
                bar.fillMethod = Image.FillMethod.Horizontal;
                bar.fillOrigin = 0;
                bar.fillAmount = 0f;
                var r = bar.rectTransform;
                // Where the bar sits in the picture (0-1, measured from the bottom-left).
                r.anchorMin = new Vector2(0.2452f, 1f - 0.8937f);
                r.anchorMax = new Vector2(0.7476f, 1f - 0.8332f);
                r.offsetMin = r.offsetMax = Vector2.zero;
            }
        }

        private IEnumerator Run(string scene)
        {
            Busy = true;
            float t0 = Time.unscaledTime;

            for (float t = 0; t < FadeIn; t += Time.unscaledDeltaTime)
            {
                group.alpha = t / FadeIn;
                yield return null;
            }
            group.alpha = 1f;

            var op = SceneManager.LoadSceneAsync(scene);
            if (op == null) { Busy = false; Destroy(gameObject); yield break; }
            op.allowSceneActivation = false;

            float shown = 0f;
            while (true)
            {
                // Unity reports 0.9 when it's ready to switch scenes.
                float real = Mathf.Clamp01(op.progress / 0.9f);
                float timeCap = Mathf.Clamp01((Time.unscaledTime - t0) / MinTime);
                shown = Mathf.MoveTowards(shown, Mathf.Min(real, timeCap), Time.unscaledDeltaTime * 2.5f);
                SetBar(shown);
                if (real >= 1f && shown >= 0.999f) break;
                yield return null;
            }

            op.allowSceneActivation = true;
            while (!op.isDone) { SetBar(1f); yield return null; }
            yield return null; // let the new scene run Start()

            for (float t = 0; t < FadeOut; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / FadeOut;
                SetBar(1f);
                yield return null;
            }
            Busy = false;
            Destroy(gameObject);
        }

        private void SetBar(float v)
        {
            if (bar == null) return;
            bar.fillAmount = v;
            // soft breathing glow
            float glow = 0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 3f);
            bar.color = new Color(1f, 1f, 1f, glow);
        }

        private void OnDestroy()
        {
            if (Busy) Busy = false;
        }
    }
}
