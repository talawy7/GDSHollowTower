// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// EDITOR ONLY. Makes a window version of a wall model by cutting a hole through its mesh.
//   Hollow Tower > Make Window Wall (Wall_Preset_02)
//   Hollow Tower > Make Window Version of Selected Wall   (select a wall prefab in the Project first)
// Creates in Assets/Prefabs/Walls:
//   <Wall>_Window        open window
//   <Wall>_Window_Bars   same with iron prison bars
// The original prefab is not changed. Window size: change the numbers below and run it again.
// The wall must face along Z (like the Multistory Dungeons walls).

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class WindowWallMaker
    {
        // Window size as a part of the wall (0-1).
        private const float WindowWidth = 0.38f;   // of the wall width
        private const float WindowHeight = 0.36f;  // of the wall height
        private const float WindowBottom = 0.30f;  // sill height, of the wall height
        private const int BarCount = 4;
        private const string OutDir = "Assets/Prefabs/Walls";
        private const string DefaultWall = "Assets/Multistory Dungeons 2/Prefabs/Walls And Arches/Wall_Preset_02.prefab";

        [MenuItem("Hollow Tower/Make Window Wall (Wall_Preset_02)")]
        public static void MakeDefault()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(DefaultWall);
            if (prefab == null) { Debug.LogError("[Hollow Tower] Can't find " + DefaultWall); return; }
            Make(prefab);
        }

        [MenuItem("Hollow Tower/Make Window Version of Selected Wall")]
        public static void MakeSelected()
        {
            var prefab = Selection.activeObject as GameObject;
            if (prefab == null || !AssetDatabase.Contains(prefab))
            {
                EditorUtility.DisplayDialog("Make window wall", "Select a wall prefab in the Project window first.", "OK");
                return;
            }
            Make(prefab);
        }

        private static void Make(GameObject prefab)
        {
            var mf = prefab.GetComponentInChildren<MeshFilter>();
            var mr = prefab.GetComponentInChildren<MeshRenderer>();
            if (mf == null || mf.sharedMesh == null || mr == null) { Debug.LogError("[Hollow Tower] The prefab has no mesh."); return; }

            var src = mf.sharedMesh;
            EnsureReadable(src);

            var b = src.bounds;
            var hole = new Rect(
                b.center.x - b.size.x * WindowWidth * 0.5f,
                b.min.y + b.size.y * WindowBottom,
                b.size.x * WindowWidth,
                b.size.y * WindowHeight);

            var mesh = CutHole(src, hole, b.min.z, b.max.z);
            mesh.name = prefab.name + "_Window";

            if (!AssetDatabase.IsValidFolder(OutDir))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
                AssetDatabase.CreateFolder("Assets/Prefabs", "Walls");
            }
            string meshPath = $"{OutDir}/{prefab.name}_Window_Mesh.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing != null) { EditorUtility.CopySerialized(mesh, existing); mesh = existing; }
            else AssetDatabase.CreateAsset(mesh, meshPath);

            var barMat = BarMaterial();
            SavePrefab(prefab, mf, mr, mesh, hole, b, false, null);
            SavePrefab(prefab, mf, mr, mesh, hole, b, true, barMat);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Hollow Tower] Made {prefab.name}_Window and {prefab.name}_Window_Bars in {OutDir}.");
            EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<GameObject>($"{OutDir}/{prefab.name}_Window.prefab"));
        }

        private static void SavePrefab(GameObject srcPrefab, MeshFilter srcMf, MeshRenderer srcMr, Mesh mesh, Rect hole, Bounds b, bool bars, Material barMat)
        {
            string name = srcPrefab.name + (bars ? "_Window_Bars" : "_Window");
            var go = new GameObject(name);
            go.isStatic = true;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = srcMr.sharedMaterials;

            // Colliders: the wall around the window is solid; the opening itself also blocks
            // walking (you shouldn't walk through a window), but not the camera view.
            var col = go.AddComponent<BoxCollider>();
            var srcCol = srcPrefab.GetComponentInChildren<BoxCollider>();
            if (srcCol != null) { col.center = srcCol.center; col.size = srcCol.size; }
            else { col.center = b.center; col.size = b.size; }

            if (bars)
            {
                var holder = new GameObject("Bars");
                holder.transform.SetParent(go.transform, false);
                float z = b.center.z;
                float r = Mathf.Min(hole.width, hole.height) * 0.03f;
                for (int i = 0; i < BarCount; i++)
                {
                    float x = hole.xMin + hole.width * (i + 1) / (BarCount + 1);
                    Bar(holder.transform, new Vector3(x, hole.center.y, z), new Vector3(r * 2f, hole.height * 0.5f, r * 2f), Quaternion.identity, barMat);
                }
                // Two cross bars.
                for (int i = 1; i <= 2; i++)
                {
                    float y = hole.yMin + hole.height * i / 3f;
                    Bar(holder.transform, new Vector3(hole.center.x, y, z), new Vector3(r * 1.8f, hole.width * 0.5f, r * 1.8f), Quaternion.Euler(0, 0, 90), barMat);
                }
            }

            string path = $"{OutDir}/{name}.prefab";
            PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
        }

        private static void Bar(Transform parent, Vector3 pos, Vector3 scale, Quaternion rot, Material mat)
        {
            var bar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(bar.GetComponent<Collider>());
            bar.name = "Bar";
            bar.transform.SetParent(parent, false);
            bar.transform.localPosition = pos;
            bar.transform.localRotation = rot;
            bar.transform.localScale = scale;
            bar.GetComponent<MeshRenderer>().sharedMaterial = mat;
            bar.isStatic = true;
        }

        private static Material BarMaterial()
        {
            string path = $"{OutDir}/WindowBars_Iron.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            mat = new Material(shader) { name = "WindowBars_Iron" };
            mat.color = new Color(0.16f, 0.14f, 0.15f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.35f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.8f);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void EnsureReadable(Mesh mesh)
        {
            if (mesh.isReadable) return;
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(mesh)) as ModelImporter;
            if (importer != null && !importer.isReadable)
            {
                importer.isReadable = true;
                importer.SaveAndReimport();
            }
        }

        // ------------------------------------------------------------------
        // Mesh cutting: every triangle is clipped against the window rectangle
        // (looking along Z). Pieces outside the hole are kept, pieces inside removed.
        // Then 4 inner faces (sill, top, sides) close the hole through the wall.
        // ------------------------------------------------------------------

        private struct V
        {
            public Vector3 p, n;
            public Vector2 uv;
            public static V Lerp(V a, V b, float t) => new V
            {
                p = Vector3.Lerp(a.p, b.p, t),
                n = Vector3.Lerp(a.n, b.n, t).normalized,
                uv = Vector2.Lerp(a.uv, b.uv, t),
            };
        }

        private static Mesh CutHole(Mesh src, Rect hole, float zMin, float zMax)
        {
            var verts = src.vertices;
            var norms = src.normals;
            var uvs = src.uv;
            bool hasN = norms != null && norms.Length == verts.Length;
            bool hasUV = uvs != null && uvs.Length == verts.Length;

            var outV = new List<Vector3>();
            var outN = new List<Vector3>();
            var outUV = new List<Vector2>();
            var subTris = new List<List<int>>();

            for (int sm = 0; sm < src.subMeshCount; sm++)
            {
                var tris = src.GetTriangles(sm);
                var list = new List<int>();
                for (int t = 0; t < tris.Length; t += 3)
                {
                    var tri = new V[3];
                    for (int k = 0; k < 3; k++)
                    {
                        int i = tris[t + k];
                        tri[k] = new V { p = verts[i], n = hasN ? norms[i] : Vector3.forward, uv = hasUV ? uvs[i] : Vector2.zero };
                    }
                    foreach (var poly in OutsidePieces(tri, hole)) AddFan(poly, outV, outN, outUV, list);
                }
                subTris.Add(list);
            }

            // Inner faces of the opening (use the wall's own texture from near the hole).
            var revealUV = NearestUV(verts, uvs, hasUV, new Vector2(hole.center.x, hole.yMin));
            var list0 = subTris[0];
            float x0 = hole.xMin, x1 = hole.xMax, y0 = hole.yMin, y1 = hole.yMax;
            Quad(outV, outN, outUV, list0, new Vector3(x0, y0, zMin), new Vector3(x1, y0, zMin), new Vector3(x1, y0, zMax), new Vector3(x0, y0, zMax), Vector3.up, revealUV);    // sill
            Quad(outV, outN, outUV, list0, new Vector3(x0, y1, zMax), new Vector3(x1, y1, zMax), new Vector3(x1, y1, zMin), new Vector3(x0, y1, zMin), Vector3.down, revealUV);  // top
            Quad(outV, outN, outUV, list0, new Vector3(x0, y0, zMax), new Vector3(x0, y1, zMax), new Vector3(x0, y1, zMin), new Vector3(x0, y0, zMin), Vector3.right, revealUV); // left side
            Quad(outV, outN, outUV, list0, new Vector3(x1, y0, zMin), new Vector3(x1, y1, zMin), new Vector3(x1, y1, zMax), new Vector3(x1, y0, zMax), Vector3.left, revealUV);  // right side

            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(outV);
            mesh.SetNormals(outN);
            mesh.SetUVs(0, outUV);
            mesh.subMeshCount = subTris.Count;
            for (int i = 0; i < subTris.Count; i++) mesh.SetTriangles(subTris[i], i);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        /// <summary>The parts of a triangle outside the rectangle (in XY), as convex polygons.</summary>
        private static IEnumerable<List<V>> OutsidePieces(V[] tri, Rect r)
        {
            // Quick tests.
            float minX = Mathf.Min(tri[0].p.x, tri[1].p.x, tri[2].p.x), maxX = Mathf.Max(tri[0].p.x, tri[1].p.x, tri[2].p.x);
            float minY = Mathf.Min(tri[0].p.y, tri[1].p.y, tri[2].p.y), maxY = Mathf.Max(tri[0].p.y, tri[1].p.y, tri[2].p.y);
            if (maxX <= r.xMin || minX >= r.xMax || maxY <= r.yMin || minY >= r.yMax)
            {
                yield return new List<V>(tri);
                yield break;
            }
            if (minX >= r.xMin && maxX <= r.xMax && minY >= r.yMin && maxY <= r.yMax) yield break; // fully inside: removed

            // Triangles seen edge-on (side faces): keep or drop by their center.
            Vector2 a = tri[0].p, b2 = tri[1].p, c = tri[2].p;
            float area = Mathf.Abs((b2.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b2.y - a.y));
            if (area < 1e-6f)
            {
                var center = (tri[0].p + tri[1].p + tri[2].p) / 3f;
                if (!r.Contains(new Vector2(center.x, center.y))) yield return new List<V>(tri);
                yield break;
            }

            // outside = left strip | right strip | below (middle) | above (middle)
            var poly = new List<V>(tri);
            var left = Clip(poly, 0, r.xMin, keepLess: true);
            if (left.Count >= 3) yield return left;
            var right = Clip(poly, 0, r.xMax, keepLess: false);
            if (right.Count >= 3) yield return right;
            var middle = Clip(Clip(poly, 0, r.xMin, keepLess: false), 0, r.xMax, keepLess: true);
            var below = Clip(middle, 1, r.yMin, keepLess: true);
            if (below.Count >= 3) yield return below;
            var above = Clip(middle, 1, r.yMax, keepLess: false);
            if (above.Count >= 3) yield return above;
        }

        /// <summary>Sutherland–Hodgman clip against x or y = value.</summary>
        private static List<V> Clip(List<V> poly, int axis, float value, bool keepLess)
        {
            var result = new List<V>();
            if (poly.Count == 0) return result;
            for (int i = 0; i < poly.Count; i++)
            {
                var cur = poly[i];
                var prev = poly[(i + poly.Count - 1) % poly.Count];
                float cv = axis == 0 ? cur.p.x : cur.p.y;
                float pv = axis == 0 ? prev.p.x : prev.p.y;
                bool cIn = keepLess ? cv <= value : cv >= value;
                bool pIn = keepLess ? pv <= value : pv >= value;
                if (cIn)
                {
                    if (!pIn) result.Add(V.Lerp(prev, cur, (value - pv) / (cv - pv)));
                    result.Add(cur);
                }
                else if (pIn) result.Add(V.Lerp(prev, cur, (value - pv) / (cv - pv)));
            }
            return result;
        }

        private static void AddFan(List<V> poly, List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> tris)
        {
            int start = v.Count;
            foreach (var p in poly) { v.Add(p.p); n.Add(p.n); uv.Add(p.uv); }
            for (int i = 1; i < poly.Count - 1; i++) { tris.Add(start); tris.Add(start + i); tris.Add(start + i + 1); }
        }

        private static void Quad(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> tris,
                                 Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector2 baseUV)
        {
            int s = v.Count;
            v.Add(a); v.Add(b); v.Add(c); v.Add(d);
            for (int i = 0; i < 4; i++) n.Add(normal);
            // Small UV patch around a texture spot from the wall itself, so the color matches.
            const float k = 0.01f;
            uv.Add(baseUV); uv.Add(baseUV + new Vector2(k, 0)); uv.Add(baseUV + new Vector2(k, k)); uv.Add(baseUV + new Vector2(0, k));
            // Both windings so the faces show from either side (cheap and safe for a cutout).
            tris.Add(s); tris.Add(s + 1); tris.Add(s + 2); tris.Add(s); tris.Add(s + 2); tris.Add(s + 3);
            tris.Add(s); tris.Add(s + 2); tris.Add(s + 1); tris.Add(s); tris.Add(s + 3); tris.Add(s + 2);
        }

        private static Vector2 NearestUV(Vector3[] verts, Vector2[] uvs, bool hasUV, Vector2 xy)
        {
            if (!hasUV) return Vector2.zero;
            float best = float.MaxValue;
            Vector2 result = uvs[0];
            for (int i = 0; i < verts.Length; i++)
            {
                float d = (new Vector2(verts[i].x, verts[i].y) - xy).sqrMagnitude;
                if (d < best) { best = d; result = uvs[i]; }
            }
            return result;
        }
    }
}
