// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// Week 4: Claude made the start distance come from Settings > Gameplay.
// 3 Dec: three-quarter view (pitch 50, yaw 45) for all scenes, see ProjectPitch / ProjectYaw.
// 3 Dec: CameraZone boxes give a room its own angle; the camera turns smoothly between them.
// 3 Dec: near clip at least 1 m and far clip at most 300 m, so close surfaces don't flicker (better depth precision).
// 3 Dec: the walk-back turn-around was tried and removed (Tala: not needed).
// 3 Dec: turns are eased (SmoothDampAngle) and orbit around her (the follow point is smoothed, not the camera).
// 14 Dec (Tala): adds CameraWallFade (walls and pillars between the camera and her are hidden, shadows stay).
// 14 Dec (Tala: "remove the behind the wall thing"): removed again. It also hid the exit book when it stood
//   between the camera and her. CameraWallFade.cs is kept (unused) in case it is wanted later.
// Week 4: Claude made it find the player automatically if no target is set,
//         and added zoom (Ctrl + mouse wheel / touchpad pinch, Page Up / Page Down).
//
// GDD 2: top-down 2.5D, fixed camera. The camera keeps a fixed angle and
// smoothly follows the witch. Put this on the Main Camera.
// The plain mouse wheel switches skills, so zoom uses Ctrl + wheel.
// 21 Dec (Tala: "more alive, like Hades"): kills and big hits lean the camera in a little (HadesFeel.ZoomOffset).

using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowTower.CameraSystem
{
    public class TopDownCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;

        [Header("Angle")]
        [Tooltip("On: every scene uses the project's camera angle below (ProjectPitch / ProjectYaw), so all levels match.\nOff: use this camera's own Pitch and Yaw.")]
        [SerializeField] private bool useProjectAngle = true;
        /// <summary>3 Dec (Tala): three-quarter view from the side instead of straight from behind.</summary>
        public const float ProjectPitch = 50f, ProjectYaw = 45f;
        [Tooltip("How far the camera tilts down. 90 = straight down.")]
        [Range(30f, 90f)] [SerializeField] private float pitch = 60f;
        [Tooltip("Rotation around the vertical axis. 0 = 'up' on screen is world +Z.")]
        [SerializeField] private float yaw = 0f;

        [Tooltip("About how many seconds a camera turn takes between room angles. Higher = slower, smoother.")]
        [SerializeField] private float turnTime = 0.7f;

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
            if (useProjectAngle) { pitch = ProjectPitch; yaw = ProjectYaw; }
            basePitch = pitch; baseYaw = yaw;
            startDistance = HollowTower.Core.GameSettings.Current.cameraDistance;
            targetDistance = distance = Mathf.Clamp(startDistance, minDistance, maxDistance);
            HollowTower.Core.GameSettings.OnChanged += HandleSettingsChanged;
            // 14 Dec: CameraWallFade removed (Tala). It hid the exit book too.
            // The camera is always 7+ m from her, so a 1 m near plane costs nothing and makes the depth
            // buffer far more precise: surfaces a few millimetres apart stop flickering through each other.
            var cam = GetComponent<Camera>();
            if (cam != null)
            {
                cam.nearClipPlane = Mathf.Max(cam.nearClipPlane, 1f);
                cam.farClipPlane = Mathf.Min(cam.farClipPlane, 300f);
            }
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
        private float basePitch, baseYaw, zoneDistanceScale = 1f;
        private float yawVelocity, pitchVelocity, distVelocity;

        /// <summary>Turns toward the angle of the room (CameraZone) she is in; snaps on the first frame.</summary>
        private void UpdateZoneAngle()
        {
            var zone = CameraZone.Find(target.position);
            float wantPitch = zone != null ? zone.pitch : basePitch;
            float wantYaw = (zone != null ? zone.yaw : baseYaw) ;
            float wantScale = zone != null ? zone.distanceScale : 1f;
            if (!hasBase) { pitch = wantPitch; yaw = wantYaw; zoneDistanceScale = wantScale; return; }
            // Eased turn (slow start, smooth middle, slow stop) instead of a hard catch-up.
            float dt = Mathf.Max(0.0001f, Time.unscaledDeltaTime);
            yaw = Mathf.SmoothDampAngle(yaw, wantYaw, ref yawVelocity, turnTime, Mathf.Infinity, dt);
            pitch = Mathf.SmoothDamp(pitch, wantPitch, ref pitchVelocity, turnTime, Mathf.Infinity, dt);
            zoneDistanceScale = Mathf.SmoothDamp(zoneDistanceScale, wantScale, ref distVelocity, turnTime, Mathf.Infinity, dt);
        }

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
            UpdateZoneAngle();
            ApplyRotation();
            // Smooth the point we look at (follow), then place the camera on its circle around that point.
            // This way a turn orbits around her instead of the camera cutting across the room.
            Vector3 wantFocus = target.position + lookOffset;
            focus = smoothTime <= 0f || !hasBase
                ? wantFocus
                : Vector3.SmoothDamp(focus, wantFocus, ref currentVelocity, smoothTime);
            hasBase = true;
            basePosition = OrbitPosition(focus);
            transform.position = basePosition + HollowTower.Spells.CameraShake.Offset // spell shake (SpellFX)
                                 + transform.forward * HollowTower.Spells.HadesFeel.ZoomOffset; // 21 Dec: zoom punch
        }

        private void ApplyRotation()
        {
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        private Vector3 focus;

        private Vector3 DesiredPosition() => OrbitPosition(target.position + lookOffset);

        private Vector3 OrbitPosition(Vector3 at)
        {
            float d = (distance > 0f ? distance : startDistance) * (zoneDistanceScale > 0f ? zoneDistanceScale : 1f);
            return at - Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward * d;
        }

        private void OnValidate()
        {
            ApplyRotation();
        }
    }
}
