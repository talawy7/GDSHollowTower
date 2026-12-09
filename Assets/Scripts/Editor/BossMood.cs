// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 10 Dec: Hollow Tower > Boss: Dark Blue Look (Tala: "make this level dark blue", and the fire torches should
// look like the ground).
//   - Fog, ambient light and camera background become dark blue.
//   - The abyss (from "Boss: Fog And Abyss") turns blue: lights, embers, mist, glow and haze. Its materials
//     are copied to Art/Environment/Abyss/Boss first, so Floor 3 keeps its red-purple look.
//   - Tala's painted abyss gets a blue copy (AbyssBackdrop_Blue.png) used only here.
//   - The stone of the Fire Pillars in this scene uses the plaza's ground texture (CircleFloor); copper and
//     fire stay. Only this scene's pillars change, not the Fire Pillar prefab.
// Run it after "Boss: Fog And Abyss" (run again after rebuilding the abyss). Ctrl+Z undoes it.

using System.Collections.Generic;
using System.IO;
using HollowTower.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class BossMood
    {
        private const string Dir = "Assets/Art/Environment/Abyss/Boss";
        private static readonly Color Fog = new Color(0.04f, 0.07f, 0.16f);
        private static readonly Color Ambient = new Color(0.24f, 0.32f, 0.52f);
        private static readonly Color Blue = new Color(0.25f, 0.5f, 1f);
        private const float BlueHue = 0.62f;

        [MenuItem("Hollow Tower/Boss: Dark Blue Look")]
        public static void Apply()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "Boss") { Debug.LogWarning("[Hollow Tower] Open the Boss scene first."); return; }
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Art/Environment/Abyss", "Boss");
            Undo.SetCurrentGroupName("Boss dark blue");
            int group = Undo.GetCurrentGroup();
            var report = new List<string>();

            // 1. Fog and light.
            var getter = typeof(RenderSettings).GetMethod("GetRenderSettings", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var rs = getter != null ? (Object)getter.Invoke(null, null) : null;
            if (rs != null) Undo.RecordObject(rs, "Fog");
            RenderSettings.fog = true;
            RenderSettings.fogColor = Fog;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Ambient;
            var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            if (cam != null) { Undo.RecordObject(cam, "Background"); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Fog * 0.7f; }
            foreach (var l in Object.FindObjectsByType<Light>())
                if (l.type == LightType.Directional) { Undo.RecordObject(l, "Sun"); l.color = new Color(0.6f, 0.7f, 1f); }
            report.Add("dark blue fog and light");

            // 2. The abyss.
            var abyss = GameObject.Find("Abyss (outside the map)");
            if (abyss != null)
            {
                var copies = new Dictionary<Material, Material>();
                Material Blueify(Material m)
                {
                    if (m == null) return null;
                    if (m.name.EndsWith("_Blue")) return m;
                    if (copies.TryGetValue(m, out var c)) return c;
                    string path = $"{Dir}/{m.name}_Blue.mat";
                    c = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (c == null) { c = new Material(m); AssetDatabase.CreateAsset(c, path); }
                    else c.CopyPropertiesFromMaterial(m);
                    foreach (var prop in new[] { "_BaseColor", "_Color", "_EmissionColor", "_TintColor" })
                        if (c.HasProperty(prop)) c.SetColor(prop, ToBlue(c.GetColor(prop)));
                    EditorUtility.SetDirty(c);
                    copies[m] = c;
                    return c;
                }
                foreach (var r in abyss.GetComponentsInChildren<Renderer>(true))
                {
                    var mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++) { var b = Blueify(mats[i]); if (b != mats[i]) { mats[i] = b; changed = true; } }
                    if (changed) { Undo.RecordObject(r, "Blue abyss"); r.sharedMaterials = mats; }
                }
                foreach (var l in abyss.GetComponentsInChildren<Light>(true)) { Undo.RecordObject(l, "Blue light"); l.color = Blue; }
                foreach (var ps in abyss.GetComponentsInChildren<ParticleSystem>(true))
                {
                    Undo.RecordObject(ps, "Blue particles");
                    var main = ps.main;
                    var sc = main.startColor;
                    if (sc.mode == ParticleSystemGradientMode.TwoColors) main.startColor = new ParticleSystem.MinMaxGradient(ToBlue(sc.colorMin), ToBlue(sc.colorMax));
                    else main.startColor = ToBlue(sc.color);
                    EditorUtility.SetDirty(ps);
                }

                // Tala's painting, turned blue (a copy; the original stays for Floor 3).
                var backdrop = abyss.GetComponent<AbyssBackdrop>();
                if (backdrop != null && backdrop.picture != null)
                {
                    var blue = BluePainting(backdrop.picture);
                    if (blue != null) { Undo.RecordObject(backdrop, "Blue painting"); backdrop.picture = blue; backdrop.tint = Color.white; }
                }
                report.Add($"blue abyss ({copies.Count} materials copied)");
            }
            else report.Add("no abyss yet (run Boss: Fog And Abyss first)");

            // 3. Fire Pillars: stone like the ground.
            var ground = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Environment/StarCircle/CircleFloor.mat");
            int pillars = 0;
            if (ground != null)
                foreach (var r in Object.FindObjectsByType<Renderer>())
                {
                    var mats = r.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                        if (mats[i] != null && mats[i].name == "PillarStone") { mats[i] = ground; changed = true; }
                    if (changed) { Undo.RecordObject(r, "Pillar stone"); r.sharedMaterials = mats; pillars++; }
                }
            report.Add($"{pillars} fire pillars now use the ground stone");

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Hollow Tower] Boss: " + string.Join(", ", report) + ". Press Ctrl+S to keep it.");
        }

        /// <summary>Same brightness and alpha, but blue.</summary>
        private static Color ToBlue(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            var b = Color.HSVToRGB(BlueHue + (h - 0.5f) * 0.04f, Mathf.Max(s, 0.35f), v, true);
            b.a = c.a;
            return b;
        }

        private static Texture2D BluePainting(Texture2D src)
        {
            string srcPath = AssetDatabase.GetAssetPath(src);
            if (string.IsNullOrEmpty(srcPath) || srcPath.EndsWith("_Blue.png")) return src;
            string outPath = Path.ChangeExtension(srcPath, null) + "_Blue.png";
            if (!File.Exists(outPath))
            {
                var tex = new Texture2D(2, 2);
                tex.LoadImage(File.ReadAllBytes(srcPath));
                var px = tex.GetPixels32();
                for (int i = 0; i < px.Length; i++)
                {
                    Color c = px[i];
                    Color.RGBToHSV(c, out float h, out float s, out float v);
                    // purple stays (shifted a bit), reds and oranges become deep blue
                    float nh = BlueHue + Mathf.Sin(h * Mathf.PI * 2f) * 0.04f;
                    Color o = Color.HSVToRGB(nh, s * 0.9f, v * 0.85f);
                    o.a = c.a;
                    px[i] = o;
                }
                tex.SetPixels32(px);
                File.WriteAllBytes(outPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(outPath);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }
    }
}
