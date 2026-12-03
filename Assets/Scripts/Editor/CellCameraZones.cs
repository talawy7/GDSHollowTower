// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Hollow Tower > Debug > Add Camera Zones To Tala's Cell
// 3 Dec: Long Hall and Below The Stairs now look straight along the stairs (yaw 0), see LineUpWithStairs.
// Adds a "Camera Zones" object to the open Cell scene with one CameraZone per area of Tala's design
// (3 Dec). Each has its own camera angle; the camera turns smoothly between them.
// Running it again replaces the old "Camera Zones" object. Undo (Ctrl+Z) removes it.
// To tweak: select a zone under "Camera Zones" and change Pitch / Yaw / Size in the Inspector.
// The blue box shows the zone, the arrow shows which way is "up" on the screen there.

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using HollowTower.CameraSystem;

namespace HollowTower.EditorTools
{
    public static class CellCameraZones
    {
        private struct Z { public string name; public Vector3 center, size; public float pitch, yaw, dist; }

        private static readonly Z[] Zones =
        {
            // name                     centre (x, y, z)                size (x, y, z)              pitch yaw   distance
            // 3 Dec (v2): Tala made the side rooms smaller and removed the small room; boxes follow the new walls.
            new Z { name = "Long Hall",        center = new Vector3(-9.8f, 4f, -93.9f),  size = new Vector3(32f, 16f, 152f),   pitch = 52f, yaw = 0f,   dist = 1f },
            new Z { name = "Left Room",        center = new Vector3(-31.4f, 4f, -73.7f), size = new Vector3(25.2f, 16f, 36.8f), pitch = 55f, yaw = -45f, dist = 1f },
            new Z { name = "Right Room",       center = new Vector3(12.5f, 4f, -75.1f),  size = new Vector3(24.9f, 16f, 36.5f), pitch = 55f, yaw = 45f,  dist = 1f },
            new Z { name = "Below The Stairs", center = new Vector3(-9.8f, 4f, -148.4f), size = new Vector3(32f, 16f, 42.8f),  pitch = 50f, yaw = 0f,   dist = 1f },
        };

        [MenuItem("Hollow Tower/Debug/Line Camera Up With The Stairs (Cell)")]
        public static void LineUpWithStairs()
        {
            // Changes only the yaw of the hall zones already in the scene; nothing else is touched.
            int n = 0;
            foreach (var zone in Object.FindObjectsByType<HollowTower.CameraSystem.CameraZone>())
            {
                if (zone.name != "Long Hall" && zone.name != "Below The Stairs") continue;
                Undo.RecordObject(zone, "Line camera up with stairs");
                zone.yaw = 0f;
                EditorUtility.SetDirty(zone);
                n++;
            }
            if (n > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[Hollow Tower] {n} hall camera zones now look straight along the stairs (yaw 0). Ctrl+S to keep, Ctrl+Z undoes it.");
        }

        [MenuItem("Hollow Tower/Debug/Add Camera Zones To Tala's Cell")]
        public static void Add()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "Cell") { Debug.LogWarning("[Hollow Tower] Open the Cell scene first."); return; }

            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "Camera Zones") Undo.DestroyObjectImmediate(root);

            var parent = new GameObject("Camera Zones");
            Undo.RegisterCreatedObjectUndo(parent, "Add Camera Zones");
            foreach (var z in Zones)
            {
                var go = new GameObject(z.name);
                go.transform.SetParent(parent.transform, false);
                go.transform.position = z.center;
                var cz = go.AddComponent<CameraZone>();
                cz.size = z.size; cz.pitch = z.pitch; cz.yaw = z.yaw; cz.distanceScale = z.dist;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = parent;
            Debug.Log($"[Hollow Tower] Added {Zones.Length} camera zones to the Cell. Select one to change its angle.");
        }
    }
}
