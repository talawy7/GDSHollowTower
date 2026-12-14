// AI-assisted: Claude (Anthropic) wrote this script.
// Team changes: (none yet)
// 14 Dec (Tala: "don't let the player fall through any railing"):
//   Many railing models (Railing..., Rail Part..., Baluster..., fences) have no collider, so the witch could walk
//   straight through them and fall. When a level with the player loads, every railing piece gets an invisible
//   wall that only stops the player:
//     - a box turned along the railing (from the model's own bounds), at least 1.8 m tall so she can't step over
//     - marked PlayerOnlyWall, so spells and enemy bolts still fly over railings, and enemies (NavMesh) don't care
//   Railings are found by name, the same way PlayerOnlyWall.ShotsPassThrough finds them.
//   Nothing is added to the scene files: the walls are made when the level starts.

using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowTower.Run
{
    public static class RailingGuard
    {
        private const float MinHeight = 1.8f;    // taller than any step the player can climb
        private const float MinThickness = 0.35f;
        private const float MaxThickness = 1.6f; // wider than this is not a straight railing piece: skipped

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            SceneManager.sceneLoaded += (s, m) => Guard(s);
            Guard(SceneManager.GetActiveScene());
        }

        public static bool IsRailing(string name)
        {
            string n = name.ToLowerInvariant();
            return n.Contains("railing") || n.StartsWith("rail part") || n.Contains("balust") || n.Contains("banister")
                || n.Contains("fence");
        }

        private static void Guard(Scene scene)
        {
            if (!scene.IsValid() || scene.name == "MainMenu") return;
            if (Object.FindAnyObjectByType<HollowTower.Player.PlayerController>() == null) return;

            Transform holder = null;
            foreach (var mf in Object.FindObjectsByType<MeshFilter>())
            {
                if (mf.gameObject.scene != scene || mf.sharedMesh == null) continue;
                var r = mf.GetComponent<MeshRenderer>();
                if (r == null || !r.enabled) continue;
                if (!NamedRailing(mf.transform)) continue;
                if (holder == null)
                {
                    var go = new GameObject("Railing Guards (player only)");
                    SceneManager.MoveGameObjectToScene(go, scene);
                    holder = go.transform;
                }
                AddWall(mf, holder);
            }
        }

        // The piece itself or one of its 3 parents is called Railing / Rail Part / Baluster / Fence.
        private static bool NamedRailing(Transform t)
        {
            for (int i = 0; i < 4 && t != null; i++, t = t.parent)
                if (IsRailing(t.name)) return true;
            return false;
        }

        private static void AddWall(MeshFilter mf, Transform holder)
        {
            var b = mf.sharedMesh.bounds;
            var tr = mf.transform;
            // The model's 3 box edges in the world (works for turned, scaled and mirrored pieces).
            Vector3[] axes =
            {
                tr.TransformVector(new Vector3(b.size.x, 0f, 0f)),
                tr.TransformVector(new Vector3(0f, b.size.y, 0f)),
                tr.TransformVector(new Vector3(0f, 0f, b.size.z)),
            };
            int up = 0;
            for (int i = 1; i < 3; i++)
                if (Mathf.Abs(axes[i].normalized.y) > Mathf.Abs(axes[up].normalized.y)) up = i;
            Vector3 h1 = Flat(axes[(up + 1) % 3]), h2 = Flat(axes[(up + 2) % 3]);
            Vector3 along = h1.magnitude >= h2.magnitude ? h1 : h2;
            float length = along.magnitude, thick = Mathf.Min(h1.magnitude, h2.magnitude);
            if (length < 0.15f || thick > MaxThickness) return; // a dot, or not a straight railing

            var bounds = mf.GetComponent<MeshRenderer>().bounds;
            float height = Mathf.Max(bounds.size.y, MinHeight);
            Vector3 center = bounds.center;
            center.y = bounds.min.y + height * 0.5f;

            var wall = new GameObject("RailingGuard");
            wall.transform.SetParent(holder, false);
            wall.transform.SetPositionAndRotation(center, Quaternion.LookRotation(along.normalized, Vector3.up));
            var box = wall.AddComponent<BoxCollider>();
            box.size = new Vector3(Mathf.Max(thick, MinThickness), height, length);
            wall.AddComponent<PlayerOnlyWall>();
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
