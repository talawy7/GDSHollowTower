// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// Week 4: Claude made the start distance come from Settings > Gameplay.
// Week 4: Claude made it find the player automatically if no target is set,
//         and added zoom (Ctrl + mouse wheel / touchpad pinch, Page Up / Page Down).
//
// GDD 2: top-down 2.5D, fixed camera. The camera keeps a fixed angle and
// smoothly follows the witch. Put this on the Main Camera.
// The plain mouse wheel switches skills, so zoom uses Ctrl + wheel.

using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowTower.CameraSystem
{
    public class TopDownCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;

        [Header("Angle")]
        [Tooltip("How far the camera tilts down. 90 = straight down.")]
        [Range(30f, 90f)] [SerializeField] private float pitch = 60f;
        [Tooltip("Rotation around the vertical axis. 0 = 'up' on screen is world +Z.")]
        [SerializeField] private float yaw = 0f;

        [Header("Zoom (Ctrl + wheel / touchpad pinch, Page Up / Page Down)")]
        [Tooltip("Distance from the witch when a scene starts. Smaller = closer.")]
        [SerializeField] private float startDistance = 12f;
        [SerializeField] private float minDistance = 7f;
        [SerializeField] private float maxDistance = 20f;
        [Tooltip("How much one wheel notch / key press zooms.")]
        [SerializeField] private float zoomStep = 1.5f;
        [Tooltip("Lower = smoother zoom.")]
        [SerializeField] private float zoomSpeed = 10f;

        [Header("Follow")]
        [Tooltip("Lower = floatier. 0 = snap.")]
        [SerializeField] private float smoothTime = 0.12f;
        [Tooltip("Small offset so the camera looks slightly ahead of her feet.")]
        [SerializeField] private Vector3 lookOffset = new Vector3(0f, 1f, 0f);

        private Vector3 currentVelocity;
        private float distance;       // current (smoothed) distance
        private float targetDistance; // where the zoom is heading

        public void SetTarget(Transform t) => target = t;

        /// <summary>True while Ctrl is held: the wheel zooms instead of switching skills.</summary>
        public static bool ZoomModifierHeld => Keyboard.current != null && Keyboard.current.ctrlKey.isPressed;

        private void Awake()
        {
            startDistance = HollowTower.Core.GameSettings.Current.cameraDistance;
            targetDistance = distance = Mathf.Clamp(startDistance, minDistance, maxDistance);
            HollowTower.Core.GameSettings.OnChanged += HandleSettingsChanged;
        }

        private void OnDestroy() => HollowTower.Core.GameSettings.OnChanged -= HandleSettingsChanged;

        private void HandleSettingsChanged()
        {
            targetDistance = Mathf.Clamp(HollowTower.Core.GameSettings.Current.cameraDistance, minDistance, maxDistance);
        }

        private void Start()
        {
            if (target != null) transform.position = DesiredPosition();
            ApplyRotation();
        }

        private void Update()
        {
            ReadZoomInput();
            distance = Mathf.Lerp(distance, targetDistance, 1f - Mathf.Exp(-zoomSpeed * Time.unscaledDeltaTime));
        }

        private void ReadZoomInput()
        {
            float steps = 0f;

            var mouse = Mouse.current;
            if (mouse != null && ZoomModifierHeld)
            {
                float y = mouse.scroll.ReadValue().y;
                if (y > 0.01f) steps -= 1f;      // wheel up = zoom in
                else if (y < -0.01f) steps += 1f;
            }

            var kb = Keyboard.current;
            if (kb != null)
            {
                // Page Up / Page Down work on every keyboard layout (Turkish too); +/- are extra.
                if (kb.pageUpKey.wasPressedThisFrame || kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame) steps -= 1f;
                if (kb.pageDownKey.wasPressedThisFrame || kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) steps += 1f;
            }

            if (steps != 0f) targetDistance = Mathf.Clamp(targetDistance + steps * zoomStep, minDistance, maxDistance);
        }

        private Vector3 basePosition;
        private bool hasBase;

        private void LateUpdate()
        {
            if (target == null)
            {
                // Floor scenes don't need the target set by hand: follow the player.
                var player = FindAnyObjectByType<HollowTower.Player.PlayerController>();
                if (player == null) return;
                target = player.transform;
                transform.position = DesiredPosition();
            }
            ApplyRotation();
            basePosition = smoothTime <= 0f || !hasBase
                ? DesiredPosition()
                : Vector3.SmoothDamp(basePosition, DesiredPosition(), ref currentVelocity, smoothTime);
            hasBase = true;
            transform.position = basePosition + HollowTower.Spells.CameraShake.Offset; // spell shake (SpellFX)
        }

        private void ApplyRotation()
        {
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        private Vector3 DesiredPosition()
        {
            Vector3 focus = target.position + lookOffset;
            float d = distance > 0f ? distance : startDistance;
            return focus - Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward * d;
        }

        private void OnValidate()
        {
            ApplyRotation();
        }
    }
}
