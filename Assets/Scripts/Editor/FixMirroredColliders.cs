// AI-assisted: Claude (Anthropic) wrote this script.
// Team changes: (none yet)
// 14 Dec (Tala: "fix the warnings if it won't change the scene or the layout"):
//   Hollow Tower > Fix Mirrored Wall Colliders (Open Scene)
//   Walls mirrored with a negative Scale make Unity warn "BoxCollider does not support negative scale or size"
//   every time the scene loads. This leaves every wall exactly as it is (still mirrored, same look and place) and
//   only moves its box collider onto a new helper object (under "Mirrored Wall Colliders") with exactly the same
//   world position, rotation and size but a positive scale. Collisions stay the same. Ctrl+Z undoes it.

using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class FixMirroredColliders
    {
        [MenuItem("Hollow Tower/Fix Mirrored Wall Colliders (Open Scene)")]
        public static void Run()
        {
            var boxes = Object.FindObjectsByType<BoxCollider>(FindObjectsInactive.Include)
                .Where(b => Negative(b.transform.lossyScale) || Negative(b.size)).ToList();
            if (boxes.Count == 0) { Debug.Log("[Hollow Tower] No mirrored box colliders in this scene."); return; }

            Undo.SetCurrentGroupName("Fix Mirrored Wall Colliders");
            int group = Undo.GetCurrentGroup();
            var scene = boxes[0].gameObject.scene;
            var holder = new GameObject("Mirrored Wall Colliders");
            Undo.RegisterCreatedObjectUndo(holder, "Holder");
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(holder, scene);

            int n = 0;
            foreach (var b in boxes)
            {
                var t = b.transform;
                Vector3 center = t.TransformPoint(b.center);
                Vector3 ax = t.TransformVector(new Vector3(b.size.x, 0f, 0f));
                Vector3 ay = t.TransformVector(new Vector3(0f, b.size.y, 0f));
                Vector3 az = t.TransformVector(new Vector3(0f, 0f, b.size.z));
                // A box looks the same from either side, so the axes' directions don't matter, only their lengths.
                Quaternion rot = Quaternion.LookRotation(az.sqrMagnitude > 1e-8f ? az : t.forward, ay.sqrMagnitude > 1e-8f ? ay : t.up);

                var go = new GameObject(b.gameObject.name); // same name: railings are still found by name
                Undo.RegisterCreatedObjectUndo(go, "Collider");
                go.transform.SetParent(holder.transform, false);
                go.transform.SetPositionAndRotation(center, rot);
                go.layer = b.gameObject.layer;
                go.tag = b.gameObject.tag;
                go.isStatic = b.gameObject.isStatic;
                go.SetActive(b.gameObject.activeInHierarchy);
                var nb = go.AddComponent<BoxCollider>();
                nb.size = new Vector3(ax.magnitude, ay.magnitude, az.magnitude);
                nb.center = Vector3.zero;
                nb.isTrigger = b.isTrigger;
                nb.sharedMaterial = b.sharedMaterial;
                nb.enabled = b.enabled;
                if (b.GetComponent<HollowTower.Run.PlayerOnlyWall>() != null) go.AddComponent<HollowTower.Run.PlayerOnlyWall>();

                Undo.DestroyObjectImmediate(b);
                n++;
            }
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Hollow Tower] Moved {n} box colliders off mirrored walls (walls unchanged). Save the scene (Ctrl+S); Ctrl+Z undoes it.");
        }

        private static bool Negative(Vector3 v) => v.x < 0f || v.y < 0f || v.z < 0f;
    }
}
