// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 4 Dec: put this on the statue in the Cell where you spend Soul Ink (Tala's AngelShrineHi).
// Walk up to it and press F (Interact) or E: the Soul Altar opens (same screen as Tab).
// A soft teal light breathes on the statue so players notice it.

using HollowTower.Core;
using HollowTower.Player;
using HollowTower.UI;
using UnityEngine;

namespace HollowTower.Environment
{
    public class SoulAltarShrine : MonoBehaviour
    {
        [Tooltip("How close (metres from the edge of the statue) you must be to use it.")]
        public float useDistance = 2.5f;
        [Tooltip("Height of the glow light above the statue's base.")]
        public float lightHeight = 4f;
        public Color glowColor = new Color(0.3f, 0.95f, 0.85f);

        private Transform player;
        private WorldPrompt prompt;
        private Light glow;

        private void Start()
        {
            prompt = new WorldPrompt(transform, "AltarPrompt", "Press F or E to Upgrade");
            var lg = new GameObject("AltarGlow");
            lg.transform.SetParent(transform, false);
            lg.transform.localPosition = new Vector3(0f, lightHeight, 0f);
            glow = lg.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = glowColor;
            glow.range = 9f;
            glow.intensity = 1.5f;
            glow.shadows = LightShadows.None;
        }

        private void Update()
        {
            if (player == null)
            {
                var p = FindAnyObjectByType<PlayerController>();
                if (p == null) return;
                player = p.transform;
            }
            float d = WorldPrompt.DistanceToBounds(transform, player.position, out _);
            bool near = d < useDistance;
            if (glow != null)
            {
                float target = near ? 3.5f : 1.3f + Mathf.Sin(Time.time * 1.6f) * 0.4f;
                glow.intensity = Mathf.Lerp(glow.intensity, target, Time.deltaTime * 4f);
            }
            prompt.Visible = near && !GameInput.MenuOpen;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            bool pressed = GameInput.Interact.WasPressedThisFrame() || (kb != null && kb.eKey.wasPressedThisFrame);
            if (near && !GameInput.MenuOpen && pressed)
                SoulAltarScreen.OpenFromShrine();
        }
    }
}
