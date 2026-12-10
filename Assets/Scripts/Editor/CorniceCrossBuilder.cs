// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 10 Dec: Hollow Tower > Make Cornice Cross
//   Saves Prefabs/Made Models/CorniceCross.prefab: the X-shaped cornice piece for where two cornice rings
//   cross (Tala's Floor 4 drawing). It uses the pack's straight Cornice_01. Drag the prefab into the level,
//   then set Arm Length / Angle / Flip in the Inspector (see CorniceCross.cs). No scene is changed.

using HollowTower.Environment;
using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class CorniceCrossBuilder
    {
        private const string PrefabPath = "Assets/Prefabs/Made Models/CorniceCross.prefab";

        [MenuItem("Hollow Tower/Make Cornice Cross")]
        public static void Make()
        {
            GameObject piece = null;
            foreach (var g in AssetDatabase.FindAssets("Cornice_01 t:Model"))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (System.IO.Path.GetFileNameWithoutExtension(p) == "Cornice_01") { piece = AssetDatabase.LoadAssetAtPath<GameObject>(p); break; }
            }
            if (piece == null) { Debug.LogWarning("[Hollow Tower] Cornice Cross: couldn't find Cornice_01 (Multistory Dungeons 2)."); return; }

            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Made Models")) AssetDatabase.CreateFolder("Assets/Prefabs", "Made Models");
            var root = new GameObject("CorniceCross");
            var cross = root.AddComponent<CorniceCross>();
            cross.piece = piece;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath); // saved without arms; they are built when placed
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            Debug.Log($"[Hollow Tower] Cornice Cross made: {PrefabPath}. Drag it where the rings cross, then set Arm Length and Angle.");
        }
    }
}
