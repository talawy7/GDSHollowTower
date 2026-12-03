// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Hollow Tower > Make Witch (Yennefer)
// Sets up Assets/Art/Characters/Yennefer/Yennefer.fbx as a Humanoid character and saves
// Assets/Prefabs/Made Models/Yennefer.prefab (Animator + capsule collider), facing -Z.
// The model (3 Dec, prepared by Claude): her head, hair and body skeletons were merged into one,
// broken shading on the face fixed, posed in a clean T-pose (rest pose), 1.67 m tall.
// Because she is Humanoid, any Humanoid animation works on her, e.g. Mixamo animations downloaded
// "Without Skin" and imported with Rig > Animation Type = Humanoid.
//
// NOTE: Yennefer is a CD Projekt (The Witcher) character and this model appears to be taken from
// the Fortnite outfit. Fine for the course build; replace it before any public release.
// Credit (Sketchfab, CC-BY-4.0 as uploaded): "Yennefer of Vengerberg" by Cradle of the Cube.

using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class YenneferBuilder
    {
        private const string Dir = "Assets/Art/Characters/Yennefer";
        private const string FbxPath = Dir + "/Yennefer.fbx";
        private const string PrefabDir = "Assets/Prefabs/Made Models";
        private const string PrefabPath = PrefabDir + "/Yennefer.prefab";

        [MenuItem("Hollow Tower/Make Witch (Yennefer)")]
        public static void Make()
        {
            var imp = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (imp == null) { Debug.LogWarning("[Hollow Tower] Missing " + FbxPath); return; }
            if (imp.animationType != ModelImporterAnimationType.Human || imp.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.importAnimation = false;
                imp.materialImportMode = ModelImporterMaterialImportMode.None;
                imp.SaveAndReimport();
            }
            if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets/Prefabs", "Made Models");

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            Material Mat(string part, float smooth)
            {
                string path = $"{Dir}/Yennefer_{part}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
                m.shader = shader;
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Metallic", 0f);
                m.SetFloat("_Smoothness", smooth);
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/Yennefer_{part}.png");
                if (t != null) m.SetTexture("_BaseMap", t);
                EditorUtility.SetDirty(m);
                return m;
            }
            var mats = new System.Collections.Generic.Dictionary<string, Material>
            {
                ["Yennefer_Body"] = Mat("Body", 0.25f),
                ["Yennefer_Head"] = Mat("Head", 0.35f),
                ["Yennefer_Eyes"] = Mat("Eyes", 0.8f),
                ["Yennefer_Hair"] = Mat("Hair", 0.45f),
            };

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "Model";
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    string n = shared[i] != null ? shared[i].name : "";
                    foreach (var kv in mats) if (n.StartsWith(kv.Key)) shared[i] = kv.Value;
                }
                r.sharedMaterials = shared;
                r.updateWhenOffscreen = false;
            }
            var root = new GameObject("Yennefer");
            go.transform.SetParent(root.transform, false);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // face -Z
            // Animator lives on the model (where the avatar is).
            var anim = go.GetComponent<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>(); // (not ??: Unity's fake-null breaks it)
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(FbxPath)) if (a is Avatar av) anim.avatar = av;
            anim.applyRootMotion = false;
            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.84f, 0f); col.radius = 0.3f; col.height = 1.68f;

            bool human = anim.avatar != null && anim.avatar.isHuman;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[Hollow Tower] Yennefer prefab saved: " + PrefabPath + (human ? " (Humanoid OK)" : " (avatar NOT human - check Rig tab)"));
            EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
        }
    }
}
