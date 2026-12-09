// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: Hollow Tower > Make Star Circle
// Tala only wanted the round ground from the cross platform: a stone circle (radius 4.6 m) with a gold star
// in a thin gold ring in the middle. The stone uses the level's own textures from Multistory Dungeons 2
// (Atlas_Base_01). Running it also deletes the old Cross Platform (prefab, art folder and its builder).
//   Prefabs/Made Models/StarCircle.prefab  (mesh collider, top at y 0.6)

using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class StarCircleBuilder
    {
        private const string Dir = "Assets/Art/Environment/StarCircle";
        private const string Fbx = Dir + "/StarCircle.fbx";
        private const string PillarDir = "Assets/Art/Environment/FirePillar";
        private const string PrefabPath = "Assets/Prefabs/Made Models/StarCircle.prefab";

        [MenuItem("Hollow Tower/Make Star Circle")]
        public static void Make()
        {
            var imp = AssetImporter.GetAtPath(Fbx) as ModelImporter;
            if (imp == null) { Debug.LogWarning("[Hollow Tower] Missing " + Fbx); return; }
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            Material Mat(string name, string albedo, string normal)
            {
                string path = $"{Dir}/{name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
                m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/{albedo}"));
                string np = $"{Dir}/{normal}";
                var ti = AssetImporter.GetAtPath(np) as TextureImporter;
                if (ti != null && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(np)); m.EnableKeyword("_NORMALMAP");
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Smoothness", 0.2f);
                EditorUtility.SetDirty(m);
                return m;
            }
            var floor = Mat("CircleFloor", "Floor_Albedo.png", "Floor_Normal.png");
            var wall = Mat("CircleWall", "Wall_Albedo.png", "Wall_Normal.png");
            var copper = AssetDatabase.LoadAssetAtPath<Material>(PillarDir + "/PillarCopper.mat");
            if (copper == null) { Debug.LogWarning("[Hollow Tower] Run Make Fire Pillar first (shared copper material)."); return; }

            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            void Remap(string n, Material m) => imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), n), m);
            Remap("PlatformFloor", floor); Remap("PlatformWall", wall); Remap("PillarCopper", copper);
            imp.isReadable = true;
            imp.importAnimation = false;
            imp.animationType = ModelImporterAnimationType.None;
            imp.SaveAndReimport();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            var root = new GameObject("StarCircle");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.transform.SetParent(root.transform, false);
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Made Models")) AssetDatabase.CreateFolder("Assets/Prefabs", "Made Models");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);

            // Tala: remove the old cross platform, only the circle is wanted.
            // Only if no scene uses it, so nothing in her levels turns into a missing prefab.
            const string oldPrefab = "Assets/Prefabs/Made Models/CrossPlatform.prefab";
            string guid = AssetDatabase.AssetPathToGUID(oldPrefab);
            bool used = false;
            if (!string.IsNullOrEmpty(guid))
                foreach (var sg in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
                {
                    string sp = AssetDatabase.GUIDToAssetPath(sg);
                    if (System.IO.File.ReadAllText(sp).Contains(guid)) { used = true; break; }
                }
            for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount && !used; i++)
                foreach (var go in UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).GetRootGameObjects())
                    if (go.name.StartsWith("CrossPlatform")) { used = true; break; }
            if (used) Debug.LogWarning("[Hollow Tower] Cross Platform is still placed in a scene, so it was kept. Swap it for the Star Circle, then delete it.");
            else
            {
                AssetDatabase.DeleteAsset(oldPrefab);
                AssetDatabase.DeleteAsset("Assets/Art/Environment/CrossPlatform");
                AssetDatabase.DeleteAsset("Assets/Scripts/Editor/CrossPlatformBuilder.cs");
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Hollow Tower] Star Circle made: " + PrefabPath);
        }
    }
}
