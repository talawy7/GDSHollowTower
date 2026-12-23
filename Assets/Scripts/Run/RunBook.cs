// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 4 Dec: Tala's book on the lectern (Rostrum_Preset_01 on the star rug) in the Cell. Walk up to it and press F (Interact)
// to climb the tower: starts a new run (same as the old RunStart light, which it replaces).
// The book glows and floats a little; the glow gets stronger when you are close.
// 21 Dec (Tala recorded it herself): opening the book plays SFX_RunBook_Open.

using HollowTower.Core;
using HollowTower.Environment;
using HollowTower.Player;
using UnityEngine;

namespace HollowTower.Run
{
    public class RunBook : MonoBehaviour
    {
        [Tooltip("How close (metres) you must be to use the book.")]
        public float useDistance = 2.5f;
        [Tooltip("The book itself (floats gently). Optional.")]
        public Transform book;
        public Color glowColor = new Color(0.45f, 0.85f, 1f);

        private Transform player;
        private WorldPrompt prompt;
        private Light glow;
        private Vector3 bookStart;
        private bool used;

        private void Start()
        {
            prompt = new WorldPrompt(transform, "RunBookPrompt", "F   Read the Book  -  Climb the Tower");
            // Our own glow just above the top of the book stand.
            float top = transform.position.y + 1.5f;
            bool any = false;
            foreach (var r in GetComponentsInChildren<Renderer>())
            {
                if (r.GetComponentInParent<Canvas>() != null) continue;
                top = any ? Mathf.Max(top, r.bounds.max.y) : r.bounds.max.y;
                any = true;
            }
            var lg = new GameObject("BookGlow");
            lg.transform.SetParent(transform, false);
            lg.transform.position = new Vector3(transform.position.x, top + 0.6f, transform.position.z);
            glow = lg.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 5f;
            glow.shadows = LightShadows.None;
            glow.color = glowColor;
            if (book != null) bookStart = book.localPosition;
        }

        private void Update()
        {
            if (book != null) book.localPosition = bookStart + Vector3.up * (Mathf.Sin(Time.time * 1.5f) * 0.04f);
            if (player == null)
            {
                var p = FindAnyObjectByType<PlayerController>();
                if (p == null) return;
                player = p.transform;
            }
            Vector3 to = player.position - transform.position;
            to.y = 0f;
            bool near = to.magnitude < useDistance;
            glow.intensity = Mathf.Lerp(glow.intensity, near ? 4f : 1.6f + Mathf.Sin(Time.time * 2f) * 0.4f, Time.deltaTime * 4f);
            prompt.Visible = near && !used && !GameInput.MenuOpen;
            if (!near || used || GameInput.MenuOpen || !GameInput.Interact.WasPressedThisFrame()) return;
            if (RunManager.Exists && RunManager.Instance.InRun) return;
            used = true;
            prompt.Visible = false;
            HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_RunBook_Open", 0.9f, 0.03f); // 21 Dec
            RunManager.Instance.StartRun();
        }
    }
}
