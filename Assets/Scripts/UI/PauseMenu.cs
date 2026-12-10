// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 5 Dec: Claude added sound calls (see Scripts/Audio).
// 27 Nov: Claude added Tala's pause menu art (5 drawn buttons, glow on hover, pop-in)
//         and Restart Run (ends this run and starts a new one).
// 10 Dec: Claude: Esc could stop working in the tutorial. A dialog flag (Scribe / altar / rewards)
//         left on from the scene before blocked the pause menu. Now only a dialog that is really
//         on screen blocks it.
//
// Esc during play opens the pause menu (it creates itself, nothing to place):
//   Resume, Settings, Give Up (back to the Cell, run lost), Main Menu, Quit.
// The run is saved at the start of every floor, so going to the main menu and
// pressing Continue puts you back at the start of this floor.
// Not active in the main menu scene or while the reward screen is open.

using HollowTower.Core;
using HollowTower.Run;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace HollowTower.UI
{
    public class PauseMenu : MonoBehaviour
    {
        private static PauseMenu instance;

        private Canvas canvas;
        private RectTransform buttons;
        private GameObject dialog;

        public static bool IsOpen => instance != null && instance.canvas != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (instance != null) return;
            var go = new GameObject("PauseMenu");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PauseMenu>();
        }

        private void OnEnable() => SceneManager.sceneLoaded += HandleSceneLoaded;
        private void OnDisable() => SceneManager.sceneLoaded -= HandleSceneLoaded;

        private void HandleSceneLoaded(Scene s, LoadSceneMode m)
        {
            if (canvas != null) Destroy(canvas.gameObject);
            canvas = null;
            GameInput.ResetMenus();
        }

        private void Update()
        {
            GameInput.EnsureInitialized();
            if (!GameInput.Pause.WasPressedThisFrame()) return;
            if (GameInput.IsRebinding || GameInput.RebindJustEnded) return;
            if (MainMenu.IsMainMenuScene || SoulAltarScreen.JustClosed || HollowTower.Scribe.ScribeDialogue.JustClosed) return;
            // 10 Dec: only count a dialog that is really there (a flag left over from the last scene must not block Esc).
            if (RewardScreen.IsOpen && FindAnyObjectByType<RewardScreen>() != null) return;
            if (SoulAltarScreen.IsOpen && GameObject.Find("SoulAltarCanvas") != null) return;
            if (HollowTower.Scribe.ScribeDialogue.IsOpen && FindAnyObjectByType<HollowTower.Scribe.ScribeDialogue>() != null) return;

            if (!IsOpen) Open();
            else if (dialog != null) { Destroy(dialog); dialog = null; buttons.gameObject.SetActive(true); }
            else if (SettingsPanel.Current != null) SettingsPanel.Current.Close();
            else Close();
        }

        private void Open()
        {
            HollowTower.Audio.Sound.Play("SFX_Menu_Open");
            var theme = UIFactory.Theme;
            canvas = UIFactory.CreateCanvas("PauseMenuCanvas", 60);
            DontDestroyOnLoad(canvas.gameObject); // destroyed manually on scene change
            UIFactory.Dim(canvas.transform);

            if (theme.pauseFrame != null && theme.pauseButtonAreas != null && theme.pauseButtonAreas.Length >= 5)
            {
                BuildArt(theme);
                GameInput.PushMenu();
                return;
            }

            buttons = UIFactory.Panel(canvas.transform, new Vector2(520, 640));
            UIFactory.VerticalList(buttons, 16f, 40);

            var title = UIFactory.Label(buttons, "Paused", 52, theme.title, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIFactory.Size(title, -1, 80);

            var run = RunManager.Exists ? RunManager.Instance : null;
            bool inRun = run != null && run.InRun;

            UIFactory.Size(UIFactory.Button(buttons, "Resume", Close, 32), -1, 72);
            UIFactory.Size(UIFactory.Button(buttons, "Settings", OpenSettings, 32), -1, 72);
            if (inRun)
                UIFactory.Size(UIFactory.Button(buttons, "Give Up (back to Cell)", AskGiveUp, 28), -1, 72);
            UIFactory.Size(UIFactory.Button(buttons, "Main Menu", AskMainMenu, 32), -1, 72);
            UIFactory.Size(UIFactory.Button(buttons, "Quit Game", AskQuit, 32), -1, 72);

            buttons = (RectTransform)buttons.parent; // hide the whole framed panel when settings open
            GameInput.PushMenu();
        }

        /// <summary>Tala's pause window: the buttons are drawn in the picture; glowing click areas go over them.</summary>
        private void BuildArt(UITheme theme)
        {
            var frame = UIFactory.Image(canvas.transform, "PauseFrame", Color.white, null);
            frame.sprite = theme.pauseFrame;
            frame.type = Image.Type.Simple;
            frame.raycastTarget = true; // clicks on the window don't fall through
            float height = 920f;
            float width = height * theme.pauseFrame.rect.width / theme.pauseFrame.rect.height;
            UIFactory.Center(frame.rectTransform, new Vector2(width, height));
            buttons = frame.rectTransform;
            frame.gameObject.AddComponent<PopIn>();

            bool inRun = RunManager.Exists && RunManager.Instance.InRun;
            System.Action[] actions = { Close, OpenSettings, AskRestart, AskMainMenu, AskQuit };
            for (int i = 0; i < 5; i++)
            {
                var area = theme.pauseButtonAreas[i];
                var glow = UIFactory.Image(frame.transform, "Button" + i, theme.settingsHighlight, null);
                glow.sprite = MainMenuAnimator.Soft;
                var rt = glow.rectTransform;
                rt.anchorMin = new Vector2(area.x - area.width * 0.55f, area.y - area.height * 0.8f);
                rt.anchorMax = new Vector2(area.x + area.width * 0.55f, area.y + area.height * 0.8f);
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                var b = glow.gameObject.AddComponent<Button>();
                b.targetGraphic = glow;
                var c = b.colors;
                c.normalColor = new Color(1, 1, 1, 0f);
                c.highlightedColor = new Color(1, 1, 1, 0.4f);
                c.selectedColor = new Color(1, 1, 1, 0f);
                c.pressedColor = new Color(1, 1, 1, 0.65f);
                c.disabledColor = new Color(1, 1, 1, 0f);
                c.fadeDuration = 0.12f;
                b.colors = c;
                var action = actions[i];
                b.onClick.AddListener(() => action());

                if (i == 2 && !inRun)
                {
                    // Not in a run (Cell / test scene): Restart Run is greyed out.
                    b.interactable = false;
                    var shade = UIFactory.Image(frame.transform, "RestartDisabled", new Color(0.1f, 0.04f, 0.08f, 0.55f), null);
                    shade.raycastTarget = false;
                    shade.rectTransform.anchorMin = new Vector2(area.x - area.width * 0.4f, area.y - area.height * 0.38f);
                    shade.rectTransform.anchorMax = new Vector2(area.x + area.width * 0.4f, area.y + area.height * 0.38f);
                    shade.rectTransform.offsetMin = shade.rectTransform.offsetMax = Vector2.zero;
                }
            }
        }

        private void AskRestart() => Ask("Restart this run?\n<size=24>The current run ends (rewards are lost, Soul Ink is kept) and a new run starts.</size>",
            "Restart", () => { Close(); RunManager.Instance.RestartRun(); });

        private void Close()
        {
            if (canvas == null) return;
            if (SettingsPanel.Current != null) SettingsPanel.Current.Close();
            Destroy(canvas.gameObject);
            canvas = null;
            dialog = null;
            GameInput.PopMenu();
        }

        private void OpenSettings()
        {
            buttons.gameObject.SetActive(false);
            SettingsPanel.Open(canvas.transform, () => { if (buttons != null) buttons.gameObject.SetActive(true); });
        }

        private void Ask(string message, string yes, System.Action onYes)
        {
            buttons.gameObject.SetActive(false);
            dialog = UIFactory.Confirm(canvas.transform, message, yes, "Cancel", onYes,
                () => { dialog = null; if (buttons != null) buttons.gameObject.SetActive(true); });
        }

        private void AskGiveUp() => Ask("Give up this run?\n<size=24>You go back to the Cell. Rewards are lost, Soul Ink is kept.</size>",
            "Give up", () => { Close(); RunManager.Instance.AbandonRun(); });

        private void AskMainMenu()
        {
            bool inRun = RunManager.Exists && RunManager.Instance.InRun;
            string msg = inRun
                ? "Go to the main menu?\n<size=24>Continue will put you back at the start of this floor.</size>"
                : "Go to the main menu?";
            Ask(msg, "Main Menu", () => { Close(); RunManager.Instance.QuitToMainMenu(); });
        }

        private void AskQuit() => Ask("Quit the game?\n<size=24>Your run is saved at the start of each floor.</size>",
            "Quit", () =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });
    }

    /// <summary>Small pop-in when a window opens (works while the game is paused).</summary>
    public class PopIn : MonoBehaviour
    {
        private float start;
        private void OnEnable() => start = Time.unscaledTime;
        private void Update()
        {
            float p = Mathf.Clamp01((Time.unscaledTime - start) / 0.22f);
            float e = 1f - (1f - p) * (1f - p) * (1f - p);
            float s = Mathf.Lerp(0.9f, 1f, e);
            transform.localScale = new Vector3(s, s, 1f);
            if (p >= 1f) enabled = false;
        }
    }
}
