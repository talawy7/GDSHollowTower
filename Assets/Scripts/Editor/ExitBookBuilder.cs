// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 10 Dec (Tala): Hollow Tower > Make Exit Book
//   Makes Assets/Resources/ExitBook.prefab: the same lectern with the book as in the Cell (Rostrum_Preset_01),
//   at the same size. LevelExit (NextFloor) loads it when a floor is cleared: the book rises from the floor and
//   you press F to climb higher. No scene is changed. Safe to run again.
// Hollow Tower > Debug > Open Floor Exit Now (Play mode): opens the floor's exit without clearing the waves (for testing).

using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class ExitBookBuilder
    {
        private const string LecternGuid = "663177e7db344bd692306990641ca5e1"; // Rostrum_Preset_01 (the Cell's book)
        private const float CellScale = 1.7248f;                                // its size in the Cell
        private const string PrefabPath = "Assets/Resources/ExitBook.prefab";

        [MenuItem("Hollow Tower/Make Exit Book")]
        public static void Make()
        {
            string src = AssetDatabase.GUIDToAssetPath(LecternGuid);
            var model = string.IsNullOrEmpty(src) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(src);
            if (model == null) { Debug.LogWarning("[Hollow Tower] Exit Book: couldn't find Rostrum_Preset_01."); return; }
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");

            var root = new GameObject("ExitBook");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.transform.SetParent(root.transform, false);
            inst.transform.localScale = Vector3.one * CellScale;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Hollow Tower] Exit Book made: {PrefabPath} (from {src}). Cleared floors now show the book.");
        }
    
        [MenuItem("Hollow Tower/Debug/Open Floor Exit Now")]
        public static void OpenExitNow()
        {
            if (!Application.isPlaying) { Debug.LogWarning("[Hollow Tower] Press Play first."); return; }
            foreach (var e in Object.FindObjectsByType<HollowTower.Run.LevelExit>())
                if (e.Type != HollowTower.Run.ExitType.StartRun) e.Open();
        }
    }
}
