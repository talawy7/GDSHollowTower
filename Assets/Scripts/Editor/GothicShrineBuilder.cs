// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: Hollow Tower > Make Gothic Shrine
// Claude modelled the shrine in Blender from Tala's concept: stepped base with front stairs, pointed-arch
// door with a gold star, open side arches with small spires, upper arch level, tall spire, copper trim,
// red ivy. Uses the Fire Pillar's stone and copper materials so they match.
//   Prefabs/Made Models/GothicShrine.prefab  (about 5.5 m tall, colliders on the base and tower)

using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class GothicShrineBuilder
    {
        private const string Dir = "Assets/Art/Environment/GothicShrine";
        private const string Fbx = Dir + "/GothicShrine.fbx";
        private const string PillarDir = "Assets/Art/Environment/FirePillar";
        private const string PrefabPath = "Assets/Prefabs/Made Models/GothicShrine.prefab";

        [MenuItem("Hollow Tower/Make Gothic Shrine")]
        public static void Make()
        {
            var imp = AssetImporter.GetAtPath(Fbx) as ModelImporter;
            if (imp == null) { Debug.LogWarning("[Hollow Tower] Missing " + Fbx); return; }
            var stone = AssetDatabase.LoadAssetAtPath<Material>(PillarDir + "/PillarStone.mat");
            var copper = AssetDatabase.LoadAssetAtPath<Material>(PillarDir + "/PillarCopper.mat");
            if (stone == null || copper == null) { Debug.LogWarning("[Hollow Tower] Run Make Fire Pillar first (the shrine uses its materials)."); return; }

            string leafPath = Dir + "/ShrineLeaves.mat";
            var leaves = AssetDatabase.LoadAssetAtPath<Material>(leafPath);
            if (leaves == null) { leaves = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(leaves, leafPath); }
            leaves.SetColor("_BaseColor", new Color(0.55f, 0.04f, 0.07f));
            leaves.SetFloat("_Smoothness", 0.35f);
            leaves.SetFloat("_Cull", 0f); // leaves are single sheets: draw both sides
            leaves.doubleSidedGI = true;
            EditorUtility.SetDirty(leaves);

            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "PillarStone"), stone);
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "PillarCopper"), copper);
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "ShrineLeaves"), leaves);
            imp.isReadable = true;
            imp.importAnimation = false;
            imp.animationType = ModelImporterAnimationType.None;
            imp.SaveAndReimport();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            var root = new GameObject("GothicShrine");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.transform.SetParent(root.transform, false);
            // the model faces -Z in Unity coordinates after the export; colliders: base + tower
            var b = root.AddComponent<BoxCollider>(); b.center = new Vector3(0f, 0.48f, 0f); b.size = new Vector3(2.6f, 0.96f, 2.4f);
            var t = root.AddComponent<BoxCollider>(); t.center = new Vector3(0f, 2.6f, 0f); t.size = new Vector3(1.9f, 3.3f, 0.9f);
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Made Models")) AssetDatabase.CreateFolder("Assets/Prefabs", "Made Models");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[Hollow Tower] Gothic Shrine made: " + PrefabPath);
        }
    }
}
