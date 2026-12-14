// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 5 Dec: Claude added sound calls (see Scripts/Audio).
// 14 Dec: Claude: Tala's new death picture (red star) has no "Press SPACE" line drawn in, so the game writes it.
//
// "YOU DIED" screen (art: UITheme.deathScreen — the words are drawn in the picture).
// RunManager calls DeathScreen.Show when the witch dies in a run.
// After a short pause the screen fades in, with a small line: killed by, floor, Soul Ink kept.
// SPACE (or Enter / click) goes back to the Cell through the loading screen.

using System.Collections;
using HollowTower.Core;
using HollowTower.Run;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HollowTower.UI
{
    public class DeathScreen : MonoBehaviour
    {
        private const float Delay = 1.2f, Fade = 1.4f;

        public static bool Showing { get; private set; }

        private CanvasGroup group;
        private bool canLeave, leaving;

        public static void Show(string killer, int floor, int soulInk)
        {
            if (Showing) return;
            HollowTower.Audio.Sound.Play("SFX_DeathScreen");
            HollowTower.Audio.Sound.DuckMusic(0.35f);
            var canvas = UIFactory.CreateCanvas("DeathScreen", 800);
            var ds = canvas.gameObject.AddComponent<DeathScreen>();
            ds.Build(killer, floor, soulInk);
        }

        private void Build(string killer, int floor, int soulInk)
        {
            Showing = true;
            var theme = UIFactory.Theme;
            group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            var back = UIFactory.Image(transform, "Back", Color.white, theme.deathScreen);
            UIFactory.Stretch(back.rectTransform);
            if (theme.deathScreen == null)
            {
                back.color = new Color(0.03f, 0.005f, 0.01f, 0.95f);
                var title = UIFactory.Label(transform, "YOU DIED", 120, new Color(0.7f, 0.1f, 0.1f));
                UIFactory.Center(title.rectTransform, new Vector2(1200, 200), new Vector2(0, 60));
                var hint = UIFactory.Label(transform, "Press SPACE to return to the cell.", 34, new Color(0.75f, 0.68f, 0.66f));
                UIFactory.Center(hint.rectTransform, new Vector2(1200, 60), new Vector2(0, -230));
            }

            else
            {
                // 14 Dec: the new picture only has YOU DIED and the star.
                var hint = UIFactory.Label(transform, "Press SPACE to return to the cell.", 32, new Color(0.78f, 0.68f, 0.64f, 0.95f));
                UIFactory.Center(hint.rectTransform, new Vector2(1200, 60), new Vector2(0, -300));
                hint.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.9f);
            }

            // Small line under the picture's text.
            string by = string.IsNullOrEmpty(killer) ? "" : $"Slain by {killer}   ·   ";
            string where = floor >= 5 ? "the Warden's floor" : $"Floor {floor}";
            var stats = UIFactory.Label(transform, $"{by}{where}   ·   +{soulInk} Soul Ink kept", 26, new Color(0.62f, 0.5f, 0.48f, 0.9f));
            UIFactory.Center(stats.rectTransform, new Vector2(1400, 50), new Vector2(0, -370));

            StartCoroutine(FadeInRoutine());
        }

        private IEnumerator FadeInRoutine()
        {
            // Let the death land for a moment, then freeze the world behind the screen.
            yield return new WaitForSecondsRealtime(Delay);
            GameInput.PushMenu();
            for (float t = 0; t < Fade; t += Time.unscaledDeltaTime)
            {
                float p = t / Fade;
                group.alpha = p * p * (3f - 2f * p);
                yield return null;
            }
            group.alpha = 1f;
            canLeave = true;
        }

        private void Update()
        {
            if (!canLeave || leaving) return;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            bool go = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                   || (mouse != null && mouse.leftButton.wasPressedThisFrame)
                   || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (!go) return;

            leaving = true;
            GameInput.PopMenu();
            if (RunManager.Exists) RunManager.Instance.ReturnToCell();
        }

        private void OnDestroy() => Showing = false;
    }
}
