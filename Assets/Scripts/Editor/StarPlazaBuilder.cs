// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: Hollow Tower > Make Star Plaza
// Tala's concept: a round star plaza with a rounded railing, four stone bridges with railings, tall pillars
// with blue spirit fire, a fire on the star in the middle and short pillars around it.
// Built from the project's own pieces: the Star Circle floor (scaled to fit), Multistory Dungeons 2's
// Railing_Rounded_01 / Railing_01 / Railing_Pillar_01 / Pedestal_01, and the Fire Pillar.
// The rounded railing's curve is measured from its mesh; it is widened (x1.6) and trimmed to fit between bridges.
//   Prefabs/Made Models/StarPlaza.prefab
// Change the numbers under "Layout" and run it again to rebuild.

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class StarPlazaBuilder
    {
        private const string Dir = "Assets/Art/Environment/StarCircle";
        private const string PrefabPath = "Assets/Prefabs/Made Models/StarPlaza.prefab";

        // Layout
        private const float ArmHalfWidth = 2.2f;   // bridges are 4.4 m wide
        private const float ArmLength = 9f;        // from the circle edge to the bridge end
        private const float FloorTop = 0.6f;       // top of the Star Circle model
        private const float CircleModelRadius = 4.6f;
        private const float TileSize = 2f;         // stone texture repeat on the bridges (m)
        private const float RailWiden = 1.6f;      // the pack's rounded railing is a small quarter circle; widen its curve

        [MenuItem("Hollow Tower/Make Star Plaza")]
        public static void Make()
        {
            var circle = Load("Assets/Prefabs/Made Models/StarCircle.prefab");
            var pillar = Load("Assets/Prefabs/Made Models/FirePillar.prefab");
            var rounded = Find("Railing_Rounded_01");
            var straight = Find("Railing_01");
            var post = Find("Railing_Pillar_01");
            var pedestal = Find("Pedestal_01");
            var floorMat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/CircleFloor.mat");
            var wallMat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "/CircleWall.mat");
            if (circle == null || pillar == null || rounded == null || straight == null || post == null || floorMat == null)
            {
                Debug.LogWarning("[Hollow Tower] Star Plaza: a piece is missing (Star Circle, Fire Pillar or the Multistory railings). Run Make Star Circle and Make Fire Pillar first.");
                return;
            }

            var root = new GameObject("StarPlaza");

            // 1. Measure the rounded railing's curve (centre, radius, arc).
            var probe = Inst(rounded, root.transform);
            probe.transform.localPosition = Vector3.zero;
            probe.transform.localRotation = Quaternion.identity;
            var pts = new List<Vector2>();
            float minY = float.MaxValue;
            foreach (var mf in probe.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                foreach (var v in mf.sharedMesh.vertices)
                {
                    var w = root.transform.InverseTransformPoint(mf.transform.TransformPoint(v));
                    pts.Add(new Vector2(w.x, w.z)); minY = Mathf.Min(minY, w.y);
                }
            }
            Object.DestroyImmediate(probe);
            FitCircle(pts, out Vector2 c, out float railR);
            ArcSpan(pts, c, out float midDeg, out float spanDeg);
            Debug.Log($"[Hollow Tower] Rounded railing: radius {railR:0.00} m, arc {spanDeg:0}°, centre ({c.x:0.00}, {c.y:0.00}).");
            if (railR < 1f || railR > 30f) { Debug.LogWarning("[Hollow Tower] The rounded railing's curve looks odd."); return; }
            railR *= RailWiden;

            // 2. Star Circle floor, scaled so its edge sits just outside the railing.
            float R = railR + 0.45f;
            var floor = Inst(circle, root.transform);
            float s = R / CircleModelRadius;
            floor.transform.localScale = new Vector3(s, 1f, s);

            // 3. Rounded railing around the circle. One piece is a 96° quarter, longer than the space between two
            // bridges, so it is trimmed to fit that space (the cut ends sit behind the spirit-fire pillars).
            float halfOpen = Mathf.Asin(Mathf.Clamp01(ArmHalfWidth / railR)) * Mathf.Rad2Deg;
            float gap = 90f - 2f * halfOpen;
            var ring = new GameObject("Rounded Railing").transform; ring.SetParent(root.transform, false);
            var template = TrimmedRail(rounded, ring, c, minY, midDeg, gap);
            for (int q = 0; q < 4; q++)
            {
                var arc = q == 0 ? template : Object.Instantiate(template, ring);
                arc.name = "Railing Arc " + (q + 1);
                arc.transform.localRotation = Quaternion.Euler(0f, midDeg - (45f + 90f * q), 0f);
            }

            // 4. Bridges, their railings, posts and spirit-fire pillars.
            float inner = Mathf.Sqrt(Mathf.Max(0f, R * R - ArmHalfWidth * ArmHalfWidth)) - 0.6f;
            float mouth = Mathf.Sqrt(Mathf.Max(0f, railR * railR - ArmHalfWidth * ArmHalfWidth));
            float end = R + ArmLength;
            var armMesh = ArmMesh(inner, end);
            string meshPath = Dir + "/StarPlazaBridge.asset";
            var oldMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (oldMesh != null) { EditorUtility.CopySerialized(armMesh, oldMesh); armMesh = oldMesh; }
            else AssetDatabase.CreateAsset(armMesh, meshPath);

            for (int k = 0; k < 4; k++)
            {
                var arm = new GameObject("Bridge " + (k + 1)).transform;
                arm.SetParent(root.transform, false);
                arm.localRotation = Quaternion.Euler(0f, -90f * k, 0f); // bridge runs along local +X

                var deck = new GameObject("Bridge Floor");
                deck.transform.SetParent(arm, false);
                deck.AddComponent<MeshFilter>().sharedMesh = armMesh;
                deck.AddComponent<MeshRenderer>().sharedMaterials = new[] { floorMat, wallMat != null ? wallMat : floorMat };
                deck.AddComponent<MeshCollider>().sharedMesh = armMesh;

                foreach (float side in new[] { -1f, 1f })
                {
                    float z = side * (ArmHalfWidth - 0.25f);
                    RailRow(straight, arm, mouth + 0.9f, end - 0.9f, z);
                    // Tall spirit-fire pillars on the bridge edge, at its mouth and its far end.
                    float pz = side * (ArmHalfWidth - 0.5f);
                    SpiritPillar(pillar, arm, new Vector3(mouth + 0.5f, 0f, pz));
                    SpiritPillar(pillar, arm, new Vector3(end - 0.5f, 0f, pz));
                }
            }

            // 5. The middle: a fire bowl on the star and four short pillars on the diagonals.
            if (pedestal != null)
            {
                var ped = Snap(Inst(pedestal, root.transform), Vector3.zero, 0f);
                var b = Bounds(ped);
                var f = new GameObject("Star Fire").transform;
                f.SetParent(root.transform, false);
                f.localPosition = new Vector3(0f, b.max.y - root.transform.position.y, 0f);
                var bf = f.gameObject.AddComponent<HollowTower.Environment.BrazierFire>();
                bf.fireHeight = 0f; bf.size = 0.9f; bf.lightRange = 9f; bf.lightIntensity = 4f;
            }
            for (int d = 0; d < 4; d++)
            {
                float ang = (45f + 90f * d) * Mathf.Deg2Rad;
                var p = Inst(post, root.transform);
                p.transform.localScale = new Vector3(1.4f, 1.7f, 1.4f);
                Snap(p, new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * (R * 0.6f), 0f);
            }

            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Made Models")) AssetDatabase.CreateFolder("Assets/Prefabs", "Made Models");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Hollow Tower] Star Plaza made: {PrefabPath} (circle {R * 2f:0.0} m across, {R * 2f + ArmLength * 2f:0.0} m with bridges).");
        }

        // ---------- helpers ----------

        private static GameObject Load(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);

        private static GameObject Find(string name)
        {
            foreach (var g in AssetDatabase.FindAssets(name + " t:Prefab"))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (System.IO.Path.GetFileNameWithoutExtension(p) == name) return Load(p);
            }
            Debug.LogWarning("[Hollow Tower] Star Plaza: could not find prefab " + name);
            return null;
        }

        private static GameObject Inst(GameObject prefab, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            return go;
        }

        private static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // Puts the piece's footprint centre on "at" (parent space) and its bottom on the floor, whatever its pivot.
        private static GameObject Snap(GameObject go, Vector3 at, float yaw)
        {
            var t = go.transform;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            t.localPosition = at;
            var b = Bounds(go);
            var parent = t.parent;
            var want = parent.TransformPoint(new Vector3(at.x, FloorTop, at.z));
            var have = new Vector3(b.center.x, b.min.y, b.center.z);
            t.position += want - have;
            return go;
        }

        private static void RailRow(GameObject rail, Transform arm, float x0, float x1, float z)
        {
            var test = Inst(rail, arm);
            var b = Bounds(test);
            bool alongX = b.size.x >= b.size.z;
            float len = Mathf.Max(0.5f, alongX ? b.size.x : b.size.z);
            Object.DestroyImmediate(test);
            float run = x1 - x0;
            int n = Mathf.Max(1, Mathf.CeilToInt(run / len - 0.05f));
            float step = run / n;
            for (int i = 0; i < n; i++)
                Snap(Inst(rail, arm), new Vector3(x0 + step * (i + 0.5f), 0f, z), alongX ? 0f : 90f);
        }

        private static void SpiritPillar(GameObject pillar, Transform arm, Vector3 at)
        {
            var p = Inst(pillar, arm);
            p.transform.localScale = new Vector3(0.8f, 1.1f, 0.8f);
            Snap(p, at, 0f);
            foreach (var bf in p.GetComponentsInChildren<HollowTower.Environment.BrazierFire>())
            {
                bf.spiritFire = true; bf.lightRange = 5f; bf.lightIntensity = 2.5f; bf.size = 0.8f;
                PrefabUtility.RecordPrefabInstancePropertyModifications(bf);
            }
        }

        // A copy of the rounded railing, widened and cut down to "gap" degrees around its middle.
        private static GameObject TrimmedRail(GameObject prefab, Transform parent, Vector2 c, float minY, float midDeg, float gap)
        {
            var arc = new GameObject("Railing Arc");
            arc.transform.SetParent(parent, false);
            var src = Inst(prefab, arc.transform);
            src.transform.localPosition = new Vector3(-c.x * RailWiden, FloorTop - minY, -c.y * RailWiden);
            src.transform.localScale = new Vector3(RailWiden, 1f, RailWiden);
            int idx = 0;
            foreach (var mf in src.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh;
                if (mesh == null) continue;
                var verts = mesh.vertices;
                var keepV = new bool[verts.Length];
                for (int i = 0; i < verts.Length; i++)
                {
                    var w = arc.transform.InverseTransformPoint(mf.transform.TransformPoint(verts[i]));
                    keepV[i] = Mathf.Abs(Mathf.DeltaAngle(midDeg, Mathf.Atan2(w.z, w.x) * Mathf.Rad2Deg)) <= gap * 0.5f;
                }
                var cut = Object.Instantiate(mesh);
                cut.name = "StarPlazaRail_" + idx;
                for (int sm = 0; sm < mesh.subMeshCount; sm++)
                {
                    var tris = mesh.GetTriangles(sm);
                    var kept = new List<int>();
                    for (int t = 0; t < tris.Length; t += 3)
                        if (keepV[tris[t]] && keepV[tris[t + 1]] && keepV[tris[t + 2]])
                            kept.AddRange(new[] { tris[t], tris[t + 1], tris[t + 2] });
                    cut.SetTriangles(kept, sm);
                }
                cut.RecalculateBounds();
                string path = $"{Dir}/StarPlazaRail_{idx}.asset";
                var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (old != null) { EditorUtility.CopySerialized(cut, old); cut = old; } else AssetDatabase.CreateAsset(cut, path);

                var go = new GameObject("Rail Part " + idx);
                go.transform.SetParent(arc.transform, false);
                go.transform.position = mf.transform.position;
                go.transform.rotation = mf.transform.rotation;
                go.transform.localScale = mf.transform.lossyScale;
                go.AddComponent<MeshFilter>().sharedMesh = cut;
                go.AddComponent<MeshRenderer>().sharedMaterials = mf.GetComponent<MeshRenderer>().sharedMaterials;
                go.AddComponent<MeshCollider>().sharedMesh = cut;
                idx++;
            }
            Object.DestroyImmediate(src);
            return arc;
        }

        // Least-squares circle through the railing's vertices (seen from above).
        private static void FitCircle(List<Vector2> p, out Vector2 centre, out float radius)
        {
            double sxx = 0, sxy = 0, syy = 0, sx = 0, sy = 0, n = p.Count, b1 = 0, b2 = 0, b3 = 0;
            foreach (var q in p)
            {
                double x = q.x, y = q.y, r2 = x * x + y * y;
                sxx += x * x; sxy += x * y; syy += y * y; sx += x; sy += y;
                b1 -= x * r2; b2 -= y * r2; b3 -= r2;
            }
            // [sxx sxy sx; sxy syy sy; sx sy n] * [D E F] = [b1 b2 b3]
            double[,] m = { { sxx, sxy, sx, b1 }, { sxy, syy, sy, b2 }, { sx, sy, n, b3 } };
            for (int i = 0; i < 3; i++)
            {
                int piv = i;
                for (int r = i + 1; r < 3; r++) if (System.Math.Abs(m[r, i]) > System.Math.Abs(m[piv, i])) piv = r;
                for (int k = 0; k < 4; k++) { var tmp = m[i, k]; m[i, k] = m[piv, k]; m[piv, k] = tmp; }
                for (int r = 0; r < 3; r++)
                {
                    if (r == i || m[i, i] == 0) continue;
                    double f = m[r, i] / m[i, i];
                    for (int k = 0; k < 4; k++) m[r, k] -= f * m[i, k];
                }
            }
            double D = m[0, 3] / m[0, 0], E = m[1, 3] / m[1, 1], F = m[2, 3] / m[2, 2];
            centre = new Vector2((float)(-D / 2), (float)(-E / 2));
            radius = (float)System.Math.Sqrt(System.Math.Max(0, centre.x * centre.x + centre.y * centre.y - F));
        }

        private static void ArcSpan(List<Vector2> p, Vector2 c, out float midDeg, out float spanDeg)
        {
            Vector2 mean = Vector2.zero;
            foreach (var q in p) mean += (q - c).normalized;
            float baseDeg = Mathf.Atan2(mean.y, mean.x) * Mathf.Rad2Deg;
            float lo = 0f, hi = 0f;
            foreach (var q in p)
            {
                var d = q - c;
                float a = Mathf.DeltaAngle(baseDeg, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                lo = Mathf.Min(lo, a); hi = Mathf.Max(hi, a);
            }
            spanDeg = Mathf.Max(5f, hi - lo);
            midDeg = baseDeg + (lo + hi) * 0.5f;
        }

        // A stone bridge deck along +X: top uses the floor stone, sides and ends use the wall stone.
        private static Mesh ArmMesh(float x0, float x1)
        {
            float w = ArmHalfWidth, top = FloorTop - 0.005f, bot = -0.4f;
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tTop = new List<int>(); var tSide = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c2, Vector3 d, List<int> tris, bool topFace, bool flip = false)
            {
                int i = v.Count;
                foreach (var q in new[] { a, b, c2, d })
                {
                    v.Add(q);
                    if (topFace) uv.Add(new Vector2(q.x, q.z) / TileSize);
                    else uv.Add(new Vector2((Mathf.Abs(a.x - b.x) > 0.01f ? q.x : q.z), q.y) / TileSize);
                }
                tris.AddRange(flip ? new[] { i, i + 2, i + 1, i, i + 3, i + 2 } : new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }
            Quad(new Vector3(x0, top, -w), new Vector3(x0, top, w), new Vector3(x1, top, w), new Vector3(x1, top, -w), tTop, true);
            Quad(new Vector3(x0, bot, -w), new Vector3(x1, bot, -w), new Vector3(x1, top, -w), new Vector3(x0, top, -w), tSide, false, true);
            Quad(new Vector3(x1, bot, w), new Vector3(x0, bot, w), new Vector3(x0, top, w), new Vector3(x1, top, w), tSide, false, true);
            Quad(new Vector3(x1, bot, -w), new Vector3(x1, bot, w), new Vector3(x1, top, w), new Vector3(x1, top, -w), tSide, false, true);
            Quad(new Vector3(x0, bot, w), new Vector3(x0, bot, -w), new Vector3(x1, bot, -w), new Vector3(x1, bot, w), tSide, false);
            var m = new Mesh { name = "StarPlazaBridge" };
            m.SetVertices(v); m.SetUVs(0, uv);
            m.subMeshCount = 2; m.SetTriangles(tTop, 0); m.SetTriangles(tSide, 1);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            return m;
        }
    }
}
