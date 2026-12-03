// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Hollow Tower > Debug > Place Player, Scribe And Run Light In Tala's Cell
// One-off helper (3 Dec): moves the Player, the ScribeSpot and the RunStart light from the old
// default square into Tala's designed Cell, standing on the floor (found with a raycast).
//   Player     : in the left room with the Scribe, a few steps from her, facing her
//   ScribeSpot : middle of the left side room, facing the hall
//   RunStart   : top end of the hall, past the shrine
// Uses Undo (Ctrl+Z puts everything back). Does not save the scene.
// The numbers are world X/Z positions; change them here if the level changes.

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class CellPlacement
    {
        private static readonly Vector2 PlayerXZ = new Vector2(-33f, -74f);   // 3 Dec: start in the Scribe's room (v2: smaller room)
        private static readonly Vector2 ScribeXZ = new Vector2(-40f, -74f);   // 3 Dec v2: inside the smaller left room
        private static readonly Vector2 RunLightXZ = new Vector2(-9.8f, -24f);

        [MenuItem("Hollow Tower/Debug/Place Player, Scribe And Run Light In Tala's Cell")]
        public static void Place()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "Cell") { Debug.LogWarning("[Hollow Tower] Open the Cell scene first."); return; }

            var player = GameObject.Find("Player");
            GameObject scribe = null, runLight = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name.StartsWith("ScribeSpot")) scribe = root;
                if (root.name.StartsWith("RunStart")) runLight = root;
            }

            if (player != null)
            {
                float floor = FloorAt(PlayerXZ, player);
                var cc = player.GetComponent<CharacterController>();
                float lift = cc != null ? cc.height * 0.5f - cc.center.y + 0.05f : 1f;
                Move(player, new Vector3(PlayerXZ.x, floor + lift, PlayerXZ.y), 270f); // facing the Scribe
            }
            if (scribe != null) Move(scribe, new Vector3(ScribeXZ.x, FloorAt(ScribeXZ, scribe), ScribeXZ.y), 90f);
            if (runLight != null) Move(runLight, new Vector3(RunLightXZ.x, FloorAt(RunLightXZ, runLight), RunLightXZ.y), 0f);

            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Hollow Tower] Placed: Player {(player ? player.transform.position.ToString() : "not found")}, " +
                      $"Scribe {(scribe ? scribe.transform.position.ToString() : "not found")}, " +
                      $"RunLight {(runLight ? runLight.transform.position.ToString() : "not found")}");
        }

        [MenuItem("Hollow Tower/Debug/Move Player To The Scribe's Room")]
        public static void PlayerOnly()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var player = GameObject.Find("Player");
            if (scene.name != "Cell" || player == null) { Debug.LogWarning("[Hollow Tower] Open the Cell scene first."); return; }
            float floor = FloorAt(PlayerXZ, player);
            var cc = player.GetComponent<CharacterController>();
            float lift = cc != null ? cc.height * 0.5f - cc.center.y + 0.05f : 1f;
            Move(player, new Vector3(PlayerXZ.x, floor + lift, PlayerXZ.y), 270f);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Hollow Tower] Player now starts at " + player.transform.position + " (the Scribe's room). Ctrl+Z undoes it.");
        }

        private static void Move(GameObject go, Vector3 pos, float rotY)
        {
            Undo.RecordObject(go.transform, "Place " + go.name);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, rotY, 0f);
        }

        /// <summary>Highest floor surface under (x, z), ignoring the object itself.</summary>
        private static float FloorAt(Vector2 xz, GameObject self)
        {
            var hits = Physics.RaycastAll(new Vector3(xz.x, 40f, xz.y), Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            foreach (var h in hits)
            {
                if (h.collider.transform.IsChildOf(self.transform)) continue;
                if (h.normal.y < 0.7f) continue;            // walls, not floors
                if (h.point.y > 6f) continue;               // ignore cornices and ceilings
                if (h.point.y > best) best = h.point.y;
            }
            if (float.IsNegativeInfinity(best))
            {
                Debug.LogWarning($"[Hollow Tower] No floor collider found at {xz}; using y = 0.55.");
                return 0.55f;
            }
            return best;
        }
    }
}
