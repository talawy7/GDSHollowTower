// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: Hollow Tower > Floor 2: Build Kerem's Layout
// Builds Kerem's Floor 2 (Haunted Cells) from his sketch. The layout is Kerem's design; this script only places it.
//   - Start room on the left, a corridor to the big centre hall, a low stone altar in the middle of the hall.
//     When the floor is cleared the exit opens on top of the altar.
//   - (10 Dec: only two of the five small rooms are left, see MakePlan) Five small rooms around the hall on a lower ring (2 m down), joined by bridges and short stairs:
//     the left stairs go down from the corridor, the stairs into the hall go back up,
//     the stairs next to the far right room go down from it.
//   - Enemies come out of the top-left, bottom-left and far-right rooms. Top-right and bottom-right are decor.
//   - Rooms have walls (railings on their south side so the camera can see in), bridges have railings.
//   - Everything stands on stone pillars over a green, misty abyss with ruins far below.
// Only Multistory Dungeons 2 prefabs are used. Its own materials and textures go to Art/Environment/Floor2.
// Running it again deletes what it built before (the two "(Kerem)" objects) and builds it again. Ctrl+Z undoes it.
// It only works in the Floor2 scene and touches nothing else.
// 9 Dec v4 (look polish, Kerem asked for all of it): glowing rune ring that pulses on the altar with rising spirits,
//   chains and cages hanging from the walkway edges, green wall torches, floating spirits and green embers,
//   skulls/papers/cages as clutter, a ghost portal in each room enemies come from, bloom, a little light blue in the fog.

using System.Collections.Generic;
using HollowTower.Run;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using HollowTower.Environment;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class Floor2LayoutBuilder
    {
        private const string Pack = "Assets/Multistory Dungeons 2/Prefabs/";
        private const string ArtFolder = "Assets/Art/Environment/Floor2";
        private const string LayoutName = "Floor2 Layout (Kerem)";
        private const string AbyssName = "Floor2 Abyss (Kerem)";

        private const float Cell = 4f;       // one grid square = one 4x4 m stone block
        private const float High = 0f;       // start, corridor, hall, far right room
        private const float Low = -2f;       // the lower ring with the four corner rooms
        private const float BlockHeight = 3f;

        public static readonly Color FogColor = new Color(0.05f, 0.168f, 0.185f); // 9 Dec v4: a touch of light blue (Kerem), still teal-green
        public static readonly Color Ambient = new Color(0.20f, 0.30f, 0.27f);
        public static readonly Color Green = new Color(0.35f, 1f, 0.55f);
        public static readonly Color Blue = new Color(0.35f, 0.6f, 1f);
        public static readonly Color LightBlue = new Color(0.6f, 0.85f, 1f);

        private enum Kind { Room, Path, Stair }

        private class Square
        {
            public Kind kind;
            public float top;
            public string room;
            public Vector2Int up; // stairs only: towards the high side
        }

        private static Dictionary<Vector2Int, Square> grid;
        private static Transform layout, abyss;
        private static List<string> missing;

        private static readonly Vector2Int[] Dirs = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };

        // ------------------------------------------------------------------ the plan (grid squares, 4 m each)
        private static void MakePlan()
        {
            grid = new Dictionary<Vector2Int, Square>();
            // high level
            Room("Start", -12, -10, -1, 1, High);
            Path(High, (-9, 0), (-8, 0), (-7, 0), (-6, 0), (-5, 0), (-4, 0));
            Room("Hall", -3, 3, -3, 3, High);
            foreach (var corner in new[] { new Vector2Int(3, 3), new Vector2Int(-3, 3), new Vector2Int(3, -3), new Vector2Int(-3, -3) })
                grid.Remove(corner); // 9 Dec: hall a little smaller, with cut corners
            Path(High, (4, 0), (5, 0), (6, 0));
            Room("FarRight", 7, 9, -1, 1, High);
            // low ring. 10 Dec (Kerem): only the rooms the hall carpets point at are left: top-right (north, cells) and
            // bottom-right (south, enemies). The diagonal rooms (top-left, bottom-left), their paths and the long bends are gone.
            Room("BottomRight", -1, 1, -8, -6, Low);
            Room("TopRight", -1, 1, 6, 8, Low);
            Path(Low, (0, -5));                                   // bottom-right to the hall
            Path(Low, (0, 5));                                    // top-right to the hall
            // stairs (low square, rising towards the high side)
            Stair(0, -4, new Vector2Int(0, 1));    // bottom-right up into the hall
            Stair(0, 4, new Vector2Int(0, -1));    // top-right up into the hall
        }

        private static void Room(string name, int i0, int i1, int j0, int j1, float top)
        {
            for (int i = i0; i <= i1; i++)
                for (int j = j0; j <= j1; j++)
                    grid[new Vector2Int(i, j)] = new Square { kind = Kind.Room, top = top, room = name };
        }

        private static void Path(float top, params (int i, int j)[] cells)
        {
            foreach (var c in cells) grid[new Vector2Int(c.i, c.j)] = new Square { kind = Kind.Path, top = top };
        }

        private static void Stair(int i, int j, Vector2Int up)
        {
            grid[new Vector2Int(i, j)] = new Square { kind = Kind.Stair, top = Low, up = up };
        }

        private static Vector3 Centre(Vector2Int c, float y) => new Vector3(c.x * Cell, y, c.y * Cell);

        private static bool Connected(Vector2Int a, Vector2Int d)
        {
            if (!grid.TryGetValue(a, out var sa) || !grid.TryGetValue(a + d, out var sb)) return false;
            if (sa.kind == Kind.Stair) return d == sa.up ? sb.top == High : d == -sa.up && sb.top == Low && sb.kind != Kind.Stair;
            if (sb.kind == Kind.Stair) return -d == sb.up ? sa.top == High : d == sb.up && sa.top == Low;
            return Mathf.Approximately(sa.top, sb.top);
        }

        // ------------------------------------------------------------------ menu
        // ------------------------------------------------------------------ hand edits
        // 12 Dec (Kerem): what the builder itself made last time is written to F2BuiltPoses.json. On a rebuild,
        // a piece that differs from that in the scene was moved by hand: if the builder still makes that piece
        // the same way, the hand-made place/size is put back. If the builder's own rule for it changed, the
        // builder wins. (The first time there is no file yet: then the builder is taken as unchanged.)
        private const string BuiltPosesPath = "Assets/Art/Environment/Floor2/F2BuiltPoses.json";
        private static readonly string[] KeptGroups = { "Walls", "Wall Pillars", "Railings" };

        [System.Serializable] private class BuiltPose { public string group; public Vector3 pos; public Quaternion rot; public Vector3 scale; }
        [System.Serializable] private class BuiltPoses { public List<BuiltPose> items = new List<BuiltPose>(); }

        private static BuiltPoses SnapshotPoses(Transform root)
        {
            var all = new BuiltPoses();
            foreach (var g in KeptGroups)
            {
                var group = root.Find(g);
                if (group == null) continue;
                foreach (Transform t in group)
                    all.items.Add(new BuiltPose { group = g, pos = t.position, rot = t.rotation, scale = t.localScale });
            }
            return all;
        }

        private static bool Same(BuiltPose a, BuiltPose b)
        {
            return a.group == b.group && (a.pos - b.pos).sqrMagnitude < 0.0001f && (a.scale - b.scale).sqrMagnitude < 0.0001f
                && Quaternion.Angle(a.rot, b.rot) < 0.1f;
        }

        private static void KeepHandEdits(BuiltPoses sceneBefore)
        {
            var built = SnapshotPoses(layout);
            var last = System.IO.File.Exists(BuiltPosesPath)
                ? JsonUtility.FromJson<BuiltPoses>(System.IO.File.ReadAllText(BuiltPosesPath)) : built;
            int kept = 0;
            if (sceneBefore != null && sceneBefore.items.Count == built.items.Count && last.items.Count == built.items.Count)
            {
                int i = 0;
                foreach (var g in KeptGroups)
                {
                    var group = layout.Find(g);
                    if (group == null) continue;
                    foreach (Transform t in group)
                    {
                        var was = sceneBefore.items[i]; var lastMade = last.items[i]; var nowMade = built.items[i]; i++;
                        if (Same(was, lastMade) || !Same(lastMade, nowMade)) continue; // not touched by hand, or the rule changed
                        t.SetPositionAndRotation(was.pos, was.rot);
                        t.localScale = was.scale;
                        kept++;
                    }
                }
            }
            else if (sceneBefore != null)
                Debug.LogWarning("[Hollow Tower] Floor 2: the layout has a different number of pieces now, hand edits to walls/columns/railings were not carried over.");
            System.IO.File.WriteAllText(BuiltPosesPath, JsonUtility.ToJson(built, true));
            AssetDatabase.ImportAsset(BuiltPosesPath);
            if (kept > 0) Debug.Log("[Hollow Tower] Floor 2: kept " + kept + " walls/columns/railings you moved by hand.");
        }

        private static readonly List<(Vector3 pos, Quaternion rot, Vector3 scale)> keptCarpets = new List<(Vector3, Quaternion, Vector3)>();

        // puts back the carpets as they were before the rebuild (same number of carpets only)
        private static void RestoreCarpets()
        {
            var now = layout.Find("Green Carpets");
            if (now == null || keptCarpets.Count == 0 || keptCarpets.Count != now.childCount) return;
            for (int i = 0; i < keptCarpets.Count; i++)
            {
                var c = now.GetChild(i);
                c.SetPositionAndRotation(keptCarpets[i].pos, keptCarpets[i].rot);
                c.localScale = keptCarpets[i].scale;
            }
        }

        [MenuItem("Hollow Tower/Floor 2: Build Kerem's Layout")]
        public static void Build()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "Floor2") { Debug.LogWarning("[Hollow Tower] Open Floor2 first."); return; }
            Undo.SetCurrentGroupName("Floor 2 layout");
            int group = Undo.GetCurrentGroup();
            missing = new List<string>();
            panelSpots.Clear();
            candleSpots.Clear();
            MakePlan();

            // 11 Dec (Kerem): carpets changed by hand (thicker, moved...) must survive a rebuild: remember them first
            // 12 Dec (Kerem): walls, columns and railings moved by hand must survive a rebuild too: remember them first
            var sceneBefore = GameObject.Find(LayoutName) != null ? SnapshotPoses(GameObject.Find(LayoutName).transform) : null;
            keptCarpets.Clear();
            var oldCarpets = GameObject.Find(LayoutName + "/Green Carpets");
            if (oldCarpets != null)
                foreach (Transform c in oldCarpets.transform)
                    keptCarpets.Add((c.position, c.rotation, c.localScale));

            foreach (var n in new[] { LayoutName, AbyssName })
            {
                var old = GameObject.Find(n);
                if (old != null) Undo.DestroyObjectImmediate(old);
            }
            var level = GameObject.Find("Level (design here)");
            if (level != null)
                foreach (var n in new[] { "BaseFloor", "BorderWalls (replace with your design)" })
                {
                    var t = level.transform.Find(n);
                    if (t != null) Undo.DestroyObjectImmediate(t.gameObject); // the old blue test square
                }

            layout = new GameObject(LayoutName).transform;
            if (level != null) layout.SetParent(level.transform, false); // the NavMesh is built from here at runtime
            Undo.RegisterCreatedObjectUndo(layout.gameObject, "Floor 2 layout");
            abyss = new GameObject(AbyssName).transform;
            Undo.RegisterCreatedObjectUndo(abyss.gameObject, "Floor 2 abyss");
            abyss.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;

            EnsureArt();
            BuildBlocks();
            BuildStairs();
            BuildEdges();
            BuildAltar();
            BuildDecor();
            RestoreCarpets();
            KeepHandEdits(sceneBefore);
            BuildTorches();
            BuildClutter();
            BuildHaunting();
            // BuildPortals(); // 12 Dec (Kerem): the blue ghost portals are gone; enemies still come from the same spots
            BuildSupports();
            BuildAbyss();
            BuildHangingChains();
            BuildSpirits();
            abyss.gameObject.AddComponent<AbyssFallCatcher>();
            PlaceGameplay();
            SetMood();
            SetLook();

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Hollow Tower] Floor 2 built: " + grid.Count + " squares." +
                      (missing.Count > 0 ? " Missing prefabs: " + string.Join(", ", missing) : "") + " Press Ctrl+S to keep it.");
        }

        // ------------------------------------------------------------------ floor blocks
        private static void BuildBlocks()
        {
            var parent = Group(layout, "Floor Blocks");
            var rnd = new System.Random(2);
            foreach (var kv in grid)
            {
                // each square is one solid 4x4x3 stone block, its top is the floor
                var go = Put(parent, "Base/Base_01", Centre(kv.Key, kv.Value.top - BlockHeight), rnd.Next(4) * 90f);
                if (go != null) go.name = (kv.Value.room ?? kv.Value.kind.ToString()) + " " + kv.Key;
            }
        }

        private static void BuildStairs()
        {
            var parent = Group(layout, "Stairs");
            float rise = High - Low;
            foreach (var kv in grid)
            {
                if (kv.Value.kind != Kind.Stair) continue;
                Vector2 d = kv.Value.up;
                // Stair_01: high end at its pivot (local x = 0), 4 m long along +x, 3 m tall -> squashed to 2 m
                Vector3 pivot = Centre(kv.Key, Low) + new Vector3(d.x, 0f, d.y) * (Cell * 0.5f);
                float yaw = Mathf.Atan2(d.y, -d.x) * Mathf.Rad2Deg;
                var st = Put(parent, "Stairs/Stair_01", pivot, yaw);
                if (st != null) st.transform.localScale = new Vector3(1f, rise / 3f, 1f);
            }
        }

        // ------------------------------------------------------------------ walls, railings, invisible walls
        private static void BuildEdges()
        {
            var walls = Group(layout, "Walls");
            var rails = Group(layout, "Railings");
            var stopper = Group(abyss, "Edge Walls (invisible)");
            var wallEnds = new Dictionary<Vector2Int, Vector2Int>(); // doubled grid point -> (walls running along x, walls running along z) ending there
            var railEnds = new HashSet<Vector2Int>();
            // 11 Dec (Kerem, done by hand in the start room first): pillars are pulled in off the edge onto the line of
            // the wall or railing. These hold, per point, the inward direction on each axis.
            var wallIn = new Dictionary<Vector2Int, Vector2>();
            var railIn = new Dictionary<Vector2Int, Vector2>();
            var railAlong = new Dictionary<Vector2Int, Vector2>(); // per railing end: which way the railing runs from it
            var wallAt = new Dictionary<Vector2Int, List<KeyValuePair<GameObject, Vector2>>>(); // per wall end: the wall piece and the way it runs from there

            foreach (var kv in grid)
            {
                var c = kv.Key; var s = kv.Value;
                foreach (var d in Dirs)
                {
                    if (Connected(c, d)) continue;
                    var n = new Vector3(d.x, 0f, d.y);
                    Vector3 mid = Centre(c, s.top) + n * (Cell * 0.5f);
                    float along = d.x != 0 ? 90f : 0f; // railings and walls run along local x
                    var e1 = new Vector2Int(c.x * 2 + d.x - (d.y != 0 ? 1 : 0), c.y * 2 + d.y - (d.x != 0 ? 1 : 0));
                    var e2 = new Vector2Int(c.x * 2 + d.x + (d.y != 0 ? 1 : 0), c.y * 2 + d.y + (d.x != 0 ? 1 : 0));

                    if (s.kind == Kind.Stair)
                    {
                        if (d == s.up || d == -s.up) continue; // the open ends are handled by the neighbours
                        // side of the stairs: a railing on top of the slope
                        Vector2 u = s.up;
                        var rail = Put(rails, "Railing And Decor/Railing_01", Centre(c, Low + (High - Low) * 0.5f) + n * (Cell * 0.5f - 0.2f), along);
                        if (rail != null)
                        {
                            // tilt it along the slope: local x runs up the stairs, local y stays roughly up
                            Vector3 slope = (new Vector3(u.x, 0f, u.y) * Cell + Vector3.up * (High - Low)).normalized;
                            Vector3 across = Vector3.Cross(slope, Vector3.up).normalized;
                            rail.transform.rotation = Quaternion.LookRotation(across, Vector3.Cross(across, slope));
                            rail.transform.localScale = new Vector3(Mathf.Sqrt(Cell * Cell + (High - Low) * (High - Low)) / Cell, 1f, 1f);
                        }
                        Stopper(stopper, Centre(c, Low) + n * (Cell * 0.5f), along, High - Low + 2.5f, Low);
                        continue;
                    }

                    bool wall = s.kind == Kind.Room && d != new Vector2Int(0, -1);
                    if (wall)
                    {
                        // Wall_Preset_03: its body sits behind its pivot (local -z): turn it so the body is inside the room
                        float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
                        var wallGo = Put(walls, "Walls And Arches/Wall_Preset_03", mid, yaw);
                        if (wallGo != null)
                            foreach (var pair in new[] { new[] { e1, e2 }, new[] { e2, e1 } })
                            {
                                if (!wallAt.ContainsKey(pair[0])) wallAt[pair[0]] = new List<KeyValuePair<GameObject, Vector2>>();
                                wallAt[pair[0]].Add(new KeyValuePair<GameObject, Vector2>(wallGo, ((Vector2)(pair[1] - pair[0])).normalized));
                            }
                        var add = d.y != 0 ? new Vector2Int(1, 0) : new Vector2Int(0, 1);
                        foreach (var e in new[] { e1, e2 }) wallEnds[e] = (wallEnds.TryGetValue(e, out var k) ? k : Vector2Int.zero) + add;
                        foreach (var e in new[] { e1, e2 }) Inward(wallIn, e, d);
                    }
                    else
                    {
                        Put(rails, "Railing And Decor/Railing_01", mid - n * 0.2f, along);
                        railEnds.Add(e1); railEnds.Add(e2);
                        foreach (var e in new[] { e1, e2 }) Inward(railIn, e, d);
                        railAlong[e1] = (railAlong.TryGetValue(e1, out var a1) ? a1 : Vector2.zero) + (Vector2)(e2 - e1);
                        railAlong[e2] = (railAlong.TryGetValue(e2, out var a2) ? a2 : Vector2.zero) + (Vector2)(e1 - e2);
                        Stopper(stopper, mid, along, 2.5f, s.top);
                    }
                }
            }
            // a pillar wherever a wall run turns a corner or stops at a doorway
            var pillars = Group(layout, "Wall Pillars");
            foreach (var kv in wallEnds)
            {
                var v = kv.Value;
                if ((v.x == 2 && v.y == 0) || (v.x == 0 && v.y == 2)) continue; // two walls in a straight line: no pillar
                // 11 Dec (Kerem): centred on the wall (0.35 m in), 13% bigger and sunk 0.4 m
                // 12 Dec (Kerem: "çıkıntılar"): 0.55 m in, so the column face is flush with the wall's outer face (it stuck out 0.2 m at 0.35)
                var shift = wallIn.TryGetValue(kv.Key, out var w) ? w * 0.55f : Vector2.zero;
                // 12 Dec (Kerem, done by hand on the hall's south-east corner first): where a wall stops and the railing
                // goes on along the same floor edge, the column moves 0.92 m in along the wall, right into the corner,
                // and that last wall piece is made shorter (x 0.751) and slid 0.42 m away so it ends at the column.
                // Not at doorways: there the railing runs away from the room, and moving it would close the door.
                if (railIn.TryGetValue(kv.Key, out var ri) && railAlong.TryGetValue(kv.Key, out var ra))
                {
                    bool moved = false;
                    if (Mathf.Approximately(shift.x, 0f) && !Mathf.Approximately(shift.y, 0f) && ra.y != 0f && Mathf.Sign(ra.y) == Mathf.Sign(shift.y) && ra.x == 0f) { shift.x = ri.x * 0.92f; moved = true; }
                    if (Mathf.Approximately(shift.y, 0f) && !Mathf.Approximately(shift.x, 0f) && ra.x != 0f && Mathf.Sign(ra.x) == Mathf.Sign(shift.x) && ra.y == 0f) { shift.y = ri.y * 0.92f; moved = true; }
                    if (moved && wallAt.TryGetValue(kv.Key, out var ws))
                        foreach (var wp in ws)
                        {
                            var wt = wp.Key.transform;
                            wt.localScale = new Vector3(wt.localScale.x * 0.751f, wt.localScale.y, wt.localScale.z);
                            wt.position += new Vector3(wp.Value.x, 0f, wp.Value.y) * 0.42f;
                        }
                }
                var col = Put(pillars, "Columns/Column_01", new Vector3(kv.Key.x * Cell * 0.5f + shift.x, TopNear(kv.Key) - 0.4f, kv.Key.y * Cell * 0.5f + shift.y), 0f);
                if (col != null) col.transform.localScale = Vector3.one * 1.13f;
            }
            foreach (var e in railEnds)
            {
                if (wallEnds.ContainsKey(e)) continue;
                // 11 Dec (Kerem): pulled in 0.17 m onto the railing line, so it no longer hangs over the edge
                var shift = railIn.TryGetValue(e, out var r) ? r * 0.17f : Vector2.zero;
                Put(rails, "Railing And Decor/Railing_Pillar_01", new Vector3(e.x * Cell * 0.5f + shift.x, TopNear(e), e.y * Cell * 0.5f + shift.y), 0f);
            }
        }

        // d points out of the floor across an edge ending at e: remember "inward" (-d) on that axis.
        // Two edges pulling opposite ways on one axis cancel out (the point stays on the edge there).
        private static void Inward(Dictionary<Vector2Int, Vector2> map, Vector2Int e, Vector2Int d)
        {
            var v = map.TryGetValue(e, out var have) ? have : Vector2.zero;
            if (d.x != 0) v.x = Mathf.Approximately(v.x, d.x) ? 0f : (v.x == 0f ? -d.x : v.x);
            if (d.y != 0) v.y = Mathf.Approximately(v.y, d.y) ? 0f : (v.y == 0f ? -d.y : v.y);
            map[e] = v;
        }

        private static float TopNear(Vector2Int p)
        {
            // p is in half-squares: square c spans 2c-1 .. 2c+1. Highest floor among the squares touching p.
            float best = float.MinValue;
            foreach (int cx in (p.x & 1) != 0 ? new[] { (p.x - 1) / 2, (p.x + 1) / 2 } : new[] { p.x / 2 })
                foreach (int cz in (p.y & 1) != 0 ? new[] { (p.y - 1) / 2, (p.y + 1) / 2 } : new[] { p.y / 2 })
                    if (grid.TryGetValue(new Vector2Int(cx, cz), out var s) && s.kind != Kind.Stair) best = Mathf.Max(best, s.top);
            return best == float.MinValue ? Low : best;
        }

        private static void Stopper(Transform parent, Vector3 mid, float yaw, float height, float bottom)
        {
            var w = new GameObject("Edge Wall");
            w.transform.SetParent(parent, false);
            w.transform.position = new Vector3(mid.x, bottom + height * 0.5f, mid.z);
            w.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            w.AddComponent<BoxCollider>().size = new Vector3(Cell + 0.4f, height, 0.4f);
            w.AddComponent<PlayerOnlyWall>();
        }

        // ------------------------------------------------------------------ the altar in the hall
        private static void BuildAltar()
        {
            var parent = Group(layout, "Altar");
            var altar = Put(parent, "Stairs/Platform_11", new Vector3(0f, High, 0f), 0f);
            if (altar == null) return;
            var b = Bounds(altar);
            float size = Mathf.Max(b.size.x, b.size.z);
            float s = size > 0.1f ? 11f / size : 1f;
            altar.transform.localScale = new Vector3(s, 0.75f, s); // low enough to walk over (steps of ~0.25 m)
            altar.transform.position += new Vector3(-b.center.x * s, 0f, -b.center.z * s);
            // four green fire pillars on the corners of the hall's carpet of light
            // (11 Dec, Kerem: Tala's Fire Pillar from Boss/Floor 3 instead of the candlesticks; burns green via GreenBrazier)
            foreach (var p in new[] { new Vector2(7f, 7f), new Vector2(-7f, 7f), new Vector2(7f, -7f), new Vector2(-7f, -7f) })
            {
                var fp = PutAsset(parent, "Assets/Prefabs/Made Models/FirePillar.prefab", new Vector3(p.x, High, p.y), 45f);
                if (fp != null) fp.AddComponent<GreenBrazier>();
            }

            // 9 Dec v4: a glowing rune ring on top that pulses, spirits rising from its edge, a green light over it
            float topY = Bounds(altar).max.y + 0.02f;
            var spark = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/F2Spark.mat");
            // 10 Dec v2 (Tala: the first ring looked cheap): finer drawing, every line carved into the stone (a dark layer)
            // with a thinner, uneven glow on top; the outer rune band and the inner star turn slowly against each other
            var carve = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/F2RuneCarve.mat");
            var glowOuter = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/F2RuneGlowOuter.mat");
            var glowInner = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/F2RuneGlowInner.mat");
            var carveInner = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/F2RuneCarveInner.mat");
            const float ringSize = 9f;
            var outer = Group(parent, "Rune Band (turns)");
            outer.position = new Vector3(0f, topY, 0f);
            Sheet(outer, "Carved", carve, new Vector3(0f, topY, 0f), ringSize);
            Sheet(outer, "Glow", glowOuter, new Vector3(0f, topY + 0.005f, 0f), ringSize);
            outer.gameObject.AddComponent<SlowSpin>().SetSpeed(6f); // 11 Dec: livelier (was 3)
            var inner = Group(parent, "Rune Star (turns)");
            inner.position = new Vector3(0f, topY, 0f);
            Sheet(inner, "Carved", carveInner, new Vector3(0f, topY + 0.002f, 0f), ringSize);
            Sheet(inner, "Glow", glowInner, new Vector3(0f, topY + 0.007f, 0f), ringSize);
            inner.gameObject.AddComponent<SlowSpin>().SetSpeed(-10f); // 11 Dec: was -5
            // 11 Dec (Kerem): green rune letters float up off the ring and fade away
            FloatingRunes(parent, new Vector3(0f, topY + 0.15f, 0f));
            // a soft breathing glow under the lines (no second copy of the lines any more)
            var pulse = Spinner(parent, "Rune Pulse", spark, new Vector3(0f, topY + 0.01f, 0f), 10f, new Color(Green.r, Green.g, Green.b, 0.28f), 3.2f, 0f, false);
            var grow = pulse.sizeOverLifetime; grow.enabled = true; grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.9f, 1f, 1.05f));
            var rise = Mist(parent, "Altar Spirits", spark, new Vector3(0f, topY + 0.1f, 0f), new Vector3(7.5f, 0.1f, 7.5f), 0.12f, 0.35f, 0.8f, 9f, Color.Lerp(Green, LightBlue, 0.3f));
            Rising(rise, 2.5f, 4f, 0.8f, 1.6f);
            var light = new GameObject("Altar Light").AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.position = new Vector3(0f, topY + 2.2f, 0f);
            light.type = LightType.Point; light.color = Green; light.range = 12f; light.intensity = 3f; light.shadows = LightShadows.None;
            // 9 Dec: when the floor is cleared the ring wakes up (AltarAwakening): flash, a burst of spirits, faster pulse
            var burst = Burst(parent, "Awakening Burst", spark, new Vector3(0f, topY + 0.2f, 0f), 4f, 3f, 7f, Color.Lerp(Green, LightBlue, 0.2f));
            parent.gameObject.AddComponent<AltarAwakening>().Setup(light, pulse, rise, burst);
        }

        // 11 Dec: glowing rune letters (one of 16 on a 4x4 sheet each) rising slowly from the whole ring, drifting a
        // little, turning slowly, in several greens; they fade in and out
        private static void FloatingRunes(Transform parent, Vector3 pos)
        {
            var go = new GameObject("Floating Runes");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // the circle lies flat on the ring
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.32f, 0.62f);
            main.startRotation = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.3f, 1f, 0.5f), new Color(0.65f, 1f, 0.35f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 140;
            var em = ps.emission; em.rateOverTime = 16f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = 4.2f; shape.radiusThickness = 1f;
            var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            vel.y = new ParticleSystem.MinMaxCurve(0.25f, 0.6f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.25f; noise.frequency = 0.4f; noise.scrollSpeed = 0.3f;
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.6f, 1f, 0.9f), 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0.8f, 0.65f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sheet = ps.textureSheetAnimation; sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Grid; sheet.numTilesX = 4; sheet.numTilesY = 4;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 15.99f / 16f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/F2RuneGlyphs.mat");
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // sparks that only appear when a script calls Emit: shot up and out from a ring, then they fade
        private static ParticleSystem Burst(Transform parent, string name, Material m, Vector3 pos, float ringRadius, float minUp, float maxUp, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // the cone points up
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = false; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(minUp, maxUp);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startColor = new ParticleSystem.MinMaxGradient(color, new Color(LightBlue.r, LightBlue.g, LightBlue.b, 0.9f));
            main.gravityModifier = -0.15f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            var em = ps.emission; em.rateOverTime = 0f;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 25f; shape.radius = ringRadius; shape.radiusThickness = 0.15f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            Wobble(ps, 0.6f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        // ------------------------------------------------------------------ 9 Dec v4: green torches on the walls
        private static readonly List<Vector3> panelSpots = new List<Vector3>();

        private static void BuildTorches()
        {
            var parent = Group(layout, "Wall Torches");
            bool IsWall(Vector2Int c, Vector2Int d) => grid.TryGetValue(c, out var q) && q.kind == Kind.Room && d != new Vector2Int(0, -1) && !Connected(c, d);
            // candidates: the middle of every wall square and the joint between two wall squares of the same wall;
            // keep away from the green panels and the candlesticks, and at least 3.5 m from the last torch
            var placed = new List<Vector3>();
            foreach (var kv in grid)
            {
                var c = kv.Key; var s = kv.Value;
                foreach (var d in Dirs)
                {
                    if (!IsWall(c, d)) continue; // same rule as the walls: no south walls, no doorways
                    var n = new Vector3(d.x, 0f, d.y);
                    var alongI = new Vector2Int(Mathf.Abs(d.y), Mathf.Abs(d.x));
                    var spots = new List<Vector3> { Centre(c, s.top) + n * (Cell * 0.5f) };
                    if (IsWall(c + alongI, d) && Mathf.Approximately(grid[c + alongI].top, s.top))
                        spots.Add(Centre(c, s.top) + n * (Cell * 0.5f) + new Vector3(alongI.x, 0f, alongI.y) * (Cell * 0.5f));
                    foreach (var edge in spots)
                    {
                        bool blocked = false;
                        foreach (var p in panelSpots) if (Vector3.Distance(p, edge) < 1.5f) blocked = true;
                        foreach (var p in candleSpots) if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(edge.x, edge.z)) < 2f && Mathf.Abs(p.y - edge.y) < 1f) blocked = true;
                        foreach (var p in placed) if (Vector3.Distance(p, edge) < 3.5f) blocked = true;
                        if (blocked) continue;
                        placed.Add(edge);
                        Torch(parent, edge, n);
                    }
                }
            }
        }

        private static readonly List<Vector3> candleSpots = new List<Vector3>();

        private static void Torch(Transform parent, Vector3 edge, Vector3 n)
        {
            var t = Put(parent, "Props/Torch_01", edge - n * 0.86f + Vector3.up * 2.5f, 0f, false);
            if (t == null) return;
            t.transform.rotation = Quaternion.LookRotation(n, Vector3.up); // its back on the wall, the flame leaning into the room
            Tint(t, Green, 1f);
            foreach (var l in t.GetComponentsInChildren<Light>(true))
            {
                l.shadows = LightShadows.None;
                if (l.GetComponent<CandleFlicker>() == null) l.gameObject.AddComponent<CandleFlicker>(); // 9 Dec: the light flickers
            }
        }

        // ------------------------------------------------------------------ 9 Dec v4: skulls, papers, cages
        private const string SkullPrefab = "Assets/Hivemind/TempleofCthulhu/HDRP(Default)/Art/Prefabs/SM_Statue_Skull_01.prefab"; // only used, not changed
        private const string CagePrefab = "Assets/Prefabs/Environment/DungeonCage.prefab";
        private const string BirdcagePrefab = "Assets/Prefabs/Environment/Birdcage.prefab";

        private static void BuildClutter()
        {
            var parent = Group(layout, "Clutter");
            void Skull(float x, float y, float z, float yaw) { var g = PutAsset(parent, SkullPrefab, new Vector3(x, y, z), yaw, false); if (g != null) g.transform.localScale = Vector3.one * 1.8f; }
            void Item(string path, float x, float y, float z, float yaw) => Put(parent, "Props/" + path, new Vector3(x, y, z), yaw, false);

            // start room: a cage with a skull inside and a birdcage by the north wall, papers and a book
            PutAsset(parent, CagePrefab, new Vector3(-46.5f, High, 4.5f), 12f, true);
            Skull(-46.5f, High, 4.5f, 200f);
            PutAsset(parent, BirdcagePrefab, new Vector3(-41.6f, High, 4.7f), -20f, true);
            Item("Books And Alchemy/Paper_Preset_01", -43.2f, High, -4.6f, 30f);
            Item("Books And Alchemy/Book_02", -49f, High, 2.3f, 70f);
            // the hall: candles and skulls in the two north corners, papers and a book in the south ones
            Item("Candles_02", -12.6f, High, 9f, 0f); Skull(-12f, High, 8.2f, 150f);
            Item("Candles_04", 12.6f, High, 9f, 0f); Skull(12f, High, 8.3f, 210f);
            Item("Books And Alchemy/Paper_Preset_01", -12.6f, High, -9f, 110f);
            Item("Books And Alchemy/Book_03", 12.6f, High, -9f, 20f);
            // rooms the ghosts come from
            Skull(-4.6f, Low, -26.6f, 80f); Item("Books And Alchemy/Paper_Preset_01", -3f, Low, -33f, 0f); // south room
            Skull(37f, High, -1.9f, 250f); Item("Books And Alchemy/Paper_Preset_01", 33.6f, High, -5f, 60f);
        }

        // ------------------------------------------------------------------ 9 Dec v5: ghost prisoners, cobwebs, moss
        private static void BuildHaunting()
        {
            var parent = Group(layout, "Haunting");
            var ghostMat = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/F2Ghost.mat");
            var webMat = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/F2Web.mat");
            var mossMat = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/F2Moss.mat");
            var rnd = new System.Random(21);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

            // two pale ghosts floating behind the bars of the top-right cell row (bars at 2.4 m from the north wall)
            foreach (var x in new[] { -2.4f, 2.2f })
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.name = "Ghost Prisoner";
                q.transform.SetParent(parent, false);
                q.transform.position = new Vector3(x, Low + 1.15f, 34f - 1.25f);
                q.transform.localScale = new Vector3(1.3f, 1.9f, 1f);
                var r = q.GetComponent<MeshRenderer>();
                r.sharedMaterial = ghostMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                q.AddComponent<FloatingGhost>();
            }

            var rooms = new Dictionary<string, Rect>();
            foreach (var kv in grid)
            {
                if (kv.Value.room == null) continue;
                var rc = new Rect(kv.Key.x * Cell - Cell * 0.5f, kv.Key.y * Cell - Cell * 0.5f, Cell, Cell);
                if (rooms.TryGetValue(kv.Value.room, out var old))
                    rc = Rect.MinMaxRect(Mathf.Min(old.xMin, rc.xMin), Mathf.Min(old.yMin, rc.yMin), Mathf.Max(old.xMax, rc.xMax), Mathf.Max(old.yMax, rc.yMax));
                rooms[kv.Value.room] = rc;
            }
            foreach (var kv in rooms)
            {
                if (kv.Key == "Hall") continue; // the hall has cut corners; its cobwebs/moss are placed below
                var r = kv.Value;
                float y = grid[new Vector2Int(Mathf.RoundToInt(r.center.x / Cell), Mathf.RoundToInt(r.center.y / Cell))].top;
                // cobwebs high in the two back corners (the camera looks at the north walls)
                Web(parent, webMat, new Vector3(r.xMin + 0.83f, y, r.yMax - 0.83f), new Vector3(1f, 0f, -1f), R(1.8f, 2.6f), R(0f, 360f));
                Web(parent, webMat, new Vector3(r.xMax - 0.83f, y, r.yMax - 0.83f), new Vector3(-1f, 0f, -1f), R(1.8f, 2.6f), R(0f, 360f));
                // 10 Dec: no more moss on the floor (Kerem)
            }
            // the hall: webs in its inner corners (next to the cut corners)
            foreach (var sx in new[] { -1f, 1f })
            {
                Web(parent, webMat, new Vector3(sx * (14f - 0.83f), High, 10f - 0.83f), new Vector3(-sx, 0f, -1f), 2.4f, R(0f, 360f));
                Web(parent, webMat, new Vector3(sx * (10f - 0.83f), High, 14f - 0.83f), new Vector3(-sx, 0f, -1f), 2.2f, R(0f, 360f));
            }
        }

        // a cobweb stretched across a wall corner, high up; 'inward' points from the corner into the room
        private static void Web(Transform parent, Material m, Vector3 cornerOnFloor, Vector3 inward, float size, float spin)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "Cobweb";
            q.transform.SetParent(parent, false);
            inward.Normalize();
            q.transform.position = cornerOnFloor + inward * (size * 0.3f) + Vector3.up * 4.4f;
            q.transform.rotation = Quaternion.LookRotation(inward, Vector3.up) * Quaternion.Euler(0f, 0f, Mathf.Repeat(spin, 20f) - 10f); // only a small tilt
            q.transform.localScale = Vector3.one * size;
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static void Moss(Transform parent, Material m, Vector3 pos, float size, float yaw)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = "Moss";
            q.transform.SetParent(parent, false);
            q.transform.position = pos + Vector3.up * 0.09f; // the floor tiles stand a little above 0 (carpets sit at +0.075)
            q.transform.rotation = Quaternion.Euler(90f, yaw, 0f);
            q.transform.localScale = Vector3.one * size;
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ------------------------------------------------------------------ 9 Dec v4: a ghost portal in every room enemies come from
        private static void BuildPortals()
        {
            var parent = Group(layout, "Ghost Portals");
            var portal = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/F2Portal.mat");
            var spark = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/F2Spark.mat");
            foreach (var p in PortalSpots)
            {
                var g = Group(parent, "Portal");
                g.position = p;
                var s1 = Spinner(g, "Swirl", portal, p + Vector3.up * 0.1f, 2.7f, new Color(1f, 1f, 1f, 0.9f), 3f, 0.8f, true);
                var s2 = Spinner(g, "Swirl Behind", portal, p + Vector3.up * 0.09f, 3.2f, new Color(0.6f, 0.9f, 1f, 0.5f), 4f, -0.45f, true);
                var mist = Mist(g, "Rising Ghost Mist", spark, p + Vector3.up * 0.2f, new Vector3(2f, 0.1f, 2f), 0.3f, 0.8f, 0.45f, 7f, Color.Lerp(Green, LightBlue, 0.6f));
                Rising(mist, 2f, 3.5f, 0.5f, 1.1f);
                var l = new GameObject("Portal Light").AddComponent<Light>();
                l.transform.SetParent(g, false);
                l.transform.position = p + Vector3.up * 1.2f;
                l.type = LightType.Point; l.color = Color.Lerp(Green, LightBlue, 0.5f); l.range = 6f; l.intensity = 2.5f; l.shadows = LightShadows.None;
                // 9 Dec: flares when an enemy comes out of it (PortalFlare)
                var burst = Burst(g, "Spawn Burst", spark, p + Vector3.up * 0.2f, 1.2f, 2f, 5f, Color.Lerp(Green, LightBlue, 0.6f));
                g.gameObject.AddComponent<PortalFlare>().Setup(l, new[] { s1, s2 }, burst);
            }
        }

        // 9 Dec: the middle of the three rooms enemies come from (their carpets are gone, Kerem: not on the carpet)
        private static readonly Vector3[] PortalSpots = { new Vector3(0f, Low, -28f), new Vector3(32f, High, 0f) }; // 10 Dec: the south room and the far right room

        // ------------------------------------------------------------------ 9 Dec v4: chains (some with cages) hanging from the walkway edges
        private static void BuildHangingChains()
        {
            var parent = Group(abyss, "Hanging Chains And Cages");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/F2Chain.mat");
            var rnd = new System.Random(11);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            int n = 0;
            // only the south, east and west edges: under a north edge the walkway hides them from the camera
            var sides = new[] { new Vector2Int(0, -1), new Vector2Int(1, 0), new Vector2Int(-1, 0) };
            foreach (var kv in grid)
            {
                var c = kv.Key; var s = kv.Value;
                if (s.kind == Kind.Stair) continue;
                foreach (var d in sides)
                {
                    if (grid.ContainsKey(c + d)) continue;                       // only edges over the abyss
                    if (((c.x * 7 + c.y * 13 + d.x * 3 + 64) & 3) != 0) continue; // about one edge in four
                    var outv = new Vector3(d.x, 0f, d.y);
                    var along = new Vector3(d.y, 0f, d.x);
                    Vector3 top = Centre(c, s.top) + outv * (Cell * 0.5f + 0.12f) + along * R(-1.3f, 1.3f) + Vector3.down * 0.4f;
                    bool cage = n % 3 == 1;
                    float length = cage ? R(2.5f, 5f) : R(7f, 18f);
                    Chain(parent, mat, top, length, rnd.Next(2) * 90f);
                    if (cage)
                    {
                        bool big = n % 2 == 1;
                        var go = PutAsset(parent, big ? CagePrefab : BirdcagePrefab, Vector3.zero, 0f, false);
                        if (go != null)
                        {
                            float scale = big ? 0.75f : 1.1f, height = (big ? 2.8f : 1.6f) * scale;
                            go.transform.localScale = Vector3.one * scale;
                            go.transform.position = top + Vector3.down * (length + height - 0.1f);
                            go.transform.rotation = Quaternion.Euler(R(-6f, 6f), R(0f, 360f), R(-6f, 6f));
                        }
                    }
                    n++;
                }
            }
        }

        private static void Chain(Transform parent, Material mat, Vector3 top, float length, float yaw)
        {
            var chain = new GameObject("Chain").transform;
            chain.SetParent(parent, false);
            chain.position = top;
            chain.rotation = Quaternion.Euler(0f, yaw, 0f);
            for (float y = 0f; y < length; y += 0.5f)
            {
                var link = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(link.GetComponent<Collider>());
                link.name = "Link";
                link.transform.SetParent(chain, false);
                link.transform.localPosition = new Vector3(0f, -y - 0.32f, 0f);
                link.transform.localRotation = Quaternion.Euler(0f, Mathf.RoundToInt(y / 0.5f) % 2 == 0 ? 0f : 90f, 0f);
                link.transform.localScale = new Vector3(0.3f, 0.64f, 0.08f); // 9 Dec: thicker, the thin ones vanished from the game camera
                var r = link.GetComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // ------------------------------------------------------------------ 9 Dec v4: spirits drifting over the floor, green embers rising
        private static void BuildSpirits()
        {
            var spark = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/F2Spark.mat");
            var parent = Group(abyss, "Spirits And Embers");
            var area = Rect.MinMaxRect(-52f, -36f, 40f, 36f);
            var spirits = Mist(parent, "Wandering Spirits", spark, new Vector3(area.center.x, High + 1.6f, area.center.y), new Vector3(area.width, 2.5f, area.height),
                               0.35f, 0.8f, 0.5f, 6f, Color.Lerp(Green, LightBlue, 0.4f));
            var main = spirits.main; main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(Green.r, Green.g, Green.b, 0.5f), new Color(LightBlue.r, LightBlue.g, LightBlue.b, 0.45f));
            Wobble(spirits, 0.5f);
            spirits.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.Billboard;

            var embers = Mist(parent, "Green Embers", spark, new Vector3(area.center.x, High + 0.3f, area.center.y), new Vector3(area.width, 0.5f, area.height),
                              0.06f, 0.14f, 0.9f, 30f, Green);
            Rising(embers, 3f, 6f, 0.3f, 0.9f);
            var em = embers.main;
            em.startColor = new ParticleSystem.MinMaxGradient(new Color(Green.r, Green.g, Green.b, 0.9f), new Color(LightBlue.r, LightBlue.g, LightBlue.b, 0.8f));
            Wobble(embers, 0.35f);
        }

        // a mist system turned into something that rises: short life, upward speed, a camera-facing billboard
        private static void Rising(ParticleSystem ps, float minLife, float maxLife, float minUp, float maxUp)
        {
            var main = ps.main; main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
            var v = ps.velocityOverLifetime;
            v.x = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            v.y = new ParticleSystem.MinMaxCurve(minUp, maxUp);
            v.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            ps.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.Billboard;
        }

        private static void Wobble(ParticleSystem ps, float strength)
        {
            var noise = ps.noise; noise.enabled = true; noise.strength = strength; noise.frequency = 0.3f; noise.scrollSpeed = 0.2f;
        }

        // One flat picture lying on the floor, made of particles so it can fade in and out and turn without a script.
        // overlap: two copies always overlap, so it never goes dark (a steady, turning swirl); otherwise it pulses.
        private static ParticleSystem Spinner(Transform parent, string name, Material m, Vector3 pos, float size, Color color, float period, float spin, bool overlap)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.prewarm = true; main.duration = period;
            main.startLifetime = overlap ? period * 2f : period;
            main.startSpeed = 0f; main.startSize = size; main.startColor = color;
            main.startRotation = overlap ? new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f) : new ParticleSystem.MinMaxCurve(0f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 4;
            var em = ps.emission; em.rateOverTime = 0f; em.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            var shape = ps.shape; shape.enabled = false;
            if (spin != 0f) { var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = spin; }
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      overlap ? new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) }
                              : new[] { new GradientAlphaKey(0.15f, 0f), new GradientAlphaKey(1f, 0.45f), new GradientAlphaKey(0.15f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        // ------------------------------------------------------------------ 9 Dec v4: bloom, so the green lights and runes glow
        private static void SetLook()
        {
            string path = ArtFolder + "/F2Look.asset";
            var profile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }
            if (!profile.TryGet<UnityEngine.Rendering.Universal.Bloom>(out var bloom))
            {
                bloom = profile.Add<UnityEngine.Rendering.Universal.Bloom>(true);
                bloom.name = "Bloom";
                AssetDatabase.AddObjectToAsset(bloom, profile);
            }
            bloom.active = true;
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(0.7f);
            bloom.scatter.Override(0.65f);
            EditorUtility.SetDirty(bloom); EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var vol = new GameObject("Floor2 Look (bloom)").AddComponent<UnityEngine.Rendering.Volume>();
            vol.transform.SetParent(abyss, false);
            vol.isGlobal = true;
            vol.sharedProfile = profile;

            var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            if (cam != null)
            {
                var data = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>();
                if (data == null) data = Undo.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(cam.gameObject);
                Undo.RecordObject(data, "Post processing");
                data.renderPostProcessing = true;
            }
        }

        // ------------------------------------------------------------------ props and lights
        private static void BuildDecor()
        {
            var parent = Group(layout, "Decor");
            var rnd = new System.Random(7);
            var rooms = new Dictionary<string, Rect>();
            foreach (var kv in grid)
            {
                if (kv.Value.room == null) continue;
                var r = new Rect(kv.Key.x * Cell - Cell * 0.5f, kv.Key.y * Cell - Cell * 0.5f, Cell, Cell);
                if (rooms.TryGetValue(kv.Value.room, out var old))
                    r = Rect.MinMaxRect(Mathf.Min(old.xMin, r.xMin), Mathf.Min(old.yMin, r.yMin), Mathf.Max(old.xMax, r.xMax), Mathf.Max(old.yMax, r.yMax));
                rooms[kv.Value.room] = r;
            }
            float TopOf(string room) => room == "TopLeft" || room == "BottomLeft" || room == "TopRight" || room == "BottomRight" ? Low : High;

            // a green candlestick in the two back corners of every small room (the hall has its braziers)
            foreach (var kv in rooms)
            {
                if (kv.Key == "Hall") continue;
                float y = TopOf(kv.Key);
                var r = kv.Value;
                foreach (var x in new[] { r.xMin + 1.6f, r.xMax - 1.6f })
                {
                    candleSpots.Add(new Vector3(x, y, r.yMax - 1.6f));
                    var c = Put(parent, "Props/Candlestick_Floor_01_Lit", new Vector3(x, y, r.yMax - 1.6f), 0f);
                    Tint(c, Green, 1.2f);
                }
            }

            // green carpets (the carved panel laid flat, like Tala's red ones on Floor 3, recoloured green).
            // The star end points at the altar / the way on.
            var carpets = Group(layout, "Green Carpets");
            foreach (var d in Dirs) // a cross in the hall: from each doorway to the altar
            {
                var dir = new Vector3(d.x, 0f, d.y);
                Carpet(carpets, dir * 13.9f + Vector3.up * High, -dir, 2.4f); // 7.9 m long: the star stops just short of the altar steps
            }
            Carpet(carpets, new Vector3(-49.4f, High, 0f), Vector3.right, 2.4f);   // start room, star by the way out
            // 9 Dec: no carpet in the three rooms enemies come from: the ghost portal sits in their middle (Kerem)
            // Carpet(carpets, new Vector3(37.4f, High, 0f), Vector3.left, 2.4f);     // far right room, pointing at the hall
            // 9 Dec: no carpet in the three rooms enemies come from: the ghost portal sits in their middle (Kerem)
            // Carpet(carpets, new Vector3(-24f, Low, 33.4f), Vector3.back, 2.4f);    // top-left room, pointing at its stairs
            // 9 Dec: no carpet in the three rooms enemies come from: the ghost portal sits in their middle (Kerem)
            // Carpet(carpets, new Vector3(-24f, Low, -33.4f), Vector3.forward, 2.4f); // bottom-left room

            // 10 Dec: the green carved panels on the walls are gone (Kerem); WallPanel() is kept but no longer used

            // spawn rooms: barrels, jugs and candles in a corner away from the doorways
            // (doorways: BottomRight north, FarRight west)
            foreach (var room in new[] { "BottomRight", "FarRight" })
            {
                var r = rooms[room]; float y = TopOf(room);
                Put(parent, "Props/Candles_03", new Vector3(r.xMin + 1.2f, y, r.yMin + 1.4f), rnd.Next(360));
                if (room == "FarRight")
                {
                    Put(parent, "Props/Barrels_Preset_0" + (1 + rnd.Next(4)), new Vector3(r.xMax - 1.8f, y, r.yMax - 3.4f), rnd.Next(360));
                    Put(parent, "Props/Jugs_Preset_0" + (1 + rnd.Next(3)), new Vector3(r.xMax - 1.6f, y, r.yMin + 1.6f), rnd.Next(360));
                }
                else
                {
                    Put(parent, "Props/Barrels_Preset_0" + (1 + rnd.Next(4)), new Vector3(r.xMin + 1.8f, y, room == "TopLeft" ? r.yMax - 3.4f : r.yMin + 3.4f), rnd.Next(360));
                    Put(parent, "Props/Jugs_Preset_0" + (1 + rnd.Next(3)), new Vector3(r.xMax - 1.6f, y, room == "TopLeft" ? r.yMax - 1.6f : r.yMin + 1.6f), rnd.Next(360));
                }
            }

            // bridges: a stone post with a green lamp on the outside of every bend
            foreach (var kv in grid)
            {
                if (kv.Value.kind != Kind.Path) continue;
                var open = new List<Vector2Int>();
                foreach (var d in Dirs) if (Connected(kv.Key, d)) open.Add(d);
                if (open.Count != 2 || open[0] == -open[1]) continue; // only real bends
                Vector3 outside = -new Vector3(open[0].x + open[1].x, 0f, open[0].y + open[1].y);
                Vector3 p = Centre(kv.Key, kv.Value.top) + outside * (Cell * 0.5f - 0.75f);
                Put(parent, "Columns/Pedestal_02", p, 45f);
                var lamp = Put(parent, "Props/Lamp_01", p + Vector3.up * 1.33f, 0f);
                Tint(lamp, Green, 1.6f);
            }

            // decor rooms: old cells with bars, a chest and barrels, lit cold blue. Props stay in the corners:
            // both rooms have doorways in the middle of three sides.
            foreach (var room in new[] { "TopRight" }) // 10 Dec: the bottom-right room is gone
            {
                var r = rooms[room]; float y = Low;
                bool top = room == "TopRight";
                if (top) // a row of cell bars along the closed north wall
                    for (float x = r.xMin + 1.5f; x < r.xMax - 1f; x += 2f)
                        Put(parent, "Doors And Bars/" + (rnd.NextDouble() < 0.4 ? "Damaged_Bars_0" + (1 + rnd.Next(4)) : "Bars_01"), new Vector3(x, y, r.yMax - 2.4f), 180f); // 9 Dec: 1.1 m further in, so ghost prisoners fit behind them
                else // broken bars by the railing, in the two south corners
                    foreach (var x in new[] { r.xMin + 1.5f, r.xMax - 1.5f })
                        Put(parent, "Doors And Bars/Damaged_Bars_0" + (1 + rnd.Next(4)), new Vector3(x, y, r.yMin + 0.7f), 0f);
                Put(parent, "Props/Treasure_Chest_01", new Vector3(r.xMin + 1.6f, y, top ? r.yMin + 1.6f : r.yMin + 2.4f), 90f);
                Put(parent, "Props/Barrels_Preset_0" + (1 + rnd.Next(4)), new Vector3(r.xMax - 1.7f, y, top ? r.yMin + 1.7f : r.yMin + 2.5f), rnd.Next(360));
                if (top) Put(parent, "Props/Jugs_Preset_0" + (1 + rnd.Next(3)), new Vector3(r.center.x, y, r.yMax - 1.1f), rnd.Next(360)); // inside the cell
                var l = Put(parent, "Props/Lantern_01", new Vector3(r.center.x, y, r.center.y - 1f), 0f);
                Tint(l, Blue, 2f);
            }

            // start room: candles round a broken pillar
            {
                var r = rooms["Start"];
                Put(parent, "Columns/Damaged_Column_03", new Vector3(r.xMin + 2f, High, r.yMin + 2f), 30f);
                Put(parent, "Props/Candles_05", new Vector3(r.xMin + 3.4f, High, r.yMin + 1.6f), 0f);
                Put(parent, "Props/Jugs_Preset_02", new Vector3(r.xMax - 2f, High, r.yMin + 1.5f), 0f);
                Put(parent, "Props/Barrels_Preset_03", new Vector3(r.xMax - 1.8f, High, r.yMax - 3.2f), 20f);
            }

            // small green lamps on the railing posts at the top of every staircase
            foreach (var kv in grid)
            {
                if (kv.Value.kind != Kind.Stair) continue;
                Vector2 u = kv.Value.up;
                Vector3 side = new Vector3(u.y, 0f, u.x);
                Vector3 top = Centre(kv.Key, High) + new Vector3(u.x, 0f, u.y) * (Cell * 0.5f);
                foreach (var sgn in new[] { -1f, 1f })
                {
                    var lamp = Put(parent, "Props/Lamp_01", top + side * sgn * (Cell * 0.5f - 0.2f) + Vector3.up * 1.1f, 0f);
                    Tint(lamp, Green, 1.6f);
                }
            }
        }

        // ------------------------------------------------------------------ pillars under the floor
        private static void BuildSupports()
        {
            var parent = Group(abyss, "Support Pillars");
            var rnd = new System.Random(4);
            foreach (var kv in grid)
            {
                var c = kv.Key;
                bool edge = false;
                foreach (var d in Dirs) if (!grid.ContainsKey(c + d)) edge = true;
                if (!edge || ((c.x + c.y) & 1) != 0) continue;
                float y = kv.Value.top - BlockHeight;
                for (int k = 1; k <= 3; k++)
                {
                    var col = Put(parent, "Columns/Column_04", Centre(c, y - k * 12f * 1f), rnd.Next(4) * 90f, false);
                    if (col != null) col.transform.localScale = new Vector3(1.8f, 1f, 1.8f);
                }
            }
        }

        // ------------------------------------------------------------------ the green abyss
        private static void BuildAbyss()
        {
            // bounds of the whole layout
            float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
            foreach (var c in grid.Keys)
            {
                minX = Mathf.Min(minX, c.x * Cell - Cell); maxX = Mathf.Max(maxX, c.x * Cell + Cell);
                minZ = Mathf.Min(minZ, c.y * Cell - Cell); maxZ = Mathf.Max(maxZ, c.y * Cell + Cell);
            }
            var area = Rect.MinMaxRect(minX, minZ, maxX, maxZ);
            var rnd = new System.Random(9);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

            // 9 Dec (v3, after Kerem's reference picture): a forest of tall stone spires rising out of the depths,
            // their tops at different heights below the walkways, plus loose rocks hanging in the fog.
            var spires = Group(abyss, "Stone Spires");
            int placed = 0, tries = 0;
            while (placed < 75 && tries++ < 4000)
            {
                bool outer = placed >= 45; // the second batch rings the level further out, and some rise higher
                var p = outer ? new Vector2(R(area.xMin - 45f, area.xMax + 45f), R(area.yMin - 45f, area.yMax + 45f))
                              : new Vector2(R(area.xMin - 8f, area.xMax + 8f), R(area.yMin - 8f, area.yMax + 8f));
                if (NearFloor(p, outer ? 12f : 3f)) continue;
                bool south = p.y < area.yMin + 4f; // behind the camera: keep these low so they never block the view
                float top = outer && !south ? R(-14f, 3f) : R(-30f, -9f);
                Spire(spires, new Vector3(p.x, top, p.y), outer ? R(2.6f, 4.2f) : R(1.6f, 3.2f), rnd);
                placed++;
            }

            var rocks = Group(abyss, "Floating Rocks");
            string[] rockPieces = { "Base/Base_Ruined_01", "Base/Base_Ruined_02", "Base/Base_Ruined_03", "Base/Base_Ruined_04",
                                    "Columns/Damaged_Column_01", "Columns/Damaged_Column_04" };
            placed = 0; tries = 0;
            while (placed < 26 && tries++ < 2000)
            {
                var p = new Vector2(R(area.xMin - 20f, area.xMax + 20f), R(area.yMin - 20f, area.yMax + 20f));
                if (NearFloor(p, 4f)) continue;
                var go = Put(rocks, rockPieces[rnd.Next(rockPieces.Length)], new Vector3(p.x, R(-24f, -9f), p.y), 0f, false);
                if (go == null) continue;
                go.transform.rotation = Quaternion.Euler(R(0f, 360f), R(0f, 360f), R(0f, 360f));
                go.transform.localScale = Vector3.one * R(0.5f, 1.1f); NoShadows(go);
                placed++;
            }

            // layers of haze, starting well below the walkways: the first metres stay clear, then it fades out
            var hazeMat = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/F2Haze.mat");
            if (hazeMat != null) hazeMat.SetColor("_BaseColor", new Color(FogColor.r * 1.4f, FogColor.g * 1.4f, FogColor.b * 1.4f, 0.42f));
            var haze = Group(abyss, "Haze Layers");
            float sheet = Mathf.Max(area.width, area.height) + 200f;
            foreach (float y in new[] { -13f, -21f, -30f, -42f, -56f })
                Sheet(haze, "Haze", hazeMat, new Vector3(area.center.x, y, area.center.y), sheet);

            // green-teal glow from deep down (lower and softer than before)
            var glow = Group(abyss, "Green Glow From Below");
            var glowMat = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/F2Glow.mat");
            Sheet(glow, "Deep Glow", glowMat, new Vector3(area.center.x, -62f, area.center.y), Mathf.Max(area.width, area.height) + 160f);
            for (int i = 0; i < 12; i++)
            {
                Vector2 p; int t = 0;
                do p = new Vector2(R(area.xMin, area.xMax), R(area.yMin, area.yMax)); while (NearFloor(p, 2f) && t++ < 50);
                Sheet(glow, "Glow", glowMat, new Vector3(p.x, R(-27f, -19f), p.y), R(14f, 24f));
                var l = new GameObject("Green Light").AddComponent<Light>();
                l.transform.SetParent(glow, false);
                l.transform.position = new Vector3(p.x, -13f, p.y);
                l.type = LightType.Point; l.color = i % 3 == 0 ? LightBlue : Color.Lerp(Green, Blue, 0.3f); l.range = 22f; l.intensity = 3.5f; l.shadows = LightShadows.None;
            }

            // mist: thin clouds over the floor, banks deep between the spires, deep fog far down
            var mist = Group(abyss, "Mist");
            var m = AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/F2Mist.mat");
            Mist(mist, "Low Mist (floor)", m, new Vector3(area.center.x, High + 0.4f, area.center.y), new Vector3(area.width, 0.6f, area.height),
                 3.5f, 8f, 0.07f, 9f, new Color(0.55f, 0.85f, 0.7f));
            Mist(mist, "Fog Between The Spires", m, new Vector3(area.center.x, -15f, area.center.y), new Vector3(area.width + 40f, 8f, area.height + 40f),
                 12f, 26f, 0.4f, 50f, new Color(0.2f, 0.52f, 0.46f));
            Mist(mist, "Deep Fog", m, new Vector3(area.center.x, -32f, area.center.y), new Vector3(area.width + 100f, 12f, area.height + 100f),
                 16f, 34f, 0.38f, 20f, new Color(0.1f, 0.28f, 0.25f));
            // 9 Dec v4: thin light-blue streaks between the green banks (Kerem: a little blue, not covering the green)
            Mist(mist, "Pale Blue Mist", m, new Vector3(area.center.x, -10f, area.center.y), new Vector3(area.width + 40f, 6f, area.height + 40f),
                 8f, 18f, 0.14f, 14f, LightBlue);
            var wisps = Mist(mist, "Rising Wisps", m, new Vector3(area.center.x, -9f, area.center.y), new Vector3(area.width, 2f, area.height),
                 1.5f, 3.5f, 0.15f, 10f, new Color(0.5f, 1f, 0.8f));
            var v = wisps.velocityOverLifetime; v.y = new ParticleSystem.MinMaxCurve(0.4f, 1f);
            wisps.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.Billboard;
        }

        // things deep in the abyss must not throw shadows on the walkways
        private static void NoShadows(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // one spire: Column_04 pieces (12 m each, stretched to 24 m) stacked from far below up to 'top',
        // usually with a broken piece on top
        private static void Spire(Transform parent, Vector3 top, float width, System.Random rnd)
        {
            const float segment = 24f;
            float yaw = rnd.Next(4) * 90f;
            bool broken = rnd.NextDouble() < 0.6;
            float bodyTop = broken ? top.y - 4f * width / 1.8f : top.y;
            for (float y = bodyTop - segment; y > -85f - segment; y -= segment)
            {
                var col = Put(parent, "Columns/Column_04", new Vector3(top.x, y, top.z), yaw, false);
                if (col != null) { col.transform.localScale = new Vector3(width, 2f, width); NoShadows(col); }
            }
            if (broken)
            {
                var cap = Put(parent, "Columns/Damaged_Column_0" + (rnd.NextDouble() < 0.5 ? "1" : "2"), new Vector3(top.x, bodyTop, top.z), rnd.Next(360), false);
                if (cap != null) { cap.transform.localScale = new Vector3(width / 1.2f * 1.6f, width / 1.8f * 1.6f, width / 1.2f * 1.6f); NoShadows(cap); }
            }
        }

        private static bool NearFloor(Vector2 p, float margin)
        {
            foreach (var c in grid.Keys)
                if (Mathf.Abs(p.x - c.x * Cell) < Cell * 0.5f + margin && Mathf.Abs(p.y - c.y * Cell) < Cell * 0.5f + margin) return true;
            return false;
        }

        // ------------------------------------------------------------------ player, spawn points, exit, spawner
        private static void PlaceGameplay()
        {
            var player = GameObject.Find("Player");
            if (player != null)
            {
                Undo.RecordObject(player.transform, "Move player");
                player.transform.position = new Vector3(-44f, High + 1f, 0f);
                player.transform.rotation = Quaternion.Euler(0f, 90f, 0f); // facing the hall
            }

            // 9 Dec: enemies come out of the ghost portals (two points on each, enemies appear within 1.1 m)
            var spawns = new List<Vector3>();
            foreach (var p in PortalSpots) { spawns.Add(p + Vector3.left * 0.4f); spawns.Add(p + Vector3.right * 0.4f); }
            var points = new List<EnemySpawnPoint>(Object.FindObjectsByType<EnemySpawnPoint>());
            points.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            Transform parent = points.Count > 0 ? points[0].transform.parent : null;
            while (points.Count < spawns.Count)
            {
                var go = new GameObject("SpawnPoint_" + (points.Count + 1));
                go.transform.SetParent(parent, false);
                Undo.RegisterCreatedObjectUndo(go, "Spawn point");
                points.Add(go.AddComponent<EnemySpawnPoint>());
            }
            for (int i = 0; i < points.Count; i++)
            {
                Undo.RecordObject(points[i].transform, "Move spawn point");
                points[i].transform.position = spawns[i % spawns.Count];
                Undo.RecordObject(points[i], "Spawn radius");
                points[i].radius = 1.1f;
            }

            foreach (var exit in Object.FindObjectsByType<LevelExit>())
            {
                Undo.RecordObject(exit.transform, "Move exit");
                exit.transform.position = new Vector3(0f, High + 0.5f, 0f); // on top of the altar
            }
            var spawner = Object.FindAnyObjectByType<WaveSpawner>();
            if (spawner != null) { Undo.RecordObject(spawner.transform, "Move spawner"); spawner.transform.position = new Vector3(0f, High, 0f); }
        }

        private static void SetMood()
        {
            var getter = typeof(RenderSettings).GetMethod("GetRenderSettings", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var rs = getter != null ? (Object)getter.Invoke(null, null) : null;
            if (rs != null) Undo.RecordObject(rs, "Fog");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogDensity = 0.027f; // 9 Dec: thicker, the floor stays clear but the depths fade out
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Ambient;
            var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            if (cam != null)
            {
                Undo.RecordObject(cam, "Background");
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = FogColor * 0.85f;
                cam.farClipPlane = Mathf.Max(cam.farClipPlane, 200f);
            }
            foreach (var l in Object.FindObjectsByType<Light>())
            {
                if (l.type != LightType.Directional) continue;
                Undo.RecordObject(l, "Moonlight");
                l.color = new Color(0.62f, 0.82f, 0.78f); // cold, a little green
                l.intensity = 0.7f;
            }
        }

        // ------------------------------------------------------------------ own materials (Art/Environment/Floor2)
        private static void EnsureArt()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Art/Environment")) AssetDatabase.CreateFolder("Assets/Art", "Environment");
            if (!AssetDatabase.IsValidFolder(ArtFolder)) AssetDatabase.CreateFolder("Assets/Art/Environment", "Floor2");
            string texPath = ArtFolder + "/F2Soft.png";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(texPath) == null)
            {
                var tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
                for (int y = 0; y < 256; y++)
                    for (int x = 0; x < 256; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(127.5f, 127.5f)) / 128f;
                        float a = Mathf.Clamp01(1f - d); a *= a;
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                tex.Apply();
                System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(texPath);
            }
            var soft = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            Particles(ArtFolder + "/F2Glow.mat", soft, new Color(Green.r * 0.6f, Green.g * 0.8f, Green.b * 0.6f, 0.8f), true);
            Particles(ArtFolder + "/F2Mist.mat", soft, Color.white, false);
            Particles(ArtFolder + "/F2Haze.mat", null, new Color(FogColor.r * 1.6f, FogColor.g * 1.6f, FogColor.b * 1.6f, 0.42f), false);
            GreenCarpetMaterial();

            // 9 Dec v4
            Particles(ArtFolder + "/F2Spark.mat", soft, Color.white, true);
            Particles(ArtFolder + "/F2Runes.mat", Pattern(ArtFolder + "/F2Runes.png", false), new Color(0.45f, 1f, 0.65f, 0.55f), true);
            Particles(ArtFolder + "/F2Portal.mat", Pattern(ArtFolder + "/F2Portal.png", true), new Color(0.4f, 0.95f, 0.85f, 0.8f), true);
            string chainPath = ArtFolder + "/F2Chain.mat";
            var chain = AssetDatabase.LoadAssetAtPath<Material>(chainPath);
            if (chain == null) { chain = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(chain, chainPath); }
            chain.SetColor("_BaseColor", new Color(0.13f, 0.15f, 0.14f));
            chain.SetFloat("_Metallic", 0.85f);
            chain.SetFloat("_Smoothness", 0.5f);
            EditorUtility.SetDirty(chain);

            // 10 Dec: the finer altar ring (outer rune band + inner star), each as a carved (dark) and a glowing picture
            var carveCol = new Color(0.03f, 0.06f, 0.05f, 0.75f);
            var glowCol = new Color(0.3f, 1f, 0.4f, 0.95f); // 11 Dec (Kerem): one bright green, no colour changes
            Particles(ArtFolder + "/F2RuneCarve.mat", RuneArt(ArtFolder + "/F2RuneOuterCarve.png", true, true), carveCol, false);
            Particles(ArtFolder + "/F2RuneCarveInner.mat", RuneArt(ArtFolder + "/F2RuneInnerCarve.png", false, true), carveCol, false);
            Particles(ArtFolder + "/F2RuneGlowOuter.mat", RuneArt(ArtFolder + "/F2RuneOuterGlow.png", true, false), glowCol, true);
            Particles(ArtFolder + "/F2RuneGlowInner.mat", RuneArt(ArtFolder + "/F2RuneInnerGlow.png", false, false), glowCol, true);
            Particles(ArtFolder + "/F2RuneGlyphs.mat", RuneGlyphSheet(ArtFolder + "/F2RuneGlyphs.png"), new Color(1f, 1f, 1f, 0.9f), true);

            // 9 Dec v5
            Particles(ArtFolder + "/F2Ghost.mat", Painted(ArtFolder + "/F2Ghost.png", 0), new Color(0.7f, 1f, 0.95f, 0.5f), true);
            Particles(ArtFolder + "/F2Web.mat", Painted(ArtFolder + "/F2Web.png", 1), new Color(0.9f, 0.95f, 0.92f, 0.75f), false);
            AssetDatabase.LoadAssetAtPath<Material>(ArtFolder + "/F2Web.mat").SetFloat("_Cull", 0f); // seen from both sides
            Particles(ArtFolder + "/F2Moss.mat", Painted(ArtFolder + "/F2Moss.png", 2), new Color(0.2f, 0.46f, 0.15f, 0.95f), false);
        }

        // 10 Dec: the altar ring, drawn finely at 1024 px. outer: a band of 40 runes between double rings with 120 ticks
        // round the rim; inner: an eight-pointed star in a ring, a six-pointed star, small circles and spokes.
        // carved: wider, solid lines (the cut in the stone); glow: thin lines with a soft halo, worn unevenly.
        private static Texture2D RuneArt(string path, bool outerPart, bool carved)
        {
            var have = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (have != null) return have;
            const int N = 1024;
            const int Glyphs = 40, Ticks = 120;
            var rings = new List<float>();
            var segs = new List<Vector4>();                // inner part: tested everywhere
            var glyphSegs = new List<Vector4>[Glyphs];      // outer part: one list per rune, tested only near it
            var circles = new List<Vector3>();              // small circles (x, y, radius)
            if (outerPart)
            {
                rings.AddRange(new[] { 0.985f, 0.955f, 0.935f, 0.775f, 0.755f, 0.715f });
                var rnd = new System.Random(17);
                for (int k = 0; k < Glyphs; k++)
                {
                    glyphSegs[k] = new List<Vector4>();
                    float a = (k + 0.5f) * Mathf.PI * 2f / Glyphs;
                    var n = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); var t = new Vector2(-n.y, n.x);
                    Vector2 P(float along, float up) => n * (0.855f + up) + t * along; // up: radial (-0.055..0.055), along: tangential
                    float sx = (rnd.Next(3) - 1) * 0.012f;
                    glyphSegs[k].Add(V(P(sx, -0.055f), P(sx, 0.055f)));               // the stem
                    int branches = 1 + rnd.Next(3);
                    for (int b = 0; b < branches; b++)
                    {
                        float y0 = (rnd.Next(3) - 1) * 0.04f, side = rnd.Next(2) == 0 ? -1f : 1f;
                        switch (rnd.Next(4))
                        {
                            case 0: glyphSegs[k].Add(V(P(sx, y0), P(sx + side * 0.022f, y0 + 0.03f))); break;  // diagonal up
                            case 1: glyphSegs[k].Add(V(P(sx, y0), P(sx + side * 0.022f, y0 - 0.03f))); break;  // diagonal down
                            case 2: glyphSegs[k].Add(V(P(sx, y0), P(sx + side * 0.022f, y0))); break;          // straight out
                            default: // a little chevron
                                glyphSegs[k].Add(V(P(sx, y0 + 0.025f), P(sx + side * 0.02f, y0)));
                                glyphSegs[k].Add(V(P(sx + side * 0.02f, y0), P(sx, y0 - 0.025f))); break;
                        }
                    }
                }
            }
            else
            {
                rings.AddRange(new[] { 0.62f, 0.6f, 0.42f, 0.12f });
                for (int k = 0; k < 8; k++) // two squares make the eight-pointed star
                {
                    float a0 = k * Mathf.PI / 4f, a1 = a0 + Mathf.PI / 2f;
                    segs.Add(V(Polar(0.6f, a0), Polar(0.6f, a1)));
                }
                for (int k = 0; k < 6; k++) // six-pointed star inside
                {
                    float a0 = Mathf.PI / 2f + k * Mathf.PI / 3f, a1 = a0 + Mathf.PI * 2f / 3f;
                    segs.Add(V(Polar(0.42f, a0), Polar(0.42f, a1)));
                }
                for (int k = 0; k < 8; k++)
                {
                    float a = (k + 0.5f) * Mathf.PI / 4f;
                    var c = Polar(0.51f, a); circles.Add(new Vector3(c.x, c.y, 0.032f));    // small circles between the star points
                    segs.Add(V(Polar(0.12f, a), Polar(0.21f, a)));                         // short spokes from the middle
                }
                circles.Add(new Vector3(0f, 0f, 0.05f));
            }

            float core = carved ? 0.0075f : 0.0032f, edge = carved ? 0.004f : 0.002f;
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    var p = new Vector2((x + 0.5f) / N * 2f - 1f, (y + 0.5f) / N * 2f - 1f);
                    float r = p.magnitude;
                    if (r > 1f || (outerPart && r < 0.68f) || (!outerPart && r > 0.66f)) continue;
                    float d = 9f;
                    foreach (var ring in rings) d = Mathf.Min(d, Mathf.Abs(r - ring));
                    float ang = Mathf.Atan2(p.y, p.x); if (ang < 0f) ang += Mathf.PI * 2f;
                    if (outerPart)
                    {
                        if (r > 0.955f && r < 0.985f) // ticks; every fifth one reaches down to the inner rim ring
                        {
                            float step = Mathf.PI * 2f / Ticks;
                            int k = Mathf.RoundToInt(ang / step);
                            if (k % 5 == 0 || r > 0.965f) d = Mathf.Min(d, r * Mathf.Abs(ang - k * step));
                        }
                        if (r > 0.78f && r < 0.93f)
                        {
                            int g = Mathf.FloorToInt(ang / (Mathf.PI * 2f / Glyphs));
                            for (int o = -1; o <= 1; o++)
                                foreach (var s in glyphSegs[((g + o) % Glyphs + Glyphs) % Glyphs]) d = Mathf.Min(d, SegDist(p, s));
                        }
                        // little dots between the runes
                        float dotStep = Mathf.PI * 2f / Glyphs;
                        int dk = Mathf.RoundToInt(ang / dotStep);
                        d = Mathf.Min(d, Mathf.Max(0f, (p - Polar(0.855f, dk * dotStep)).magnitude - 0.006f));
                    }
                    else
                    {
                        foreach (var s in segs) d = Mathf.Min(d, SegDist(p, s));
                        foreach (var c in circles) d = Mathf.Min(d, Mathf.Abs((p - new Vector2(c.x, c.y)).magnitude - c.z));
                    }
                    float a = Mathf.Clamp01((core + edge - d) / edge);
                    if (!carved)
                    {
                        a = Mathf.Max(a, 0.3f * Mathf.Exp(-d / 0.012f));
                        float u = (p.x + 1f) * 0.5f, v = (p.y + 1f) * 0.5f;
                        a *= (0.5f + 0.5f * Mathf.PerlinNoise(u * 7f + 3f, v * 7f)) * (0.85f + 0.15f * Mathf.PerlinNoise(u * 40f, v * 40f));
                    }
                    if (a > 0f) px[y * N + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true);
            tex.SetPixels(px); tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp != null) { imp.wrapMode = TextureWrapMode.Clamp; imp.alphaIsTransparency = true; imp.maxTextureSize = 1024; imp.anisoLevel = 4; imp.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // 11 Dec: 16 glowing rune letters on a 4x4 sheet (1024 px, 256 px each) for the floating runes
        private static Texture2D RuneGlyphSheet(string path)
        {
            var have = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (have != null) return have;
            const int N = 1024, C = 256;
            var px = new Color[N * N];
            var rnd = new System.Random(29);
            for (int k = 0; k < 16; k++)
            {
                var segs = new List<Vector4>();
                var rings = new List<Vector3>();
                float sx = (rnd.Next(3) - 1) * 0.12f;
                segs.Add(V(new Vector2(sx, -0.7f), new Vector2(sx, 0.7f)));          // stem
                int branches = 2 + rnd.Next(3);
                for (int b = 0; b < branches; b++)
                {
                    float y0 = (rnd.Next(5) - 2) * 0.3f, side = rnd.Next(2) == 0 ? -1f : 1f;
                    switch (rnd.Next(5))
                    {
                        case 0: segs.Add(V(new Vector2(sx, y0), new Vector2(sx + side * 0.45f, y0 + 0.4f))); break;
                        case 1: segs.Add(V(new Vector2(sx, y0), new Vector2(sx + side * 0.45f, y0 - 0.4f))); break;
                        case 2: segs.Add(V(new Vector2(sx, y0), new Vector2(sx + side * 0.45f, y0))); break;
                        case 3: segs.Add(V(new Vector2(sx, y0 + 0.3f), new Vector2(sx + side * 0.4f, y0)));
                                segs.Add(V(new Vector2(sx + side * 0.4f, y0), new Vector2(sx, y0 - 0.3f))); break;
                        default: rings.Add(new Vector3(sx + side * 0.3f, y0, 0.16f)); break;
                    }
                }
                int ox = (k % 4) * C, oy = (k / 4) * C;
                for (int y = 0; y < C; y++)
                    for (int x = 0; x < C; x++)
                    {
                        var p = new Vector2((x + 0.5f) / C * 2f - 1f, (y + 0.5f) / C * 2f - 1f) * 1.15f;
                        float d = 9f;
                        foreach (var sg in segs) d = Mathf.Min(d, SegDist(p, sg));
                        foreach (var c in rings) d = Mathf.Min(d, Mathf.Abs((p - new Vector2(c.x, c.y)).magnitude - c.z));
                        float a = Mathf.Clamp01((0.075f - d) / 0.035f);                 // the line
                        a = Mathf.Max(a, 0.45f * Mathf.Exp(-d / 0.09f));               // its glow
                        a *= Mathf.Clamp01((1.1f - Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.y))) * 6f); // nothing at the tile edges
                        if (a > 0.004f) px[(oy + y) * N + ox + x] = new Color(1f, 1f, 1f, a);
                    }
            }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, true);
            tex.SetPixels(px); tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp != null) { imp.wrapMode = TextureWrapMode.Clamp; imp.alphaIsTransparency = true; imp.maxTextureSize = 1024; imp.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Vector4 V(Vector2 a, Vector2 b) => new Vector4(a.x, a.y, b.x, b.y);
        private static Vector2 Polar(float r, float a) => new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        private static float SegDist(Vector2 p, Vector4 s)
        {
            var A = new Vector2(s.x, s.y); var ab = new Vector2(s.z, s.w) - A;
            float h = Mathf.Clamp01(Vector2.Dot(p - A, ab) / ab.sqrMagnitude);
            return (p - A - ab * h).magnitude;
        }

        // 0: a ghost (round head, body trailing into wisps, dark eyes), 1: a cobweb, 2: a blotch of moss
        private static Texture2D Painted(string path, int kind)
        {
            var have = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (have != null) return have;
            const int N = 256;
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float u = (x + 0.5f) / N, v = (y + 0.5f) / N, a = 0f;
                    if (kind == 0)
                    {
                        // body: a column that is widest at the head and frays into three tails at the bottom
                        float cx = u - 0.5f;
                        float head = 1f - Mathf.Clamp01((new Vector2(cx, (v - 0.68f) * 0.95f).magnitude - 0.2f) / 0.06f);
                        float width = Mathf.Lerp(0.08f, 0.24f, Mathf.Clamp01((v - 0.08f) / 0.6f));
                        width *= 0.75f + 0.25f * Mathf.Cos(cx * 30f + v * 6f);
                        float body = v < 0.7f ? Mathf.Clamp01((width - Mathf.Abs(cx)) / 0.05f) * Mathf.Clamp01((v - 0.05f) / 0.35f) : 0f;
                        a = Mathf.Max(head, body);
                        // eyes and mouth
                        float eyes = Mathf.Min(new Vector2(u - 0.43f, (v - 0.7f) * 0.7f).magnitude, new Vector2(u - 0.57f, (v - 0.7f) * 0.7f).magnitude);
                        float mouth = new Vector2((u - 0.5f) * 1.4f, v - 0.6f).magnitude;
                        if (eyes < 0.035f || mouth < 0.03f) a *= 0.1f;
                        a *= 0.55f + 0.45f * v; // fainter towards the tail
                    }
                    else if (kind == 1)
                    {
                        // spokes from one corner (0,1) and arcs across them, with a little sag
                        var p = new Vector2(u - 0.5f, 1f - v) * 1.6f; // spokes fan down from the top middle (the corner), arcs across them
                        float r = p.magnitude, th = Mathf.Atan2(p.y, p.x);
                        float spoke = Mathf.Abs(Mathf.Sin(th * 7f)) * r;
                        float arc = Mathf.Abs(Mathf.Sin((r + 0.02f * Mathf.Sin(th * 14f)) * 52f));
                        float line = Mathf.Max(Mathf.Clamp01(1f - spoke / 0.006f), Mathf.Clamp01(1f - arc / 0.06f) * 0.8f);
                        a = line * Mathf.Clamp01((1f - r) / 0.25f);
                    }
                    else
                    {
                        float d = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
                        float n = Mathf.PerlinNoise(u * 6f, v * 6f) * 0.6f + Mathf.PerlinNoise(u * 18f + 5f, v * 18f) * 0.4f;
                        a = Mathf.Clamp01((n - d * 0.42f) * 3.5f) * Mathf.Clamp01((1f - d) * 4f);
                    }
                    float shade = kind == 2 ? 0.7f + 0.3f * Mathf.PerlinNoise(u * 30f, v * 30f) : 1f;
                    px[y * N + x] = new Color(shade, shade, shade, Mathf.Clamp01(a));
                }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            tex.SetPixels(px); tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            if (imp != null) { imp.wrapMode = TextureWrapMode.Clamp; imp.alphaIsTransparency = true; imp.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // White-on-transparent pictures drawn here, once: the altar's rune ring (rings, a six-pointed star, 16 little glyphs)
        // or a ghost portal swirl (three spiral arms in a ring).
        private static Texture2D Pattern(string path, bool swirl)
        {
            var have = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (have != null) return have;
            const int N = 512;
            var segs = new List<Vector4>();
            var rings = new List<float>();
            if (!swirl)
            {
                rings.AddRange(new[] { 0.95f, 0.70f, 0.5f, 0.18f });
                var rnd = new System.Random(3);
                for (int k = 0; k < 16; k++)
                {
                    float a = k * Mathf.PI * 2f / 16f;
                    var n = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    var t = new Vector2(-n.y, n.x);
                    Vector2 c = n * 0.825f;
                    for (int s = 0; s < 3; s++)
                    {
                        Vector2 p = c + t * ((rnd.Next(3) - 1) * 0.04f) + n * ((rnd.Next(3) - 1) * 0.055f);
                        Vector2 q;
                        do q = c + t * ((rnd.Next(3) - 1) * 0.04f) + n * ((rnd.Next(3) - 1) * 0.055f); while (q == p);
                        segs.Add(new Vector4(p.x, p.y, q.x, q.y));
                    }
                }
                for (int k = 0; k < 6; k++) // two triangles
                {
                    float a0 = Mathf.PI / 2f + k * Mathf.PI / 3f, a1 = a0 + Mathf.PI * 2f / 3f;
                    segs.Add(new Vector4(Mathf.Cos(a0) * 0.5f, Mathf.Sin(a0) * 0.5f, Mathf.Cos(a1) * 0.5f, Mathf.Sin(a1) * 0.5f));
                }
                for (int k = 0; k < 48; k++) // ticks on the outer ring
                {
                    float a = k * Mathf.PI * 2f / 48f;
                    segs.Add(new Vector4(Mathf.Cos(a) * 0.92f, Mathf.Sin(a) * 0.92f, Mathf.Cos(a) * 0.95f, Mathf.Sin(a) * 0.95f));
                }
            }
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false);
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    var p = new Vector2((x + 0.5f) / N * 2f - 1f, (y + 0.5f) / N * 2f - 1f);
                    float r = p.magnitude, a;
                    if (swirl)
                    {
                        float th = Mathf.Atan2(p.y, p.x);
                        float arms = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(3f * th + 10f * r), 3f);
                        a = arms * Mathf.Clamp01((1f - r) * 3f) * Mathf.Clamp01(r * 4f) + Mathf.Exp(-Mathf.Abs(r - 0.92f) / 0.025f) * 0.9f
                            + Mathf.Clamp01(1f - r / 0.35f) * 0.5f;
                    }
                    else
                    {
                        float d = 9f;
                        foreach (var ring in rings) d = Mathf.Min(d, Mathf.Abs(r - ring));
                        foreach (var s in segs)
                        {
                            var A = new Vector2(s.x, s.y); var ab = new Vector2(s.z, s.w) - A;
                            float h = Mathf.Clamp01(Vector2.Dot(p - A, ab) / ab.sqrMagnitude);
                            d = Mathf.Min(d, (p - A - ab * h).magnitude);
                        }
                        a = Mathf.Clamp01((0.016f - d) / 0.006f) + 0.4f * Mathf.Exp(-d / 0.03f);
                    }
                    if (r > 1f) a = 0f;
                    px[y * N + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(a));
                }
            tex.SetPixels(px); tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // A green copy of the carved panel (Tala's Floor 3 carpets/wall panels are red). Her texture and material
        // are only read: the copy is made once into Art/Environment/Floor2.
        private const string PanelPrefab = "Assets/Prefabs/Made Models/CarvedPanel.prefab";
        private const string PanelMaterial = "Assets/Art/Environment/CarvedPanel/CarvedPanel.mat";
        private static Material greenPanel;

        private static void GreenCarpetMaterial()
        {
            string texPath = ArtFolder + "/F2Carpet_Albedo.png";
            string matPath = ArtFolder + "/F2Carpet.mat";
            greenPanel = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (greenPanel != null) return;
            var src = AssetDatabase.LoadAssetAtPath<Material>(PanelMaterial);
            if (src == null) { Debug.LogWarning("[Hollow Tower] CarvedPanel material not found: no green carpets."); return; }
            var tex = src.GetTexture("_BaseMap") as Texture2D;
            if (tex != null && AssetDatabase.LoadAssetAtPath<Texture2D>(texPath) == null)
            {
                // read the picture through a render texture (works even if the texture isn't readable)
                var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                Graphics.Blit(tex, rt);
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var copy = new Texture2D(tex.width, tex.height, TextureFormat.RGBA32, false);
                copy.ReadPixels(new Rect(0, 0, tex.width, tex.height), 0, 0); copy.Apply();
                RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
                var px = copy.GetPixels();
                for (int i = 0; i < px.Length; i++)
                {
                    Color.RGBToHSV(px[i], out float h, out float s, out float v);
                    // the wine-red cloth becomes deep green; the gold (yellow-orange) trim stays gold
                    if (s > 0.12f && (h < 0.06f || h > 0.75f))
                    {
                        var g = Color.HSVToRGB(0.38f, Mathf.Min(1f, s * 1.05f), v * 0.95f);
                        px[i] = new Color(g.r, g.g, g.b, px[i].a);
                    }
                }
                copy.SetPixels(px); copy.Apply();
                System.IO.File.WriteAllBytes(texPath, copy.EncodeToPNG());
                Object.DestroyImmediate(copy);
                AssetDatabase.ImportAsset(texPath);
            }
            greenPanel = new Material(src);
            var green = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (green != null) { greenPanel.SetTexture("_BaseMap", green); if (greenPanel.HasProperty("_MainTex")) greenPanel.SetTexture("_MainTex", green); }
            AssetDatabase.CreateAsset(greenPanel, matPath);
        }

        private static GameObject GreenPanel(Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PanelPrefab);
            if (prefab == null) { if (!missing.Contains(PanelPrefab)) missing.Add(PanelPrefab); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            if (greenPanel != null) foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = greenPanel;
            return go;
        }

        // the panel (0.91 x 3 m, standing, pivot at its bottom) laid flat: starts at 'from', star end towards 'dir'
        private static void Carpet(Transform parent, Vector3 from, Vector3 dir, float width)
        {
            var go = GreenPanel(parent);
            if (go == null) return;
            float s = width / 0.91f;
            go.transform.SetPositionAndRotation(from + Vector3.up * 0.075f, Quaternion.LookRotation(Vector3.down, dir));
            go.transform.localScale = new Vector3(s, s, 1f);
        }

        // the panel standing against a wall. 'edge' is the wall line, 'outward' points out of the room.
        private static void WallPanel(Transform parent, Vector3 edge, Vector3 outward)
        {
            var go = GreenPanel(parent);
            if (go == null) return;
            panelSpots.Add(edge);
            go.transform.SetPositionAndRotation(edge - outward * 0.9f + Vector3.up * 0.6f, Quaternion.LookRotation(outward, Vector3.up));
            go.transform.localScale = new Vector3(1.6f, 1.6f, 1f);
        }

        private static void Particles(string path, Texture2D tex, Color color, bool additive)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(m);
        }

        // ------------------------------------------------------------------ helpers
        private static Transform Group(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static GameObject Put(Transform parent, string path, Vector3 pos, float yaw, bool keepColliders = true)
            => PutAsset(parent, Pack + path + ".prefab", pos, yaw, keepColliders);

        // same as Put, for a prefab outside the Multistory Dungeons pack (full asset path)
        private static GameObject PutAsset(Transform parent, string path, Vector3 pos, float yaw, bool keepColliders = true)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) { if (!missing.Contains(path)) missing.Add(path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            if (!keepColliders)
            {
                foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return go;
        }

        private static void Tint(GameObject go, Color c, float intensityScale)
        {
            if (go == null) return;
            foreach (var l in go.GetComponentsInChildren<Light>(true)) { l.color = c; l.intensity *= intensityScale; }
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(c, Color.white, 0.35f), c);
                var col = ps.colorOverLifetime;
                if (col.enabled) col.color = new ParticleSystem.MinMaxGradient(Color.white);
            }
        }

        private static Bounds Bounds(GameObject go)
        {
            var b = new Bounds(go.transform.position, Vector3.zero);
            bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        private static void Sheet(Transform parent, string name, Material m, Vector3 pos, float size)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = name;
            q.transform.SetParent(parent, false);
            q.transform.position = pos;
            q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            q.transform.localScale = Vector3.one * size;
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static ParticleSystem Mist(Transform parent, string name, Material m, Vector3 pos, Vector3 box, float minSize, float maxSize,
                                           float alpha, float rate, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(14f, 24f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(color.r, color.g, color.b, alpha);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            var em = ps.emission; em.rateOverTime = rate;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = box;
            var vel = ps.velocityOverLifetime; vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.02f, 0.05f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.sortingFudge = 10f;
            return ps;
        }
    }
}
