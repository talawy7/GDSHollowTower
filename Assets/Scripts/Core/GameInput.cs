// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// One shared set of input actions for the whole game, so the settings menu can
// rebind keys even when there is no player in the scene.
//   Gameplay map: move, cast, dodge, E, Q, scroll, F, Tab, 1/2
//   UI map (MenuMap): pause (Esc) — stays on while menus are open
// Rebinds are saved in the settings file (GameSettings.bindingOverrides).
//
// Menus call PushMenu()/PopMenu(): while any menu is open the game is paused
// (Time.timeScale = 0) and gameplay input is switched off.

using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowTower.Core
{
    public static class GameInput
    {
        public struct Rebindable
        {
            public string label;
            public InputAction action;
            public int bindingIndex;
        }

        private static bool initialized;
        private static int menuDepth;
        private static InputActionRebindingExtensions.RebindingOperation rebindOp;

        public static InputActionMap Gameplay { get; private set; }
        public static InputActionMap MenuMap { get; private set; }

        public static InputAction Move, Cast, Dodge, Interact, Workbench, Delivery, ChainReaction, Scroll, Slot1, Slot2;
        public static InputAction Pause;

        public static bool MenuOpen => menuDepth > 0;
        public static bool IsRebinding => rebindOp != null;
        /// <summary>True right after a rebind ended, so the Esc that cancelled it doesn't also close a menu.</summary>
        public static bool RebindJustEnded => Time.frameCount - lastRebindFrame <= 1;
        private static int lastRebindFrame = -10;

        public static readonly List<Rebindable> RebindableList = new List<Rebindable>();

        // Resets static state when entering Play Mode (needed if "domain reload" is turned off).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            rebindOp?.Dispose();
            rebindOp = null;
            Gameplay?.Dispose();
            MenuMap?.Dispose();
            Gameplay = MenuMap = null;
            initialized = false;
            menuDepth = 0;
        }

        public static void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;

            Gameplay = new InputActionMap("Gameplay");
            Move = Gameplay.AddAction("Move", InputActionType.Value);
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            Cast          = Gameplay.AddAction("Cast",          InputActionType.Button, "<Mouse>/leftButton");
            Dodge         = Gameplay.AddAction("Dodge",         InputActionType.Button, "<Keyboard>/space");
            Interact      = Gameplay.AddAction("Interact",      InputActionType.Button, "<Keyboard>/f");
            Workbench     = Gameplay.AddAction("Workbench",     InputActionType.Button, "<Keyboard>/tab");
            Delivery      = Gameplay.AddAction("Delivery",      InputActionType.Button, "<Keyboard>/e");
            ChainReaction = Gameplay.AddAction("ChainReaction", InputActionType.Button, "<Keyboard>/q");
            Scroll        = Gameplay.AddAction("Scroll",        InputActionType.Value,  "<Mouse>/scroll");
            Slot1         = Gameplay.AddAction("Slot1",         InputActionType.Button, "<Keyboard>/1");
            Slot2         = Gameplay.AddAction("Slot2",         InputActionType.Button, "<Keyboard>/2");

            MenuMap = new InputActionMap("UI");
            Pause = MenuMap.AddAction("Pause", InputActionType.Button, "<Keyboard>/escape");

            RebindableList.Clear();
            RebindableList.Add(new Rebindable { label = "Move Up", action = Move, bindingIndex = 1 });
            RebindableList.Add(new Rebindable { label = "Move Down", action = Move, bindingIndex = 2 });
            RebindableList.Add(new Rebindable { label = "Move Left", action = Move, bindingIndex = 3 });
            RebindableList.Add(new Rebindable { label = "Move Right", action = Move, bindingIndex = 4 });
            RebindableList.Add(new Rebindable { label = "Cast (Normal Attack)", action = Cast, bindingIndex = 0 });
            RebindableList.Add(new Rebindable { label = "Dodge", action = Dodge, bindingIndex = 0 });
            RebindableList.Add(new Rebindable { label = "Delivery Style (Hold)", action = Delivery, bindingIndex = 0 });
            RebindableList.Add(new Rebindable { label = "Q Skill (Hold To Choose)", action = ChainReaction, bindingIndex = 0 });
            RebindableList.Add(new Rebindable { label = "Talk / Interact", action = Interact, bindingIndex = 0 });
            RebindableList.Add(new Rebindable { label = "Workbench", action = Workbench, bindingIndex = 0 });

            LoadOverrides();
            MenuMap.Enable();
            Gameplay.Enable();
        }

        // ---------- menus ----------

        /// <summary>A menu opened: pause the game and turn off gameplay input.</summary>
        public static void PushMenu()
        {
            EnsureInitialized();
            menuDepth++;
            Time.timeScale = 0f;
            Gameplay.Disable();
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
        }

        /// <summary>A menu closed: when no menus are left, the game continues.</summary>
        public static void PopMenu()
        {
            EnsureInitialized();
            menuDepth = Mathf.Max(0, menuDepth - 1);
            if (menuDepth == 0)
            {
                Time.timeScale = 1f;
                Gameplay.Enable();
            }
        }

        /// <summary>Clears all menus (used when a new scene loads).</summary>
        public static void ResetMenus()
        {
            EnsureInitialized();
            menuDepth = 0;
            Time.timeScale = 1f;
            Gameplay.Enable();
        }

        // ---------- rebinding ----------

        public static string DisplayName(Rebindable r) => r.action.GetBindingDisplayString(r.bindingIndex);

        /// <summary>Waits for the next key / mouse button and assigns it. Esc cancels.</summary>
        public static void StartRebind(Rebindable r, Action onDone)
        {
            EnsureInitialized();
            CancelRebind();
            bool wasEnabled = r.action.enabled;
            r.action.Disable();

            rebindOp = r.action.PerformInteractiveRebinding(r.bindingIndex)
                .WithControlsExcluding("<Mouse>/position")
                .WithControlsExcluding("<Mouse>/delta")
                .WithControlsExcluding("<Mouse>/scroll")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.1f)
                .OnComplete(op => Finish(r, wasEnabled, onDone, save: true))
                .OnCancel(op => Finish(r, wasEnabled, onDone, save: false))
                .Start();
        }

        private static void Finish(Rebindable r, bool wasEnabled, Action onDone, bool save)
        {
            rebindOp?.Dispose();
            rebindOp = null;
            lastRebindFrame = Time.frameCount;
            if (wasEnabled) r.action.Enable();
            if (save) SaveOverrides();
            onDone?.Invoke();
        }

        public static void CancelRebind()
        {
            rebindOp?.Cancel();
        }

        public static void ResetBindings()
        {
            EnsureInitialized();
            Gameplay.RemoveAllBindingOverrides();
            SaveOverrides();
        }

        private static void SaveOverrides()
        {
            GameSettings.Current.bindingOverrides = Gameplay.SaveBindingOverridesAsJson();
            GameSettings.Save();
        }

        private static void LoadOverrides()
        {
            string json = GameSettings.Current.bindingOverrides;
            if (string.IsNullOrEmpty(json)) return;
            try { Gameplay.LoadBindingOverridesFromJson(json); }
            catch (Exception e) { Debug.LogWarning("[GameInput] Saved key bindings were invalid, using defaults: " + e.Message); }
        }
    }
}
