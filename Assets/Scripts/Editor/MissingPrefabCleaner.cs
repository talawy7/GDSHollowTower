// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: Hollow Tower > Remove Missing Prefabs (Open Scene)
// Tala deleted a model pack, so some scenes (Boss) still held its SM_Env_* objects as "Missing Prefab" (red in
// the Hierarchy), which fills the Console with errors. This deletes only those missing objects in the open
// scene and saves it. Everything else in the scene is left alone. Undo (Ctrl+Z) works before you leave the scene.

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class MissingPrefabCleaner
    {
        [MenuItem("Hollow Tower/Remove Missing Prefabs (Open Scene)")]
        public static void Clean()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var doomed = new List<GameObject>();
            void Walk(Transform t)
            {
                if (PrefabUtility.IsPrefabAssetMissing(t.gameObject)) { doomed.Add(t.gameObject); return; } // children go with it
                foreach (Transform c in t) Walk(c);
            }
            foreach (var root in scene.GetRootGameObjects()) Walk(root.transform);

            foreach (var go in doomed)
            {
                Debug.Log("[Hollow Tower] Removed missing prefab: " + go.name);
                Undo.DestroyObjectImmediate(go);
            }
            if (doomed.Count > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log($"[Hollow Tower] {scene.name}: removed {doomed.Count} missing prefab object(s).");
        }
    }
}
