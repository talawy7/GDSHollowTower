// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 18 Dec (Tala: "the enemies are pink" on the second PC): the Skeleton Mega Pack materials there were still the
// pack's original Built-in ones (Standard and the pack's own two-sided / hair shaders), which URP draws pink.
// Unity's "Convert Selected Built-In Materials" turned most into the 2D Sprite-Lit shader (wrong for 3D models).
// Menu: Hollow Tower > Fix Skeleton Materials (URP Lit) rewrites every material in Assets/Skeleton Mega Pack
// as URP/Lit, keeping its textures (albedo, normal, metallic), colour, smoothness and cutout:
//   - "TwoSided"/"DoubleSided"/fur/hair materials render both sides
//   - alpha-tested and alpha-blended cloth -> cutout; fur -> transparent
// Particle materials (the arrow trail) are left alone. Safe to run more than once.
// 18 Dec (fix): some .mat files have a small extra block before the material, so the name is now read from the
//   material block itself; a material left with an empty name gets its file name back
//   (and URP's hidden AssetVersion block inside the file keeps an empty name).

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class SkeletonMaterialFix
    {
        private const string Folder = "Assets/Skeleton Mega Pack";
        private const string Lit = "{fileID: 4800000, guid: 933532a4fcc9baf4fa0491de14d08ed7, type: 3}";
        private static readonly HashSet<string> Convert = new HashSet<string>
        {
            "4e90a8289da1f3943885176e4f83e35c", // 2D Sprite-Lit (from the wrong conversion)
            "20af628b71292ef409ce282a465b065a", // pack's two-sided shader
            "3e40508dba3f0094192305951c10aa1a", // pack's hair shader
            "da6dcf6ba4339a74cb1a3a32360b7264", // pack's double-sided standard
            "0000000000000000f000000000000000:46", // Built-in Standard
        };
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        [MenuItem("Hollow Tower/Fix Skeleton Materials (URP Lit)")]
        public static void Run()
        {
            int done = 0, skipped = 0;
            foreach (string path in Directory.GetFiles(Folder, "*.mat", SearchOption.AllDirectories))
            {
                string s = File.ReadAllText(path);
                var sh = Regex.Match(s, @"m_Shader: \{fileID: (\d+), guid: (\w+)");
                if (!sh.Success) { skipped++; continue; }
                if (s.Contains(Lit)) { if (FixEmptyName(path, s)) done++; else skipped++; continue; }
                string key = sh.Groups[2].Value == "0000000000000000f000000000000000" ? sh.Groups[2].Value + ":" + sh.Groups[1].Value : sh.Groups[2].Value;
                if (!Convert.Contains(key)) { skipped++; continue; }
                File.WriteAllText(path, Build(s).Replace("\r\n", "\n"));
                done++;
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            Debug.Log($"Skeleton materials: {done} set to URP/Lit, {skipped} left as they were.");
        }

        /// <summary>Gives a URP/Lit material with an empty name its file name back (true if changed).</summary>
        private static bool FixEmptyName(string path, string s)
        {
            string fixedText = s;
            // the material block: its name is the file name
            int mat = fixedText.IndexOf("\nMaterial:");
            if (mat >= 0)
            {
                int end = fixedText.IndexOf("\n--- ", mat); if (end < 0) end = fixedText.Length;
                string block = fixedText.Substring(mat, end - mat);
                string good = Regex.Replace(block, @"m_Name: *(?=\r?\n)", "m_Name: " + Path.GetFileNameWithoutExtension(path));
                fixedText = fixedText.Substring(0, mat) + good + fixedText.Substring(end);
            }
            // URP's hidden AssetVersion block keeps an empty name
            int mono = fixedText.IndexOf("\nMonoBehaviour:");
            if (mono >= 0)
            {
                int end = fixedText.IndexOf("\n--- ", mono); if (end < 0) end = fixedText.Length;
                string block = fixedText.Substring(mono, end - mono);
                string good = Regex.Replace(block, @"m_Name: [^\r\n]+", "m_Name: ");
                fixedText = fixedText.Substring(0, mono) + good + fixedText.Substring(end);
            }
            if (fixedText == s) return false;
            File.WriteAllText(path, fixedText);
            return true;
        }

        private static string Build(string s)
        {
            int mat = s.IndexOf("\nMaterial:");
            string name = Regex.Match(mat >= 0 ? s.Substring(mat) : s, @"m_Name: (.*)").Groups[1].Value.Trim();
            var tex = new Dictionary<string, string[]>();
            foreach (Match m in Regex.Matches(s, @"    - (\w+):\r?\n        m_Texture: (\{[^}]*\})\r?\n        m_Scale: (\{[^}]*\})\r?\n        m_Offset: (\{[^}]*\})"))
                tex[m.Groups[1].Value] = new[] { m.Groups[2].Value, m.Groups[3].Value, m.Groups[4].Value };
            var fl = new Dictionary<string, float>();
            foreach (Match m in Regex.Matches(s, @"    - (\w+): (-?[\d.eE+-]+)\r?\n"))
                if (float.TryParse(m.Groups[2].Value, NumberStyles.Float, Inv, out float v)) fl[m.Groups[1].Value] = v;
            var col = new Dictionary<string, string>();
            foreach (Match m in Regex.Matches(s, @"    - (\w+): (\{r:[^}]*\})")) col[m.Groups[1].Value] = m.Groups[2].Value;
            var kwm = Regex.Match(s, @"m_ShaderKeywords:(.*)");
            string kw = kwm.Success ? kwm.Groups[1].Value : Regex.Match(s, @"m_InvalidKeywords:((?:\r?\n  - .*)*)").Groups[1].Value;

            float F(string k, float d) => fl.TryGetValue(k, out float v) ? v : d;
            bool Has(string k) => tex.TryGetValue(k, out var t) && t[0].Contains("guid");
            string[] T(string k) => tex.TryGetValue(k, out var t) ? t : new[] { "{fileID: 0}", "{x: 1, y: 1}", "{x: 0, y: 0}" };

            string low = name.ToLowerInvariant();
            int mode = Mathf.RoundToInt(F("_Mode", 0));
            bool fur = low.Contains("fur");
            bool two = low.Contains("twoside") || low.Contains("doublesided") || fur || low.Contains("hair") || F("_Cull", 2) == 0;
            bool transp = fur && (mode >= 2 || kw.Contains("_ALPHABLEND_ON"));
            bool clip = !transp && (mode >= 1 || kw.Contains("_ALPHATEST_ON") || kw.Contains("_ALPHABLEND_ON"));

            var keys = new List<string>();
            if (Has("_BumpMap")) keys.Add("_NORMALMAP");
            if (Has("_MetallicGlossMap")) keys.Add("_METALLICSPECGLOSSMAP");
            if (Has("_OcclusionMap")) keys.Add("_OCCLUSIONMAP");
            if (clip) keys.Add("_ALPHATEST_ON");
            if (transp) keys.Add("_SURFACE_TYPE_TRANSPARENT");
            string emc = col.TryGetValue("_EmissionColor", out var e) ? e : "{r: 0, g: 0, b: 0, a: 1}";
            if (Has("_EmissionMap") || (kw.Contains("_EMISSION") && !emc.StartsWith("{r: 0, g: 0, b: 0"))) keys.Add("_EMISSION");
            string c = col.TryGetValue("_Color", out var cc) ? cc : "{r: 1, g: 1, b: 1, a: 1}";
            float smooth = Has("_MetallicGlossMap") ? F("_GlossMapScale", 1f) : F("_Glossiness", 0.5f);

            var sb = new StringBuilder();
            sb.Append("%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!21 &2100000\nMaterial:\n  serializedVersion: 8\n");
            sb.Append("  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n");
            sb.Append($"  m_Name: {name}\n  m_Shader: {Lit}\n  m_Parent: {{fileID: 0}}\n  m_ModifiedSerializedProperties: 0\n");
            sb.Append("  m_ValidKeywords:");
            if (keys.Count == 0) sb.Append(" []\n"); else { sb.Append('\n'); foreach (var k in keys) sb.Append($"  - {k}\n"); }
            sb.Append("  m_InvalidKeywords: []\n  m_LightmapFlags: 4\n  m_EnableInstancingVariants: 0\n");
            sb.Append($"  m_DoubleSidedGI: {(two ? 1 : 0)}\n  m_CustomRenderQueue: {(transp ? 3000 : clip ? 2450 : -1)}\n");
            sb.Append($"  stringTagMap:\n    RenderType: {(transp ? "Transparent" : clip ? "TransparentCutout" : "Opaque")}\n");
            sb.Append(transp ? "  disabledShaderPasses:\n  - DepthOnly\n  - SHADOWCASTER\n" : "  disabledShaderPasses: []\n");
            sb.Append("  m_LockedProperties: \n  m_SavedProperties:\n    serializedVersion: 3\n    m_TexEnvs:\n");
            void Tex(string n, string[] t) => sb.Append($"    - {n}:\n        m_Texture: {t[0]}\n        m_Scale: {t[1]}\n        m_Offset: {t[2]}\n");
            Tex("_BaseMap", T("_MainTex")); Tex("_MainTex", T("_MainTex")); Tex("_BumpMap", T("_BumpMap"));
            Tex("_MetallicGlossMap", T("_MetallicGlossMap")); Tex("_OcclusionMap", T("_OcclusionMap")); Tex("_EmissionMap", T("_EmissionMap"));
            foreach (var n in new[] { "_SpecGlossMap", "_ParallaxMap", "_DetailAlbedoMap", "_DetailMask", "_DetailNormalMap" }) Tex(n, T("__none"));
            sb.Append("    m_Ints: []\n    m_Floats:\n");
            void Fl(string n, float v) => sb.Append($"    - {n}: {v.ToString("0.###", Inv)}\n");
            Fl("_AlphaClip", clip ? 1 : 0); Fl("_AlphaToMask", 0); Fl("_Blend", 0); Fl("_BlendModePreserveSpecular", 1);
            Fl("_BumpScale", F("_BumpScale", 1)); Fl("_Cull", two ? 0 : 2); Fl("_Cutoff", F("_Cutoff", 0.5f));
            Fl("_DstBlend", transp ? 10 : 0); Fl("_DstBlendAlpha", transp ? 10 : 0); Fl("_EnvironmentReflections", 1);
            Fl("_Metallic", F("_Metallic", 0)); Fl("_OcclusionStrength", F("_OcclusionStrength", 1)); Fl("_QueueOffset", 0);
            Fl("_ReceiveShadows", 1); Fl("_Smoothness", smooth); Fl("_SmoothnessTextureChannel", 0); Fl("_SpecularHighlights", 1);
            Fl("_SrcBlend", transp ? 5 : 1); Fl("_SrcBlendAlpha", 1); Fl("_Surface", transp ? 1 : 0); Fl("_WorkflowMode", 1); Fl("_ZWrite", transp ? 0 : 1);
            sb.Append($"    m_Colors:\n    - _BaseColor: {c}\n    - _Color: {c}\n    - _EmissionColor: {emc}\n    - _SpecColor: {{r: 0.2, g: 0.2, b: 0.2, a: 1}}\n");
            sb.Append("  m_BuildTextureStacks: []\n  m_AllowLocking: 1\n");
            return sb.ToString();
        }
    }
}
