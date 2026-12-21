// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 18 Dec (Tala: "in the floors where there is a hole make light come from there"): light rising out of the holes.
// 18 Dec (later, Tala: "you don't have to do it with code, do it with the engine, I said you add light"): this is
//   now only an EDITOR tool - nothing is made while the game runs. Menu:
//   Hollow Tower > Add Hole Lights (Floor 1, 2, 4)
//   opens Floor1, Floor2 and Floor4, finds the holes (and pits) in the floor and the empty space past the open
//   edges, and places real Point Light objects there in each floor's fog colour, under one parent object
//   "Hole Lights" (move, delete or edit any of them in the Inspector), then saves those scenes.
//   Running it again replaces the old "Hole Lights" of those floors.
//   How holes are found: the level is sampled on a 1 m grid with rays from above; the main floor height is the
//   most common ground height; a spot with no ground, or ground more than 1 m lower, is empty. Empty spots with
//   floor around them on most sides are holes (joined into one light per hole); empty spots 1-3 m past an open
//   edge get a light about every 10 m.
// 18 Dec (fix: the cross pit on Floor 1 was missed): holes are found from what you SEE, not from the colliders
//   (Floor 1 has an invisible collider floor over its pit). The tool makes temporary hidden copies of every
//   visible opaque mesh (layer 31, never saved), casts its rays against those only, then deletes them.
// 18 Dec (Tala: brighter): the light colour is the fog's hue at full brightness, intensity 3.5 (was 2.2).

#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HollowTower.Run
{
    public static class AbyssHoleLight
    {
        private static readonly string[] Floors =
        {
            "Assets/LevelScenes/Run/Floor1.unity",
            "Assets/LevelScenes/Run/Floor2.unity",
            "Assets/LevelScenes/Run/Floor4.unity",
        };
        private const string ParentName = "Hole Lights";
        private const float Step = 1f;
        private const int MaxHoles = 10, MaxEdge = 14;
        private const float EdgeSpacing = 10f;
        private static readonly Color Fallback = new Color(0.72f, 0.55f, 1f);

        [MenuItem("Hollow Tower/Add Hole Lights (Floor 1, 2, 4)")]
        public static void AddToFloors()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Stop Play mode first, then run Add Hole Lights."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string back = SceneManager.GetActiveScene().path;
            var report = new List<string>();
            foreach (string path in Floors)
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                int n = Place(scene, out int holes, out int edges);
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                report.Add($"{scene.name}: {n} lights ({holes} in holes, {edges} along empty edges)");
            }
            if (!string.IsNullOrEmpty(back)) EditorSceneManager.OpenScene(back, OpenSceneMode.Single);
            Debug.Log("Hole Lights added - " + string.Join(" | ", report));
        }

        private static int Place(Scene scene, out int holeCount, out int edgeCount)
        {
            holeCount = edgeCount = 0;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == ParentName) Object.DestroyImmediate(root);

            // temporary hidden copies of the visible opaque meshes, to cast rays at what you see
            var temps = new List<GameObject>();
            bool any = false; var b = new Bounds();
            foreach (var mr in Object.FindObjectsByType<MeshRenderer>())
            {
                if (!mr.enabled || !mr.gameObject.activeInHierarchy || mr.gameObject.scene != scene) continue;
                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                var mat = mr.sharedMaterial;
                if (mat == null || mat.renderQueue >= 2500) continue; // skip fog layers, glows, glass
                var t = new GameObject("_hole_probe") { hideFlags = HideFlags.HideAndDontSave, layer = 31 };
                t.transform.SetPositionAndRotation(mr.transform.position, mr.transform.rotation);
                t.transform.localScale = mr.transform.lossyScale;
                t.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                temps.Add(t);
                if (!any) { b = mr.bounds; any = true; } else b.Encapsulate(mr.bounds);
            }
            try
            {
                Physics.SyncTransforms();
                return Scan(scene, b, any, out holeCount, out edgeCount);
            }
            finally
            {
                foreach (var t in temps) if (t != null) Object.DestroyImmediate(t);
            }
        }

        private static int Scan(Scene scene, Bounds b, bool any, out int holeCount, out int edgeCount)
        {
            holeCount = edgeCount = 0;
            if (!any) return 0;
            if (b.size.x > 500f || b.size.z > 500f) b = new Bounds(b.center, new Vector3(Mathf.Min(b.size.x, 500f), b.size.y, Mathf.Min(b.size.z, 500f)));

            int nx = Mathf.CeilToInt(b.size.x / Step) + 1, nz = Mathf.CeilToInt(b.size.z / Step) + 1;
            var groundY = new float[nx, nz];
            var hasGround = new bool[nx, nz];
            int mask = 1 << 31; // only the temporary copies of what you see
            float top = b.max.y + 5f;
            var counts = new Dictionary<int, int>();
            for (int ix = 0; ix < nx; ix++)
                for (int iz = 0; iz < nz; iz++)
                {
                    var o = new Vector3(b.min.x + ix * Step, top, b.min.z + iz * Step);
                    if (Physics.Raycast(o, Vector3.down, out var h, b.size.y + 80f, mask, QueryTriggerInteraction.Ignore))
                    {
                        hasGround[ix, iz] = true; groundY[ix, iz] = h.point.y;
                        int k = Mathf.RoundToInt(h.point.y * 2f); counts[k] = counts.TryGetValue(k, out int m) ? m + 1 : 1;
                    }
                }
            int best = 0, bestN = -1;
            foreach (var kv in counts) if (kv.Value > bestN) { best = kv.Key; bestN = kv.Value; }
            float floorY = best * 0.5f;

            // walkable / empty (from just above the floor, so roofs and beams don't count)
            var walk = new bool[nx, nz];
            var empty = new bool[nx, nz];
            for (int ix = 0; ix < nx; ix++)
                for (int iz = 0; iz < nz; iz++)
                {
                    var o = new Vector3(b.min.x + ix * Step, floorY + 2.5f, b.min.z + iz * Step);
                    bool hit = Physics.Raycast(o, Vector3.down, out var h, 80f, mask, QueryTriggerInteraction.Ignore);
                    if (!hit || h.point.y < floorY - 1f) empty[ix, iz] = true;
                    else if (Mathf.Abs(h.point.y - floorY) <= 0.7f) walk[ix, iz] = true;
                }

            // distance (in cells) from walkable floor
            var dist = new int[nx, nz];
            var q = new Queue<Vector2Int>();
            for (int ix = 0; ix < nx; ix++)
                for (int iz = 0; iz < nz; iz++)
                {
                    dist[ix, iz] = walk[ix, iz] ? 0 : int.MaxValue;
                    if (walk[ix, iz]) q.Enqueue(new Vector2Int(ix, iz));
                }
            var four = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
            while (q.Count > 0)
            {
                var c = q.Dequeue(); int d = dist[c.x, c.y] + 1;
                if (d > 6) continue;
                foreach (var f in four)
                {
                    int x = c.x + f.x, z = c.y + f.y;
                    if (x < 0 || z < 0 || x >= nx || z >= nz || dist[x, z] <= d) continue;
                    dist[x, z] = d; q.Enqueue(new Vector2Int(x, z));
                }
            }

            // holes: empty, near floor, with floor around on most sides
            var eight = new[] { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
                                new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1) };
            var inner = new bool[nx, nz];
            var edge = new bool[nx, nz];
            for (int ix = 0; ix < nx; ix++)
                for (int iz = 0; iz < nz; iz++)
                {
                    if (!empty[ix, iz] || dist[ix, iz] > 6) continue;
                    int sides = 0;
                    foreach (var d in eight)
                        for (int k = 1; k <= 10; k++)
                        {
                            int x = ix + d.x * k, z = iz + d.y * k;
                            if (x < 0 || z < 0 || x >= nx || z >= nz) break;
                            if (walk[x, z]) { sides++; break; }
                        }
                    if (sides >= 6) inner[ix, iz] = true;
                    else if (dist[ix, iz] >= 1 && dist[ix, iz] <= 3) edge[ix, iz] = true;
                }

            var found = new List<(Vector3 c, float size, int n)>();
            var seen = new bool[nx, nz];
            for (int ix = 0; ix < nx; ix++)
                for (int iz = 0; iz < nz; iz++)
                {
                    if (!inner[ix, iz] || seen[ix, iz]) continue;
                    seen[ix, iz] = true; q.Enqueue(new Vector2Int(ix, iz));
                    Vector3 sum = Vector3.zero; int n = 0, x0 = ix, x1 = ix, z0 = iz, z1 = iz;
                    while (q.Count > 0)
                    {
                        var c = q.Dequeue(); n++;
                        sum += new Vector3(b.min.x + c.x * Step, floorY, b.min.z + c.y * Step);
                        x0 = Mathf.Min(x0, c.x); x1 = Mathf.Max(x1, c.x); z0 = Mathf.Min(z0, c.y); z1 = Mathf.Max(z1, c.y);
                        foreach (var f in four)
                        {
                            int x = c.x + f.x, z = c.y + f.y;
                            if (x < 0 || z < 0 || x >= nx || z >= nz || seen[x, z] || !inner[x, z]) continue;
                            seen[x, z] = true; q.Enqueue(new Vector2Int(x, z));
                        }
                    }
                    if (n >= 2) found.Add((sum / n, Mathf.Max(x1 - x0 + 1, z1 - z0 + 1) * Step, n));
                }
            found.Sort((a, c) => c.n.CompareTo(a.n));

            Color col = RenderSettings.fog ? RenderSettings.fogColor : Fallback;
            // 18 Dec (Tala: brighter): same hue as the fog, but at full brightness
            Color.RGBToHSV(col, out float hue, out float sat, out float val);
            col = Color.HSVToRGB(hue, Mathf.Min(sat, 0.75f), 1f);

            var parent = new GameObject(ParentName);
            SceneManager.MoveGameObjectToScene(parent, scene);
            var used = new List<Vector3>();
            for (int i = 0; i < found.Count && holeCount < MaxHoles; i++)
            {
                MakeLight(parent.transform, "Hole Light " + (holeCount + 1), found[i].c, found[i].size, col);
                used.Add(found[i].c); holeCount++;
            }
            for (int ix = 0; ix < nx && edgeCount < MaxEdge; ix++)
                for (int iz = 0; iz < nz && edgeCount < MaxEdge; iz++)
                {
                    if (!edge[ix, iz]) continue;
                    var p = new Vector3(b.min.x + ix * Step, floorY, b.min.z + iz * Step);
                    bool near = false;
                    foreach (var u in used) if ((u - p).sqrMagnitude < EdgeSpacing * EdgeSpacing) { near = true; break; }
                    if (near) continue;
                    MakeLight(parent.transform, "Edge Light " + (edgeCount + 1), p, 3f, col);
                    used.Add(p); edgeCount++;
                }
            return holeCount + edgeCount;
        }

        /// <summary>A soft point light just under the floor, shining up out of the empty space.</summary>
        private static void MakeLight(Transform parent, string name, Vector3 at, float size, Color c)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = at + Vector3.down * 0.8f;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = c;
            l.range = Mathf.Clamp(size * 1.2f + 6f, 7f, 16f);
            l.intensity = 3.5f; // 18 Dec: was 2.2 (too dim on Floor 1)
            l.shadows = LightShadows.None;
            l.lightmapBakeType = LightmapBakeType.Realtime;
        }
    }
}
#endif
