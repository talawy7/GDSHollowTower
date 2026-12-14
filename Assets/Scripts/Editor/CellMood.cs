// AI-assisted: Claude (Anthropic) wrote this script.
// Team changes: (none yet)
// 14 Dec (Tala: "add abyss fog to the Cell ... red, let it be red"):
//   Hollow Tower > Cell: Red Abyss And Fog (Open Scene)
//   Builds the abyss around and under the Cell (same builder as the floors: ruins, depth layers, glow), coloured
//   dark red (red copies of its materials in Art/Environment/Abyss/Cell; the floors keep theirs), and a thin red fog.
//   The room is not changed: the ambient light stays as it was, and anything the builder would hide (the old
//   test floor) is shown again. Ctrl+Z undoes it; save with Ctrl+S if you like it.

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class CellMood
    {
        private const string Dir = "Assets/Art/Environment/Abyss/Cell";
        private static readonly Color Fog = new Color(0.16f, 0.03f, 0.04f);
        private static readonly Color Glow = new Color(1f, 0.18f, 0.12f), Glow2 = new Color(0.85f, 0.08f, 0.2f);
        private const float RedHue = 0.99f, RedHue2 = 0.95f;

        [MenuItem("Hollow Tower/Cell: Red Abyss And Fog (Open Scene)")]
        public static void Run()
        {
            var player = Object.FindAnyObjectByType<HollowTower.Player.PlayerController>();
            if (player == null) { Debug.Log("[Hollow Tower] Open the Cell first (no Player found)."); return; }
            Vector3 p = player.transform.position;

            // The room: every solid collider near the player.
            Bounds area = new Bounds(p, Vector3.one);
            foreach (var c in Object.FindObjectsByType<Collider>())
                if (!c.isTrigger && Vector3.Distance(c.bounds.center, p) < 60f) area.Encapsulate(c.bounds);

            Undo.SetCurrentGroupName("Cell red abyss and fog");
            int group = Undo.GetCurrentGroup();

            // Keep the room's own light and anything visible.
            var ambientMode = RenderSettings.ambientMode;
            var ambientLight = RenderSettings.ambientLight;
            var visible = new List<Renderer>();
            var level = GameObject.Find("Level (design here)");
            if (level != null) foreach (var r in level.GetComponentsInChildren<Renderer>()) if (r.enabled) visible.Add(r);

            FloorAtmosphere.BuildAbyssAround(area, p.y, Fog, ambientLight, out GameObject abyss);

            RenderSettings.ambientMode = ambientMode;
            RenderSettings.ambientLight = ambientLight;
            RenderSettings.fogDensity = 0.012f; // thinner than the floors: the room stays clear
            foreach (var r in visible) if (r != null && !r.enabled) { Undo.RecordObject(r, "Keep room"); r.enabled = true; }

            int mats = abyss != null ? Redden(abyss) : 0;
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log($"[Hollow Tower] Cell: red abyss around the room ({area.size.x:0} x {area.size.z:0} m) and thin red fog, {mats} abyss materials made red. The room itself is unchanged. Ctrl+Z undoes it; Ctrl+S keeps it.");
        }

        private static int Redden(GameObject abyss)
        {
            if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Art/Environment/Abyss", "Cell");
            var copies = new Dictionary<Material, Material>();
            Material ToRed(Material m)
            {
                if (m == null || m.name.EndsWith("_Red")) return m;
                if (copies.TryGetValue(m, out var c)) return c;
                string path = $"{Dir}/{m.name}_Red.mat";
                c = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (c == null) { c = new Material(m); AssetDatabase.CreateAsset(c, path); }
                else c.CopyPropertiesFromMaterial(m);
                foreach (var prop in new[] { "_BaseColor", "_Color", "_EmissionColor", "_TintColor" })
                    if (c.HasProperty(prop)) c.SetColor(prop, Hue(c.GetColor(prop), RedHue));
                EditorUtility.SetDirty(c);
                copies[m] = c;
                return c;
            }
            foreach (var r in abyss.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++) { var g = ToRed(mats[i]); if (g != mats[i]) { mats[i] = g; changed = true; } }
                if (changed) { Undo.RecordObject(r, "Red abyss"); r.sharedMaterials = mats; }
            }
            int k = 0;
            foreach (var l in abyss.GetComponentsInChildren<Light>(true)) { Undo.RecordObject(l, "Red light"); l.color = k++ % 2 == 0 ? Glow : Glow2; }
            k = 0;
            foreach (var ps in abyss.GetComponentsInChildren<ParticleSystem>(true))
            {
                Undo.RecordObject(ps, "Red particles");
                float hue = k++ % 3 == 2 ? RedHue2 : RedHue;
                var main = ps.main;
                var sc = main.startColor;
                if (sc.mode == ParticleSystemGradientMode.TwoColors) main.startColor = new ParticleSystem.MinMaxGradient(Hue(sc.colorMin, hue), Hue(sc.colorMax, hue));
                else main.startColor = Hue(sc.color, hue);
                EditorUtility.SetDirty(ps);
            }
            return copies.Count;
        }

        /// <summary>Same brightness and alpha, new hue (HDR colours keep their intensity).</summary>
        private static Color Hue(Color c, float hue)
        {
            float max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            float scale = max > 1f ? max : 1f;
            Color.RGBToHSV(c / scale, out _, out float s, out float v);
            var o = Color.HSVToRGB(hue, Mathf.Max(s, 0.55f), v) * scale;
            o.a = c.a;
            return o;
        }
    }
}
