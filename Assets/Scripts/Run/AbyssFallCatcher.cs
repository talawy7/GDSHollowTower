// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: floors that float over an abyss. If the player walks off an open edge and falls,
// she reappears at the last place she stood on solid ground (no damage), with a small flash.
// Added by Hollow Tower > Floor 3: Monsters, Fog And Abyss (on the "Abyss (outside the map)" object).
// 14 Dec (Tala: "make the holes real falls, enemies should not fall"): it is now added on its own to every scene
//   with the player (not the Cell), and a fall costs 15% of max health (never the last 1 HP). Enemies can't fall:
//   they walk on the NavMesh, which has no holes in it, and pushes move them with agent.Move (stays on the mesh).

using HollowTower.Core;
using HollowTower.Player;
using HollowTower.Spells;
using UnityEngine;

namespace HollowTower.Run
{
    public class AbyssFallCatcher : MonoBehaviour
    {
        [Tooltip("How far below the last safe spot counts as fallen.")]
        public float fallDistance = 6f;
        [Tooltip("Part of max health lost when you fall (0.15 = 15%). A fall never kills.")]
        [Range(0f, 1f)] public float damage = 0.15f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => Ensure();
            Ensure();
        }

        /// <summary>Every level with the witch gets one (the Cell has no holes).</summary>
        private static void Ensure()
        {
            if (FindAnyObjectByType<AbyssFallCatcher>() != null) return;
            if (FindAnyObjectByType<PlayerController>() == null) return;
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Cell") return;
            new GameObject("Fall Catcher").AddComponent<AbyssFallCatcher>();
        }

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
                var hp = body.GetComponent<Health>();
                if (hp != null && !hp.IsDead && damage > 0f)
                {
                    float amount = Mathf.Min(hp.Max * damage, hp.Current - 1f); // a fall never kills
                    if (amount > 0f) hp.TakeDamage(amount, null);
                }
            }
        }
    }
}
