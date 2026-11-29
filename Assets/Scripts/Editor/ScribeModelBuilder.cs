// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Hollow Tower > Make Scribe Model
// Turns Assets/Art/Characters/Scribe/Scribe.obj (+ Textures/ and materials.json) into
// Assets/Resources/ScribeModel.prefab with URP Lit materials. ScribeNPC loads that prefab
// at the ScribeSpot when there's no model placed there by hand.
//
// Model: "Maya Female Character" by al8na (Sketchfab), CC-BY-NC-4.0 — credit needed, no commercial use.
// Converted from glTF to OBJ (1.7 m tall, feet at 0). Metallic maps: R = metal, A = smoothness (Unity style).

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class ScribeModelBuilder
    {
        private const string Dir = "Assets/Art/Characters/Scribe";
        private const string ObjPath = Dir + "/Scribe.obj";
        private const string TexDir = Dir + "/Textures";
        private const string MatDir = Dir + "/Materials";
        private const string PrefabPath = "Assets/Resources/ScribeModel.prefab";
        private const float Height = 1.75f;

        [System.Serializable] private class MatInfo { public string name; public float[] baseColor; public float metal, rough; public string alpha, albedo, mr, normal; }
        [System.Serializable] private class MatList { public MatInfo[] items; }

        [MenuItem("Hollow Tower/Make Scribe Model")]
        public static void Make()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ObjPath);
            if (model == null) { Debug.LogWarning("[Hollow Tower] Missing " + ObjPath); return; }

            var json = File.ReadAllText(Dir + "/materials.json");
            var list = JsonUtility.FromJson<MatList>(json);
            Directory.CreateDirectory(MatDir);

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mats = new Dictionary<string, Material>();
            foreach (var m in list.items)
            {
                string path = $"{MatDir}/{m.name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
                mat.shader = shader;
                var c = m.baseColor != null && m.baseColor.Length == 4 ? new Color(m.baseColor[0], m.baseColor[1], m.baseColor[2], m.baseColor[3]) : Color.white;
                mat.SetColor("_BaseColor", c);
                mat.SetFloat("_Cull", 0f); // double sided (hair, clothes)

                var albedo = Tex(m.albedo, false, true);
                if (albedo != null) mat.SetTexture("_BaseMap", albedo);

                var mr = Tex(m.mr, false, false);
                if (mr != null)
                {
                    mat.SetTexture("_MetallicGlossMap", mr);
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    mat.SetFloat("_Smoothness", 1f);
                    mat.SetFloat("_SmoothnessTextureChannel", 0f);
                }
                else
                {
                    mat.SetFloat("_Metallic", m.metal);
                    mat.SetFloat("_Smoothness", 1f - m.rough);
                }

                var nrm = Tex(m.normal, true, false);
                if (nrm != null) { mat.SetTexture("_BumpMap", nrm); mat.EnableKeyword("_NORMALMAP"); }

                if (m.alpha == "MASK")
                {
                    mat.SetFloat("_AlphaClip", 1f);
                    mat.SetFloat("_Cutoff", 0.5f);
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                }
                EditorUtility.SetDirty(mat);
                mats[m.name] = mat;
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "ScribeModel";
            int set = 0;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] == null) continue;
                    string n = shared[i].name.Replace(" (Instance)", "");
                    if (mats.TryGetValue(n, out var mat)) { shared[i] = mat; set++; }
                }
                r.sharedMaterials = shared;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            }

            // Make her 1.75 m tall, feet on the floor, whatever units the OBJ came in with.
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                var b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                Debug.Log($"[Hollow Tower] Scribe model was {b.size.y:0.00} m tall, scaled to {Height} m.");
                if (b.size.y > 0.001f) go.transform.localScale *= Height / b.size.y;
                b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                go.transform.position -= new Vector3(b.center.x, b.min.y, b.center.z);
                var root = new GameObject("ScribeModel");
                go.transform.SetParent(root.transform, true);
                go.name = "Mesh";
                go = root;
            }

            Directory.CreateDirectory("Assets/Resources");
            PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Hollow Tower] Scribe model saved to {PrefabPath} ({set} materials set). Credit: \"Maya Female Character\" by al8na, CC-BY-NC-4.0.");
        }

        private static Texture2D Tex(string name, bool normal, bool srgb)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string path = $"{TexDir}/{name}.png";
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return null;
            bool changed = false;
            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (imp.textureType != type) { imp.textureType = type; changed = true; }
            if (imp.sRGBTexture != srgb && !normal) { imp.sRGBTexture = srgb; changed = true; }
            if (imp.maxTextureSize != 1024) { imp.maxTextureSize = 1024; changed = true; }
            if (changed) imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
