// AI-assisted: Claude (Anthropic) wrote this script.
// Team changes: (none yet)
// 14 Dec (Tala: "walls block the camera, fix it without changing the level design"):
//   Every frame, any mesh between the camera and the witch (walls, pillars, ledges) is hidden but keeps
//   casting its shadow, and comes back a moment after it stops being in the way. Colliders are not touched, so
//   the level plays exactly the same. The floor, low things (below her shoulders), enemies and very big merged
//   meshes are never hidden. TopDownCamera adds this to the Main Camera on its own.
//   Not used in the Cell (Tala).

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowTower.CameraSystem
{
    [DefaultExecutionOrder(200)] // after the camera has moved
    public class CameraWallFade : MonoBehaviour
    {
        [Tooltip("How wide the see-through tube from the camera to her is.")]
        public float radius = 0.6f;
        [Tooltip("Seconds a wall stays hidden after it stops blocking (stops flicker).")]
        public float holdTime = 0.25f;
        [Tooltip("Meshes bigger than this (merged walls, whole rooms) are never hidden.")]
        public float maxSize = 30f;

        private Transform target;
        private readonly Dictionary<Renderer, (ShadowCastingMode mode, float until)> hidden = new Dictionary<Renderer, (ShadowCastingMode, float)>();
        private readonly List<Renderer> toShow = new List<Renderer>();

        public void SetTarget(Transform t) => target = t;

        private bool inCell;

        private void Start()
        {
            // 14 Dec (Tala): not in the Cell, its walls stay as they are.
            inCell = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Cell";
        }

        private void LateUpdate()
        {
            if (inCell) return;
            if (target == null)
            {
                var p = FindAnyObjectByType<HollowTower.Player.PlayerController>();
                if (p != null) target = p.transform;
            }
            float now = Time.unscaledTime;

            if (target != null)
            {
                Vector3 from = transform.position;
                Vector3 to = target.position + Vector3.up * 1.2f;
                Vector3 dir = to - from;
                float dist = dir.magnitude - 0.8f;
                if (dist > 0.1f)
                {
                    // Every visible mesh whose box the line to her passes through (decorations often have no
                    // collider, so meshes are checked, not colliders).
                    if (now >= nextRefresh) Refresh(now);
                    var ray = new Ray(from, dir / dir.magnitude);
                    float minY = target.position.y + 1.4f;
                    foreach (var r in all)
                    {
                        if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                        var b = r.bounds;
                        if (b.max.y < minY) continue;                                              // low: doesn't block
                        if (b.size.x > maxSize || b.size.z > maxSize) continue;                    // whole-room mesh
                        b.Expand(radius * 2f);
                        if (!b.IntersectRay(ray, out float d) || d > dist) continue;
                        if (r.transform.IsChildOf(target)) continue;
                        if (hidden.TryGetValue(r, out var h)) hidden[r] = (h.mode, now + holdTime);
                        else
                        {
                            hidden[r] = (r.shadowCastingMode, now + holdTime);
                            r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                        }
                    }
                }
            }

            // Bring back what isn't in the way any more.
            toShow.Clear();
            foreach (var kv in hidden) if (kv.Key == null || kv.Value.until < now) toShow.Add(kv.Key);
            foreach (var r in toShow)
            {
                if (r != null) r.shadowCastingMode = hidden[r].mode;
                hidden.Remove(r);
            }
        }

        private readonly List<MeshRenderer> all = new List<MeshRenderer>();
        private float nextRefresh;

        /// <summary>The scene's meshes (not enemies or the witch), refreshed every few seconds.</summary>
        private void Refresh(float now)
        {
            nextRefresh = now + 3f;
            all.Clear();
            foreach (var r in FindObjectsByType<MeshRenderer>())
                if (r.GetComponentInParent<HollowTower.Core.Health>() == null && r.shadowCastingMode != ShadowCastingMode.ShadowsOnly)
                    all.Add(r);
            foreach (var kv in hidden) if (kv.Key is MeshRenderer m && m != null && !all.Contains(m)) all.Add(m);
        }

        private void OnDisable()
        {
            foreach (var kv in hidden) if (kv.Key != null) kv.Key.shadowCastingMode = kv.Value.mode;
            hidden.Clear();
        }
    }
}
