// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Esc during play opens the pause menu (it creates itself, nothing to place):
//   Resume, Settings, Give Up (back to the Cell, run lost), Main Menu, Quit.
// The run is saved at the start of every floor, so going to the main menu and
// pressing Continue puts you back at the start of this floor.
// Not active in the main menu scene or while the reward screen is open.

using HollowTower.Core;
using HollowTower.Run;
using UnityEngine;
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
            if (MainMenu.IsMainMenuScene || RewardScreen.IsOpen) return;

            if (!IsOpen) Open();
            else if (dialog != null) { Destroy(dialog); dialog = null; buttons.gameObject.SetActive(true); }
            else if (SettingsPanel.Current != null) SettingsPanel.Current.Close();
            else Close();
        }

        private void Open()
        {
            var theme = UIFactory.Theme;
            canvas = UIFactory.CreateCanvas("PauseMenuCanvas", 60);
            DontDestroyOnLoad(canvas.gameObject); // destroyed manually on scene change
            UIFactory.Dim(canvas.transform);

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
}
