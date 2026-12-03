// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Hollow Tower > Make Environment Props
// Turns every model in Assets/Art/Environment/Props/<Name>/ into a prefab in Assets/Prefabs/Environment/<Name>.prefab.
// The models are Sketchfab downloads Tala picked (4 Dec). Claude prepared them in Blender:
//   - joined into one mesh, centred, bottom at y = 0, scaled to a real size (see the table below)
//   - the very heavy ones reduced (Experiment Table 1M -> 50k triangles, Interrogation Chair 2M -> 50k,
//     Alchemist's Workshop 2.6M -> 80k) so the game stays fast
//   - textures converted for URP Lit (glTF metal/rough -> Metallic + Smoothness), max 2048 (Wizard Table 1024)
// <Name>_manifest.json next to each model lists its materials, its collider and its licence.
// Running it again rebuilds the materials and prefabs (safe; your placed copies in scenes update).
//
//   Prop                 size (m, about)        collider
//   AlchemistCarpet      3 x 1.8 (flat)         none (walk over it)
//   AlchemistTable       1.5 x 1.5 x 1.7 high   box
//   AlchemistsWorkshop   2.1 wide, 2.0 high     box
//   Birdcage             0.8 wide, 1.6 high     box
//   DungeonCage          1.1 wide, 2.8 high     box
//   ExperimentTable      1.6 x 1.1, 1.1 high    box
//   GothicSwords         1.1 long (lying flat)  box
//   InterrogationChair   1.1 wide, 1.4 high     box
//   PrisonBarsDoor       2.5 wide, 3.0 high     box
//   RoseWindow           4 m round              none (put it in a wall)
//   WizardTable          1.7 x 0.95, 1.6 high   box

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowTower.EditorTools
{
    public static class EnvironmentPropsBuilder
    {
        private const string ArtDir = "Assets/Art/Environment/Props";
        private const string PrefabDir = "Assets/Prefabs/Environment";

        [System.Serializable] private class Mat
        {
            public string fbxName, albedo, normal, metallicSmoothness, emission;
            public bool alpha;
            public float[] color;
            public float metallic, smoothness;
        }
        [System.Serializable] private class Manifest
        {
            public string name, collider, license;
            public List<Mat> materials;
            public float[] size;
        }

        [MenuItem("Hollow Tower/Make Environment Props")]
        public static void MakeAll()
        {
            if (!AssetDatabase.IsValidFolder(ArtDir)) { Debug.LogWarning("[Hollow Tower] Missing " + ArtDir); return; }
            if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets/Prefabs", "Environment");
            int made = 0;
            foreach (var dir in AssetDatabase.GetSubFolders(ArtDir))
            {
                string name = Path.GetFileName(dir);
                var json = AssetDatabase.LoadAssetAtPath<TextAsset>($"{dir}/{name}_manifest.json");
                if (json == null) continue;
                if (Make(dir, JsonUtility.FromJson<Manifest>(json.text))) made++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Hollow Tower] Made {made} environment prop prefabs in {PrefabDir}. Drag them into a scene.");
        }

        private static bool Make(string dir, Manifest m)
        {
            string fbx = $"{dir}/{m.name}.fbx";
            var imp = AssetImporter.GetAtPath(fbx) as ModelImporter;
            if (imp == null) { Debug.LogWarning("[Hollow Tower] Missing " + fbx); return false; }

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mats = new Dictionary<string, Material>();
            foreach (var d in m.materials)
            {
                string path = $"{dir}/{d.fbxName}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
                Setup(mat, shader, dir, d, m.name);
                mats[d.fbxName] = mat;
            }

            // Model import: real metres, our materials, readable (the runtime NavMesh reads the meshes).
            imp.globalScale = 1f;
            imp.useFileScale = true;
            imp.isReadable = true;
            imp.importAnimation = false;
            imp.animationType = ModelImporterAnimationType.None;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (var kv in mats)
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            imp.SaveAndReimport();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "Model";
            var root = new GameObject(m.name);
            go.transform.SetParent(root.transform, false);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // front toward -Z, like the other made models

            // Make sure every slot has our material, even if the FBX named a slot slightly differently.
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
            {
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    string slot = shared[i] != null ? shared[i].name : "";
                    foreach (var kv in mats) if (slot.StartsWith(kv.Key)) { shared[i] = kv.Value; break; }
                }
                r.sharedMaterials = shared;
                r.shadowCastingMode = m.collider == "none" && m.name.Contains("Carpet") ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }

            if (m.collider != "none")
            {
                var b = new Bounds();
                bool first = true;
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>())
                {
                    if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
                }
                var box = root.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
            }

            string prefab = $"{PrefabDir}/{m.name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefab);
            Object.DestroyImmediate(root);
            return true;
        }

        private static void Setup(Material mat, Shader shader, string dir, Mat d, string prop)
        {
            mat.shader = shader;
            var c = d.color != null && d.color.Length >= 4 ? new Color(d.color[0], d.color[1], d.color[2], d.color[3]) : Color.white;
            var albedo = Tex(dir, d.albedo, TextureImporterType.Default, true);
            if (albedo != null) { mat.SetTexture("_BaseMap", albedo); c = new Color(1f, 1f, 1f, c.a); }
            mat.SetColor("_BaseColor", c);

            var ms = Tex(dir, d.metallicSmoothness, TextureImporterType.Default, false);
            if (ms != null)
            {
                mat.SetTexture("_MetallicGlossMap", ms);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetFloat("_Smoothness", 1f);
                mat.SetFloat("_SmoothnessTextureChannel", 0f);
            }
            else
            {
                mat.SetTexture("_MetallicGlossMap", null);
                mat.DisableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetFloat("_Metallic", d.metallic);
                mat.SetFloat("_Smoothness", Mathf.Clamp(d.smoothness, 0f, 0.9f));
            }

            var nrm = Tex(dir, d.normal, TextureImporterType.NormalMap, false);
            mat.SetTexture("_BumpMap", nrm);
            if (nrm != null) mat.EnableKeyword("_NORMALMAP"); else mat.DisableKeyword("_NORMALMAP");

            var em = Tex(dir, d.emission, TextureImporterType.Default, true);
            if (em != null)
            {
                mat.SetTexture("_EmissionMap", em);
                mat.SetColor("_EmissionColor", Color.white);
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else mat.DisableKeyword("_EMISSION");

            // See-through parts: the carpet's frayed edges are cut out; glass (vials, beakers) is transparent.
            bool clip = d.alpha && prop.Contains("Carpet");
            bool glass = d.alpha && !clip;
            mat.SetFloat("_AlphaClip", clip ? 1f : 0f);
            mat.SetFloat("_Cutoff", 0.5f);
            if (clip) mat.EnableKeyword("_ALPHATEST_ON"); else mat.DisableKeyword("_ALPHATEST_ON");
            mat.SetFloat("_Surface", glass ? 1f : 0f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", glass ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
            mat.SetFloat("_DstBlend", glass ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            mat.SetFloat("_ZWrite", glass ? 0f : 1f);
            mat.SetOverrideTag("RenderType", glass ? "Transparent" : clip ? "TransparentCutout" : "Opaque");
            if (glass) mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); else mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = glass ? (int)RenderQueue.Transparent : clip ? (int)RenderQueue.AlphaTest : -1;
            EditorUtility.SetDirty(mat);
        }

        private static Texture2D Tex(string dir, string file, TextureImporterType type, bool srgb)
        {
            if (string.IsNullOrEmpty(file)) return null;
            string path = $"{dir}/{file}";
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
