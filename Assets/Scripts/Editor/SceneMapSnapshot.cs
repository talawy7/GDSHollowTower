// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Hollow Tower > Debug > Save Top View Of Open Scene
// Saves a top-down picture of the open scene to <project>/MapSnapshots/<scene>_top.png
// and a text file with the picture's world bounds and where the key objects are
// (Player, ScribeSpot, RunStart..., spawn points). Used by Claude to place things in a
// designed level. Changes nothing in the scene.

using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowTower.EditorTools
{
    public static class SceneMapSnapshot
    {
        [MenuItem("Hollow Tower/Debug/Save Top View Of Open Scene")]
        public static void Save()
        {
            var scene = SceneManager.GetActiveScene();
            Bounds b = new Bounds();
            bool any = false;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (r.bounds.size.magnitude > 400f) continue; // skip giant ground planes
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) { Debug.LogWarning("[Hollow Tower] Nothing to capture."); return; }

            float size = Mathf.Max(b.size.x, b.size.z) * 0.5f + 2f;
            const int px = 2048;
            var go = new GameObject("__TopViewCam") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = size;
            cam.transform.position = new Vector3(b.center.x, b.max.y + 50f, b.center.z);
            cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f); // +Z up in the picture, +X right
            cam.nearClipPlane = 0.1f; cam.farClipPlane = b.size.y + 200f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.1f, 0.1f, 0.12f);
            var rt = new RenderTexture(px, px, 24);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(px, px, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, px, px), 0, 0); tex.Apply();
            RenderTexture.active = null; cam.targetTexture = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(go);

            string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "MapSnapshots");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, scene.name + "_top.png"), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            var sb = new StringBuilder();
            sb.AppendLine($"scene {scene.name}");
            sb.AppendLine($"picture {px}x{px}, world centre x={b.center.x:F2} z={b.center.z:F2}, half size {size:F2} m (left edge x={b.center.x - size:F2}, top edge z={b.center.z + size:F2})");
            sb.AppendLine($"geometry bounds min {b.min} max {b.max}");
            foreach (var t in Object.FindObjectsByType<Transform>())
            {
                if (t.parent != null && !t.name.Contains("Spawn")) continue; // roots + spawn points
                sb.AppendLine($"{GetPath(t)} | pos {t.position.x:F2} {t.position.y:F2} {t.position.z:F2} | rotY {t.eulerAngles.y:F0}");
            }
            File.WriteAllText(Path.Combine(dir, scene.name + "_objects.txt"), sb.ToString());
            Debug.Log("[Hollow Tower] Saved top view to " + dir);
        }

        private static string GetPath(Transform t) => t.parent == null ? t.name : GetPath(t.parent) + "/" + t.name;
    }
}
