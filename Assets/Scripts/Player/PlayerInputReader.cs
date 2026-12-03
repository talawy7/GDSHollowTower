// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// Week 2: Claude updated the bindings to the new GDD controls (section 5.1).
// Week 4: Ctrl + wheel is left for camera zoom. The actions now live in
//         GameInput (shared, rebindable in Settings); this script just reads them.
//
// Simple values other player scripts read every frame:
//   WASD move, mouse aim, left click Normal Attack,
//   scroll = switch skill 1/2, hold E + scroll = pick delivery style, tap E = use it,
//   Q = Chain Reaction, Space = dodge, F = talk, Tab = workbench.
// While a menu is open, GameInput switches gameplay input off, so all of these read "nothing".

using HollowTower.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowTower.Player
{
    public class PlayerInputReader : MonoBehaviour
    {
        public Vector2 Move => GameInput.Move.ReadValue<Vector2>();
        public Vector2 MouseScreenPosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;

        public bool CastHeld => GameInput.Cast.IsPressed();
        public bool CastPressed => GameInput.Cast.WasPressedThisFrame();
        public bool DodgePressed => GameInput.Dodge.WasPressedThisFrame();
        public bool InteractPressed => GameInput.Interact.WasPressedThisFrame();
        public bool WorkbenchPressed => GameInput.Workbench.WasPressedThisFrame();
        public bool PausePressed => GameInput.Pause.WasPressedThisFrame();

        /// <summary>The delivery key (E) is being held (picking a delivery style).</summary>
        public bool DeliveryHeld => GameInput.Delivery.IsPressed();
        /// <summary>The delivery key was let go this frame (use the delivery style).</summary>
        public bool DeliveryReleased => GameInput.Delivery.WasReleasedThisFrame();
        public bool ChainReactionPressed => GameInput.ChainReaction.WasPressedThisFrame();
        /// <summary>Q is held (picking Chain Reaction or Fusion Strike with the wheel).</summary>
        public bool ChainReactionHeld => GameInput.ChainReaction.IsPressed();
        public bool ChainReactionReleased => GameInput.ChainReaction.WasReleasedThisFrame();

        /// <summary>+1 / -1 when the wheel scrolls this frame, otherwise 0. Ctrl + wheel is camera zoom, so it reads 0 then.</summary>
        public int Scroll
        {
            get
            {
                if (!GameInput.Scroll.enabled) return 0;
                if (Keyboard.current != null && Keyboard.current.ctrlKey.isPressed) return 0;
                float y = GameInput.Scroll.ReadValue<Vector2>().y;
                return y > 0.01f ? 1 : y < -0.01f ? -1 : 0;
            }
        }

        /// <summary>0 or 1 if the 1 / 2 key was pressed this frame (extra shortcut), otherwise -1.</summary>
        public int SlotPressed => GameInput.Slot1.WasPressedThisFrame() ? 0 : GameInput.Slot2.WasPressedThisFrame() ? 1 : -1;

        private void Awake()
        {
            GameInput.EnsureInitialized();
        }
    }
}
