// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 27 Nov: Claude added Tala's menu art (title + buttons drawn in the picture) with animation.
// 14 Dec: Claude: the New Game question uses Tala's new dark yes/no box (UIFactory.Confirm, dark).
//
// Title screen (scene Assets/LevelScenes/MainMenu, first in Build Settings).
//   Continue  - goes back to your saved run (start of the floor you were on),
//               or to the Cell if you weren't in a run. Greyed out with no save.
//   New Game  - erases the save (asks first) and starts in the Cell.
//   Settings  - audio, video, gameplay, controls.
//   Quit
// Put this on any object in the menu scene; it builds the UI itself.
// Background: UITheme.menuBackground (empty = plain dark color).

using HollowTower.Core;
using HollowTower.Run;
using UnityEngine;
using UnityEngine.UI;

namespace HollowTower.UI
{
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private string gameTitle = "The Hollow Tower";
        [SerializeField] private string subtitle = "Escape. Die. Remember. Try again.";

        private Canvas canvas;
        private RectTransform buttons;

        public static bool IsMainMenuScene => FindAnyObjectByType<MainMenu>() != null;

        private void Start()
        {
            GameInput.ResetMenus();
            Time.timeScale = 1f;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            if (Camera.main == null)
            {
                var cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
            }
            Build();
        }

        private void Build()
        {
            var theme = UIFactory.Theme;
            canvas = UIFactory.CreateCanvas("MainMenuCanvas", 10);
            if (theme.menuBackground != null && theme.menuArtHasTitleAndButtons && theme.menuButtonAreas.Length >= 4)
            {
                BuildFromArt(theme);
                return;
            }

            var bg = UIFactory.Image(canvas.transform, "Background", theme.background);
            UIFactory.Stretch(bg.rectTransform);
            if (theme.menuBackground != null)
            {
                bg.sprite = theme.menuBackground;
                bg.type = Image.Type.Simple;
                bg.color = Color.white;
                bg.preserveAspect = false;
            }

            var title = UIFactory.Label(canvas.transform, gameTitle, 96, theme.title, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Center(title.rectTransform, new Vector2(1600, 140), new Vector2(0, 330));
            var sub = UIFactory.Label(canvas.transform, subtitle, 30, theme.textDim, TextAnchor.MiddleCenter, FontStyle.Italic);
            UIFactory.Center(sub.rectTransform, new Vector2(1600, 50), new Vector2(0, 245));

            buttons = UIFactory.Rect(canvas.transform, "Buttons");
            UIFactory.Center(buttons, new Vector2(460, 420), new Vector2(0, -60));
            UIFactory.VerticalList(buttons, 18f);

            var save = SaveSystem.HasSave ? SaveSystem.Data : null;
            var cont = UIFactory.Button(buttons, ContinueLabel(save), Continue, 34);
            UIFactory.Size(cont, -1, 80);
            cont.interactable = save != null;

            UIFactory.Size(UIFactory.Button(buttons, "New Game", NewGame, 34), -1, 80);
            UIFactory.Size(UIFactory.Button(buttons, "Settings", OpenSettings, 34), -1, 80);
            UIFactory.Size(UIFactory.Button(buttons, "Quit", Quit, 34), -1, 80);

            if (save != null)
            {
                string stats = $"Soul Ink {save.soulInk}    Runs {save.totalRuns}    Escapes {save.wins}    Deaths {save.deaths}";
                if (!string.IsNullOrEmpty(save.lastPlayed)) stats += $"\nLast played {save.lastPlayed}";
                var info = UIFactory.Label(canvas.transform, stats, 24, theme.textDim);
                UIFactory.Center(info.rectTransform, new Vector2(1200, 80), new Vector2(0, -400));
            }

            var version = UIFactory.Label(canvas.transform, "v" + Application.version, 20, theme.textDim, TextAnchor.LowerRight);
            version.rectTransform.anchorMin = version.rectTransform.anchorMax = version.rectTransform.pivot = new Vector2(1, 0);
            version.rectTransform.sizeDelta = new Vector2(300, 40);
            version.rectTransform.anchoredPosition = new Vector2(-20, 15);
        }

        /// <summary>Menu picture with the title and buttons already drawn in: clickable glows go over the drawn buttons.</summary>
        private void BuildFromArt(UITheme theme)
        {
            var mover = UIFactory.Rect(canvas.transform, "Mover");
            UIFactory.Stretch(mover);

            var art = UIFactory.Image(mover, "MenuArt", Color.white, null);
            art.sprite = theme.menuBackground;
            art.type = Image.Type.Simple;
            art.raycastTarget = false;
            if (theme.menuArtMaterial != null) art.material = new Material(theme.menuArtMaterial); // moving clouds
            var fitter = art.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = theme.menuBackground.rect.width / theme.menuBackground.rect.height;

            var overlay = UIFactory.Rect(canvas.transform, "Overlay");
            UIFactory.Stretch(overlay);

            var animator = canvas.gameObject.AddComponent<MainMenuAnimator>();
            animator.Setup(mover, art.rectTransform, overlay);

            var save = SaveSystem.HasSave ? SaveSystem.Data : null;
            System.Action[] actions = { Continue, NewGame, OpenSettings, Quit };
            buttons = UIFactory.Rect(art.transform, "Buttons");
            UIFactory.Stretch(buttons);
            for (int i = 0; i < 4; i++)
            {
                var area = theme.menuButtonAreas[i];
                var glow = UIFactory.Image(buttons, "MenuButton" + i, theme.menuGlow, null);
                glow.sprite = MainMenuAnimator.Soft;
                var rt = glow.rectTransform;
                rt.anchorMin = new Vector2(area.x - area.width * 0.55f, area.y - area.height * 0.75f);
                rt.anchorMax = new Vector2(area.x + area.width * 0.55f, area.y + area.height * 0.75f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;

                var b = glow.gameObject.AddComponent<Button>();
                b.targetGraphic = glow;
                var c = b.colors;
                c.normalColor = new Color(1, 1, 1, 0f);
                c.highlightedColor = new Color(1, 1, 1, 0.38f);
                c.selectedColor = new Color(1, 1, 1, 0f);
                c.pressedColor = new Color(1, 1, 1, 0.65f);
                c.disabledColor = new Color(1, 1, 1, 0f);
                c.fadeDuration = 0.18f;
                b.colors = c;
                var action = actions[i];
                b.onClick.AddListener(() => action());

                if (i == 0 && save == null)
                {
                    // No save yet: Continue is greyed out.
                    b.interactable = false;
                    var shade = UIFactory.Image(buttons, "ContinueDisabled", new Color(0.05f, 0.03f, 0.08f, 0.6f), null);
                    shade.raycastTarget = false;
                    shade.rectTransform.anchorMin = new Vector2(area.x - area.width * 0.42f, area.y - area.height * 0.42f);
                    shade.rectTransform.anchorMax = new Vector2(area.x + area.width * 0.42f, area.y + area.height * 0.42f);
                    shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
                }
                else if (i == 0)
                {
                    // Small note next to Continue: where the saved run is.
                    string where = WhereLabel(save);
                    if (where != null)
                    {
                        var note = UIFactory.Label(buttons, where, 26, theme.title, TextAnchor.MiddleLeft, FontStyle.Italic);
                        note.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
                        note.rectTransform.anchorMin = new Vector2(area.x + area.width * 0.62f, area.y - area.height * 0.5f);
                        note.rectTransform.anchorMax = new Vector2(area.x + area.width * 1.5f, area.y + area.height * 0.5f);
                        note.rectTransform.offsetMin = note.rectTransform.offsetMax = Vector2.zero;
                    }
                }
            }

            if (save != null)
            {
                string stats = $"Soul Ink {save.soulInk}   ·   Runs {save.totalRuns}   ·   Escapes {save.wins}   ·   Deaths {save.deaths}";
                var info = UIFactory.Label(canvas.transform, stats, 22, theme.text, TextAnchor.LowerLeft);
                info.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.9f);
                info.rectTransform.anchorMin = info.rectTransform.anchorMax = info.rectTransform.pivot = Vector2.zero;
                info.rectTransform.sizeDelta = new Vector2(900, 40);
                info.rectTransform.anchoredPosition = new Vector2(30, 20);
            }
        }

        private static string WhereLabel(SaveData save)
        {
            var a = save.activeRun;
            if (a == null || !a.inRun || a.order.Count == 0) return null;
            return a.floorIndex >= a.order.Count ? "Boss" : $"Floor {a.floorIndex + 1}";
        }

        private static string ContinueLabel(SaveData save)
        {
            if (save == null) return "Continue";
            var a = save.activeRun;
            if (a != null && a.inRun && a.order.Count > 0)
                return a.floorIndex >= a.order.Count ? "Continue  (Boss)" : $"Continue  (Floor {a.floorIndex + 1})";
            return "Continue";
        }

        private void Continue()
        {
            if (!SaveSystem.HasSave) return;
            var a = SaveSystem.Data.activeRun;
            if (a != null && a.inRun) RunManager.Instance.ContinueRun();
            else RunManager.Instance.GoToCell();
        }

        private void NewGame()
        {
            if (SaveSystem.HasSave)
            {
                UIFactory.Confirm(canvas.transform,
                    "Start a new game?\n<size=24>Your saved progress (Soul Ink, unlocks, current run) will be erased. Settings are kept.</size>",
                    "Erase & Start", "Cancel", StartNew, null, dark: true);
            }
            else StartNew();
        }

        private static void StartNew()
        {
            SaveSystem.NewGame();
            RunManager.Instance.GoToCell();
        }

        private void OpenSettings()
        {
            buttons.gameObject.SetActive(false);
            SettingsPanel.Open(canvas.transform, () => { if (buttons != null) buttons.gameObject.SetActive(true); });
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Update()
        {
            // Esc closes the settings window.
            if (GameInput.Pause.WasPressedThisFrame() && !GameInput.IsRebinding && !GameInput.RebindJustEnded
                && SettingsPanel.Current != null)
                SettingsPanel.Current.Close();
        }
    }
}
