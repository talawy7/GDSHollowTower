// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Hollow Tower > Make Statue Shrine
// Turns Assets/Art/Environment/StatueShrine/StatueShrine.fbx into Assets/Prefabs/Made Models/StatueShrine.prefab:
//   - the platform (made in Blender by Claude, 2 Dec): stepped hexagon, front stairs, corner posts,
//     glowing red lines, a low base in the middle and a cloth-covered altar table (no candles, no book)
//   - the statue in the middle of the platform: "Statue of a woman" by Catarinaz (Sketchfab), CC-BY-4.0, credit needed
//     (see Textures/Statue_LICENSE.txt). Reduced from 500k to 80k triangles; detail kept in the normal map.
//   - URP Lit materials, a red light at the altar and a soft light on the statue
//   - colliders: mesh collider on the platform, a capsule around the pedestal and statue
// Front (altar + stairs) faces -Z. Platform about 9.2 m wide, statue top about 4.6 m.
// Running it again rebuilds the prefab (your scene copies of it update).

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class StatueShrineBuilder
    {
        private const string Dir = "Assets/Art/Environment/StatueShrine";
        private const string FbxPath = Dir + "/StatueShrine.fbx";
        private const string TexDir = Dir + "/Textures";
        private const string MatDir = Dir + "/Materials";
        private const string PrefabDir = "Assets/Prefabs/Made Models";
        private const string PrefabPath = PrefabDir + "/StatueShrine.prefab";

        [MenuItem("Hollow Tower/Make Statue Shrine")]
        public static void Make()
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (model == null) { Debug.LogWarning("[Hollow Tower] Missing " + FbxPath); return; }
            Directory.CreateDirectory(MatDir);
            if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets/Prefabs", "Made Models");

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var mats = new Dictionary<string, Material>
            {
                ["StatueWoman"] = Statue(lit),
                ["DarkStone"] = Lit(lit, "DarkStone", "Stone_Albedo", "Stone_Normal", Color.white, 0.2f, 1f, 0.5f),
                ["PlatformStone"] = Lit(lit, "PlatformStone", "PlatformStone_Albedo", "Stone_Normal", Color.white, 0.25f, 1f, 0.5f),
                ["CandleWax"] = Lit(lit, "CandleWax", null, null, new Color(0.85f, 0.78f, 0.62f), 0.4f),
                ["DarkCloth"] = Lit(lit, "DarkCloth", null, null, new Color(0.12f, 0.035f, 0.045f), 0.1f),
                ["OldMetal"] = Lit(lit, "OldMetal", null, null, new Color(0.45f, 0.4f, 0.33f), 0.6f),
            };
            var red = Lit(lit, "RedGlow", null, null, new Color(0.5f, 0.02f, 0.02f), 0.5f);
            red.EnableKeyword("_EMISSION");
            red.SetColor("_EmissionColor", new Color(1f, 0.08f, 0.04f) * 3f);
            red.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mats["RedGlow"] = red;

            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "Model";
            // The FBX faces +Z; turn it so the altar side faces -Z (toward the camera).
            var root = new GameObject("StatueShrine");
            go.transform.SetParent(root.transform, false);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    if (shared[i] == null) continue;
                    string n = shared[i].name.Replace(" (Instance)", "");
                    if (mats.TryGetValue(n, out var m)) shared[i] = m;
                }
                r.sharedMaterials = shared;
                bool isFlame = r.name.Contains("Flame");
                r.shadowCastingMode = isFlame ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
                if (!isFlame)
                {
                    var mf = r.GetComponent<MeshFilter>();
                    if (r.name.Contains("Platform") && mf != null) r.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                }
            }

            go = root;

            // Statue collider: the pedestal (+ the figure above it).
            var col = go.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 2.4f, 0f);
            col.radius = 1.15f;
            col.height = 4.8f;

            // Lights: red glow at the altar + warm candle lights around the platform.
            var lights = new GameObject("Lights").transform;
            lights.SetParent(go.transform, false);
            AddLight(lights, "AltarGlow", new Vector3(0f, 1.8f, -2.4f), new Color(1f, 0.25f, 0.12f), 3f, 7f, false);
            AddLight(lights, "StatueUplight", new Vector3(0f, 2.6f, -1.5f), new Color(1f, 0.45f, 0.35f), 2f, 6f, false);
            AddLight(lights, "StatueFill", new Vector3(0f, 5.5f, -3f), new Color(1f, 0.92f, 0.85f), 1.2f, 9f, false);

            PrefabUtility.SaveAsPrefabAsset(go, PrefabPath);
            Object.DestroyImmediate(go);
            AssetDatabase.SaveAssets();
            Debug.Log("[Hollow Tower] Statue Shrine prefab saved: " + PrefabPath);
            EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
        }

        private static void AddLight(Transform parent, string name, Vector3 pos, Color c, float intensity, float range, bool flicker)
        {
            var o = new GameObject(name);
            o.transform.SetParent(parent, false);
            o.transform.localPosition = pos;
            var l = o.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            if (flicker) o.AddComponent<HollowTower.Environment.CandleFlicker>();
        }

        private static Material Statue(Shader lit)
        {
            var mat = Lit(lit, "StatueWoman", "StatueWoman_Albedo", "StatueWoman_Normal", Color.white, 1f);
            var ms = Tex("StatueWoman_MetallicSmoothness", false, false);
            if (ms != null)
            {
                mat.SetTexture("_MetallicGlossMap", ms);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetFloat("_Smoothness", 1f);
                mat.SetFloat("_SmoothnessTextureChannel", 0f);
            }
            return mat;
        }

        private static Material Get(Shader shader, string name)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null) { mat = new Material(shader); AssetDatabase.CreateAsset(mat, path); }
            mat.shader = shader;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material Lit(Shader shader, string name, string albedo, string normal, Color color, float smooth, float tiling = 1f, float normalStrength = 1f)
        {
            var mat = Get(shader, name);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smooth);
            mat.SetFloat("_Metallic", name == "OldMetal" ? 1f : 0f);
            var a = Tex(albedo, false);
            if (a != null) { mat.SetTexture("_BaseMap", a); mat.SetTextureScale("_BaseMap", Vector2.one * tiling); }
            var n = Tex(normal, true);
            if (n != null) { mat.SetTexture("_BumpMap", n); mat.SetFloat("_BumpScale", normalStrength); mat.EnableKeyword("_NORMALMAP"); }
            return mat;
        }

        private static Texture2D Tex(string file, bool isNormal) => Tex(file, isNormal, true);

        private static Texture2D Tex(string file, bool isNormal, bool srgb)
        {
            if (string.IsNullOrEmpty(file)) return null;
            string path = $"{TexDir}/{file}.png";
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return null;
            var want = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (imp.textureType != want || (!isNormal && imp.sRGBTexture != srgb))
            { imp.textureType = want; if (!isNormal) imp.sRGBTexture = srgb; imp.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
