// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: Hollow Tower > Make Fire Pillar
// Claude modelled the pillar in Blender from Tala's concept (purple stone, copper trim, star panels,
// flared top with 4 spikes, fire bowl) and painted its textures. This makes:
//   Prefabs/Made Models/FirePillar.prefab  (about 2.7 m tall, box collider, BrazierFire on top)
// Files: Art/Environment/FirePillar (FBX + textures + materials).

using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class FirePillarBuilder
    {
        private const string Dir = "Assets/Art/Environment/FirePillar";
        private const string Fbx = Dir + "/FirePillar.fbx";
        private const string PrefabPath = "Assets/Prefabs/Made Models/FirePillar.prefab";

        [MenuItem("Hollow Tower/Make Fire Pillar")]
        public static void Make()
        {
            var imp = AssetImporter.GetAtPath(Fbx) as ModelImporter;
            if (imp == null) { Debug.LogWarning("[Hollow Tower] Missing " + Fbx); return; }
            var shader = Shader.Find("Universal Render Pipeline/Lit");

            Material Mat(string name, string albedo, string normal, float metallic, float smooth, Color? emission = null)
            {
                string path = $"{Dir}/{name}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
                m.shader = shader;
                if (albedo != null) m.SetTexture("_BaseMap", Tex(albedo, false));
                m.SetColor("_BaseColor", emission.HasValue ? new Color(0.2f, 0.05f, 0f) : Color.white);
                if (normal != null) { m.SetTexture("_BumpMap", Tex(normal, true)); m.EnableKeyword("_NORMALMAP"); }
                m.SetFloat("_Metallic", metallic);
                m.SetFloat("_Smoothness", smooth);
                if (emission.HasValue)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", emission.Value);
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                EditorUtility.SetDirty(m);
                return m;
            }

            var stone = Mat("PillarStone", "Stone_Albedo.png", "Stone_Normal.png", 0f, 0.25f);
            var copper = Mat("PillarCopper", "Copper_Albedo.png", "Copper_Normal.png", 0.65f, 0.45f);
            var ember = Mat("PillarEmber", null, null, 0f, 0.2f, new Color(1f, 0.35f, 0.05f) * 3f);

            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "PillarStone"), stone);
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "PillarCopper"), copper);
            imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "PillarEmber"), ember);
            imp.isReadable = true; // the runtime NavMesh reads it
            imp.importAnimation = false;
            imp.animationType = ModelImporterAnimationType.None;
            imp.SaveAndReimport();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            var root = new GameObject("FirePillar");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.transform.SetParent(root.transform, false);
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 1.2f, 0f);
            box.size = new Vector3(1.25f, 2.4f, 1.25f);
            root.AddComponent<HollowTower.Environment.BrazierFire>();
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Made Models")) AssetDatabase.CreateFolder("Assets/Prefabs", "Made Models");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[Hollow Tower] Fire Pillar made: " + PrefabPath + ". Drag it into a scene; the fire lights up in Play.");
        }

        private static Texture2D Tex(string file, bool normal)
        {
            string path = $"{Dir}/{file}";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null && normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; ti.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
