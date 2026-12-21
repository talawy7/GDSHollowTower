// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 21 Dec (Tala: "I want to add a mouse cursor", with her cursor sheet): the game's mouse cursor. It adds itself
// (nothing to place) and keeps working across scenes.
//   Default  gold arrow             everywhere (menus and combat)
//   Hover    arrow with a gold glow  over a button / slider / toggle you can use
//   Click    arrow with sparks       while the left mouse button is held
// Loading (hourglass) is in Resources/UI/Cursors too, ready to use with GameCursor.Show(GameCursor.Kind.Loading).
// Tala: no Unavailable, Move or Aim cursor.
// The images are cut from Tala's sheet; CursorImport (Editor) imports them as cursor textures.

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HollowTower.UI
{
    public class GameCursor : MonoBehaviour
    {
        public enum Kind { Default, Hover, Click, Loading }

        private static GameCursor instance;
        private readonly Dictionary<Kind, Texture2D> tex = new Dictionary<Kind, Texture2D>();
        private static readonly Dictionary<Kind, Vector2> Hotspot = new Dictionary<Kind, Vector2>
        {
            { Kind.Default, new Vector2(1, 1) }, { Kind.Hover, new Vector2(3, 4) }, { Kind.Click, new Vector2(1, 8) },
            { Kind.Loading, new Vector2(32, 32) },
        };

        private Kind shown = (Kind)(-1);
        private Kind? forced;
        private readonly List<RaycastResult> hits = new List<RaycastResult>();
        private PointerEventData ped;
        private EventSystem pedSystem;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("Game Cursor");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<GameCursor>();
        }

        /// <summary>Show one cursor no matter what (e.g. Loading). Pass null to go back to the automatic one.</summary>
        public static void Show(Kind? kind) { if (instance != null) instance.forced = kind; }

        private void Awake()
        {
            foreach (Kind k in System.Enum.GetValues(typeof(Kind)))
            {
                var t = Resources.Load<Texture2D>("UI/Cursors/Cursor_" + k);
                if (t != null) tex[k] = t;
            }
        }

        private void Update()
        {
            Kind want = forced ?? Pick();
            if (want == shown) return;
            if (!tex.TryGetValue(want, out var t)) { if (!tex.TryGetValue(Kind.Default, out t)) return; want = Kind.Default; }
            Cursor.SetCursor(t, Hotspot[want], CursorMode.Auto);
            shown = want;
        }

        private Kind Pick()
        {
            bool pressed = Mouse.current != null && Mouse.current.leftButton.isPressed;
            if (OverUsableUI()) return pressed ? Kind.Click : Kind.Hover;
            return pressed ? Kind.Click : Kind.Default;
        }

        /// <summary>True when the mouse is over a button, slider, toggle... that can be used.</summary>
        private bool OverUsableUI()
        {
            var es = EventSystem.current;
            if (es == null || Mouse.current == null) return false;
            if (ped == null || pedSystem != es) { ped = new PointerEventData(es); pedSystem = es; }
            ped.position = Mouse.current.position.ReadValue();
            hits.Clear();
            es.RaycastAll(ped, hits);
            foreach (var h in hits)
            {
                if (h.gameObject == null) continue;
                var sel = h.gameObject.GetComponentInParent<Selectable>();
                if (sel != null) return sel.IsInteractable();
            }
            return false;
        }
    }
}
