// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: floors that float over an abyss. If the player walks off an open edge and falls,
// she reappears at the last place she stood on solid ground (no damage), with a small flash.
// Added by Hollow Tower > Floor 3: Monsters, Fog And Abyss (on the "Abyss (outside the map)" object).

using HollowTower.Player;
using HollowTower.Spells;
using UnityEngine;

namespace HollowTower.Run
{
    public class AbyssFallCatcher : MonoBehaviour
    {
        [Tooltip("How far below the last safe spot counts as fallen.")]
        public float fallDistance = 6f;

        private CharacterController body;
        private Vector3 lastSafe;
        private bool hasSafe;
        private float nextSave;

        private void Update()
        {
            if (body == null)
            {
                var p = FindAnyObjectByType<PlayerController>();
                if (p == null) return;
                body = p.GetComponent<CharacterController>();
                if (body == null) return;
                lastSafe = body.transform.position; hasSafe = true;
            }
            Vector3 pos = body.transform.position;
            if (body.isGrounded && Time.time >= nextSave)
            {
                // only remember spots with floor under the whole body (not the very edge)
                if (Physics.Raycast(pos + Vector3.up * 0.5f, Vector3.down, 2f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                {
                    lastSafe = pos; hasSafe = true;
                }
                nextSave = Time.time + 0.3f;
            }
            if (hasSafe && pos.y < lastSafe.y - fallDistance)
            {
                body.enabled = false;
                body.transform.position = lastSafe + Vector3.up * 0.2f;
                body.enabled = true;
                SpellFX.Flash(lastSafe, new Color(0.6f, 0.3f, 1f), 5f, 5f, 0.4f);
            }
        }
    }
}
