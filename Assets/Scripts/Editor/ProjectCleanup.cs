// AI-assisted: Claude (Anthropic) wrote this script.
// Team changes: (none yet)
// 14 Dec (Tala: "fix it, I don't want any errors or the 999 yellow warnings"):
//   Hollow Tower > Fix Old Enemies (Goblin, Knight, Ghost)
//     These three prefabs had their 3D model in the Synty PolygonDungeon pack, which was removed from the
//     project on 4 Dec, so Unity reported "Missing Nested Prefab" errors and the Tutorial goblins had no body.
//     The broken model is removed and each gets a skeleton body instead (Goblin = Brute, Knight = Knight,
//     Ghost = Mage), copied from our skeleton prefabs. Their scripts, stats and behaviour stay the same.
//   Hollow Tower > Fix Old Import Settings (Warnings)
//     Asset-pack .meta files from old Unity versions cause "contains a ...Importer object at version N, below
//     the supported minimum ... Open and re-save the file to upgrade" warnings. This re-saves every .meta file
//     in the new format (AssetDatabase.ForceReserializeAssets, metadata only). Nothing in the game changes,
//     but many .meta files will show as changed in GitHub Desktop.

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class ProjectCleanup
    {
        private static readonly (string oldPrefab, string skeleton)[] Pairs =
        {
            ("Assets/Prefabs/Enemies/Goblin.prefab", "Assets/Prefabs/Enemies/Skeletons/Skeleton Brute.prefab"),
            ("Assets/Prefabs/Enemies/Knight.prefab", "Assets/Prefabs/Enemies/Skeletons/Skeleton Knight.prefab"),
            ("Assets/Prefabs/Enemies/Ghost.prefab",  "Assets/Prefabs/Enemies/Skeletons/Skeleton Mage.prefab"),
        };

        [MenuItem("Hollow Tower/Fix Old Enemies (Goblin, Knight, Ghost)")]
        public static void FixOldEnemies()
        {
            int fixedCount = 0;
            foreach (var (oldPath, skelPath) in Pairs)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(skelPath) == null)
                { Debug.LogWarning($"[Hollow Tower] {skelPath} not found (import the Skeleton Mega Pack and run Make Skeleton Monsters first)."); continue; }
                if (AssetDatabase.LoadAssetAtPath<GameObject>(oldPath) == null) continue;

                var skel = PrefabUtility.LoadPrefabContents(skelPath);
                var skelModel = skel.transform.Find("Model");
                var root = PrefabUtility.LoadPrefabContents(oldPath);
                try
                {
                    // remove the broken model (a missing nested prefab) and any old "Model"
                    var remove = new List<GameObject>();
                    foreach (Transform t in root.transform)
                        if (t.name.StartsWith("Model") || PrefabUtility.IsPrefabAssetMissing(t.gameObject)) remove.Add(t.gameObject);
                    foreach (var go in remove) Object.DestroyImmediate(go);

                    if (skelModel == null) { Debug.LogWarning($"[Hollow Tower] {skelPath} has no Model child."); continue; }
                    var body = Object.Instantiate(skelModel.gameObject, root.transform, false); // a plain copy, no prefab link
                    body.name = "Model";
                    body.transform.localPosition = skelModel.localPosition;
                    body.transform.localRotation = skelModel.localRotation;
                    body.transform.localScale = skelModel.localScale;

                    foreach (var anim in root.GetComponents<HollowTower.Enemies.EnemyAnimator>())
                    {
                        var so = new SerializedObject(anim);
                        var p = so.FindProperty("model");
                        if (p != null) { p.objectReferenceValue = body.transform; so.ApplyModifiedPropertiesWithoutUndo(); }
                    }
                    PrefabUtility.SaveAsPrefabAsset(root, oldPath);
                    fixedCount++;
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                    PrefabUtility.UnloadPrefabContents(skel);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Hollow Tower] Fixed {fixedCount} old enemies: the missing Synty models are replaced by skeleton bodies (Goblin = Brute, Knight = Knight, Ghost = Mage).");
        }

        [MenuItem("Hollow Tower/Fix Old Import Settings (Warnings)")]
        public static void FixOldImportSettings()
        {
            if (!EditorUtility.DisplayDialog("Fix old import settings",
                "Unity will re-save every .meta file in the project in the new format. This takes a few minutes, and GitHub Desktop will show many changed .meta files. Nothing in the game changes.",
                "Re-save", "Cancel")) return;
            var paths = AssetDatabase.GetAllAssetPaths()
                .Where(p => p.StartsWith("Assets/") && !AssetDatabase.IsValidFolder(p))
                .ToList();
            AssetDatabase.ForceReserializeAssets(paths, ForceReserializeAssetsOptions.ReserializeMetadata);
            Debug.Log($"[Hollow Tower] Re-saved the import settings of {paths.Count} files. Clear the Console: the old-version warnings should not come back.");
        }
    }
}
