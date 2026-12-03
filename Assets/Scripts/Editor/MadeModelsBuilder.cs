// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Hollow Tower > Make Witch And Carved Panel
// Makes prefabs in Assets/Prefabs/Made Models from models Tala added on 3 Dec (prepared by Claude):
//   Witch.prefab       - "Dark Fantasy Sorceress, Crystal Staff" by Pigcraft (Sketchfab), CC-BY-4.0:
//                        credit needed (Art/Characters/Witch/Witch_LICENSE.txt).
//                        Staff removed from her hand, 2M -> 75k triangles, 1.78 m tall.
//                        Static model (no skeleton), so she can stand and turn but not walk/animate.
//                        Capsule collider. Faces -Z.
//   CarvedPanel.prefab - Hi3D carved panel (dark wood with a gold star), 3 m tall. Box collider.
// Run it again any time to rebuild the prefabs.

using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class MadeModelsBuilder
    {
        private const string PrefabDir = "Assets/Prefabs/Made Models";

        [MenuItem("Hollow Tower/Make Witch And Carved Panel")]
        public static void Make()
        {
            if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets/Prefabs", "Made Models");

            var witch = Build("Assets/Art/Characters/Witch", "Witch", "Witch", true, 0f);
            if (witch != null)
            {
                var c = witch.AddComponent<CapsuleCollider>();
                c.center = new Vector3(0f, 0.89f, 0f); c.radius = 0.35f; c.height = 1.78f;
                Save(witch, "Witch");
            }

            var panel = Build("Assets/Art/Environment/CarvedPanel", "CarvedPanel", "CarvedPanel", false, 0.3f);
            if (panel != null)
            {
                var b = panel.AddComponent<BoxCollider>();
                b.center = new Vector3(0f, 1.5f, 0f); b.size = new Vector3(0.92f, 3f, 0.14f);
                Save(panel, "CarvedPanel");
            }
            AssetDatabase.SaveAssets();
        }

        private static GameObject Build(string dir, string file, string name, bool hasPbrMaps, float smoothness)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{dir}/{file}.fbx");
            if (model == null) { Debug.LogWarning($"[Hollow Tower] Missing {dir}/{file}.fbx"); return null; }

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            string matPath = $"{dir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, matPath); }
            mat.shader = shader;
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", smoothness);
            var albedo = Tex($"{dir}/{name}_Albedo.png", TextureImporterType.Default, true);
            if (albedo != null) mat.SetTexture("_BaseMap", albedo);
            if (hasPbrMaps)
            {
                var n = Tex($"{dir}/{name}_Normal.png", TextureImporterType.NormalMap, false);
                if (n != null) { mat.SetTexture("_BumpMap", n); mat.EnableKeyword("_NORMALMAP"); }
                var ms = Tex($"{dir}/{name}_MetallicSmoothness.png", TextureImporterType.Default, false);
                if (ms != null)
                {
                    mat.SetTexture("_MetallicGlossMap", ms);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    mat.SetFloat("_Smoothness", 1f);
                    mat.SetFloat("_SmoothnessTextureChannel", 0f);
                }
            }
            EditorUtility.SetDirty(mat);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "Model";
            var root = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // front toward -Z
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++) shared[i] = mat;
                r.sharedMaterials = shared;
            }
            return root;
        }

        private static void Save(GameObject root, string name)
        {
            string path = $"{PrefabDir}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            Debug.Log($"[Hollow Tower] {name} prefab saved: {path}");
        }

        private static Texture2D Tex(string path, TextureImporterType type, bool srgb)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return null;
            if (imp.textureType != type || (type == TextureImporterType.Default && imp.sRGBTexture != srgb))
            {
                imp.textureType = type;
                if (type == TextureImporterType.Default) imp.sRGBTexture = srgb;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
