// AI-assisted: Claude (Anthropic) wrote this script.
// Team changes: (none yet)
// 14 Dec (Tala: "add the enemies to the new Floor 1, put the long-range enemies on the high ground so they shoot down"):
//   Hollow Tower > Enemy Spawns With High Ground (Open Scene)
//   Scans the open level from above (rays every 0.75 m):
//     - the main floor = the most common floor height inside the object called "floor" (or the whole level)
//     - high ground   = flat patches (at least 1.5 x 1.5 m) 1.5 to 7 m above the main floor, close to it and with
//                       a clear line down to the floor, so an archer there can see you and you can see it
//   Then it removes the old EnemySpawnPoints and puts new ones: up to 6 on the main floor (spread out, away from
//   the Player) and up to 4 "High Ground" points (yellow) for Archers and Mages.
//   Nothing else in the level changes. Ctrl+Z undoes it; save the scene yourself (Ctrl+S).
//   Hollow Tower > Add High Ground Spawns (Open Scene): same scan, but keeps the scene's own spawn points and only
//   adds the high-ground ones (nothing changes if there is no high ground).

using System.Collections.Generic;
using System.Linq;
using HollowTower.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class HighGroundSpawns
    {
        private const float Step = 0.75f;
        private const int MaxFloor = 6, MaxHigh = 4;

        [MenuItem("Hollow Tower/Enemy Spawns With High Ground (Open Scene)")]
        public static void Run() => Make(true);

        // 14 Dec (Tala, Floors 2-4): keeps the scene's own spawn points and only adds high-ground ones.
        [MenuItem("Hollow Tower/Add High Ground Spawns (Open Scene)")]
        public static void AddOnly() => Make(false);

        private static void Make(bool replace)
        {
            Physics.SyncTransforms();
            var player = Object.FindAnyObjectByType<HollowTower.Player.PlayerController>();
            Vector3 start = player != null ? player.transform.position : Vector3.zero;

            // The area: the "floor" object, else everything with a collider near the player.
            Bounds floorArea;
            var floorRoot = Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude)
                .FirstOrDefault(t => t.parent == null && t.name.ToLowerInvariant() == "floor");
            if (floorRoot != null && TryBounds(floorRoot.gameObject, out floorArea)) { }
            else if (!TryBounds(null, out floorArea)) { Debug.Log("[Hollow Tower] No level found to scan."); return; }

            var scanArea = floorArea; scanArea.Expand(new Vector3(16f, 0f, 16f));
            float top = scanArea.max.y + 30f;

            // 1. Height under every grid point.
            var cells = new Dictionary<Vector2Int, float>();
            for (float x = scanArea.min.x; x <= scanArea.max.x; x += Step)
                for (float z = scanArea.min.z; z <= scanArea.max.z; z += Step)
                {
                    if (!Physics.Raycast(new Vector3(x, top, z), Vector3.down, out RaycastHit hit, 200f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (hit.normal.y < 0.85f) continue;
                    if (hit.collider.GetComponentInParent<HollowTower.Core.Health>() != null) continue;
                    if (PlayerOnlyWall.ShotsPassThrough(hit.collider)) continue;
                    cells[Key(x, z)] = hit.point.y;
                }
            if (cells.Count == 0) { Debug.Log("[Hollow Tower] The scan hit nothing (no colliders?)."); return; }

            // 2. Main floor height: the most common height inside the floor area.
            var inside = cells.Where(c => floorArea.Contains(new Vector3(Pos(c.Key).x, floorArea.center.y, Pos(c.Key).z))).ToList();
            if (inside.Count == 0) inside = cells.ToList();
            float main = inside.GroupBy(c => Mathf.Round(c.Value * 4f) / 4f).OrderByDescending(g => g.Count()).First().Key;
            var floorCells = cells.Where(c => Mathf.Abs(c.Value - main) < 0.3f && Flat(cells, c.Key, c.Value, 1)).Select(c => c.Key).ToList();
            if (floorCells.Count == 0) { Debug.Log("[Hollow Tower] Couldn't find the main floor."); return; }
            Vector3 floorMid = Vector3.zero;
            foreach (var k in floorCells) floorMid += Pos(k);
            floorMid /= floorCells.Count; floorMid.y = main;

            // 3. High ground: flat 3x3 patches 1.5-7 m above the floor, near it, with a clear line down.
            var highCells = new List<Vector3>();
            foreach (var c in cells)
            {
                float h = c.Value - main;
                if (h < 1.5f || h > 7f) continue;
                if (!Flat(cells, c.Key, c.Value, 1)) continue;
                Vector3 p = Pos(c.Key); p.y = c.Value;
                float near = floorCells.Min(k => (Pos(k) - new Vector3(p.x, 0f, p.z)).sqrMagnitude);
                if (near > 14f * 14f) continue;
                if (!ClearLine(p + Vector3.up * 1.4f, NearestFloor(floorCells, p, main) + Vector3.up * 1f)) continue;
                highCells.Add(p);
            }

            // 4. Pick spread-out points.
            var floorSpots = Spread(floorCells.Select(k => { var v = Pos(k); v.y = main; return v; })
                                              .Where(v => Vector3.Distance(v, start) > 8f).ToList(), MaxFloor, 4f, start);
            if (floorSpots.Count == 0)
                floorSpots = Spread(floorCells.Select(k => { var v = Pos(k); v.y = main; return v; }).ToList(), MaxFloor, 4f, start);
            var highSpots = Spread(highCells, MaxHigh, 4f, floorMid);
            if (!replace)
            {
                if (highSpots.Count == 0) { Debug.Log($"[Hollow Tower] No high ground found here (main floor at {main:0.00} m). Nothing changed."); return; }
                Undo.SetCurrentGroupName("Add High Ground Spawns");
                int g = Undo.GetCurrentGroup();
                var existing = Object.FindObjectsByType<EnemySpawnPoint>(FindObjectsInactive.Include);
                foreach (var e in existing) if (e != null && e.highGround) Undo.DestroyObjectImmediate(e.gameObject); // redo cleanly
                existing = Object.FindObjectsByType<EnemySpawnPoint>(FindObjectsInactive.Include);
                Transform par = existing.Length > 0 && existing[0].transform.parent != null ? existing[0].transform.parent : null;
                if (par == null)
                {
                    var pg = new GameObject("EnemySpawnPoints");
                    Undo.RegisterCreatedObjectUndo(pg, "Spawn points");
                    par = pg.transform;
                }
                int h = 0;
                foreach (var v in highSpots) Make(par, "Spawn High Ground " + (++h), v, true);
                Undo.CollapseUndoOperations(g);
                EditorSceneManager.MarkSceneDirty(par.gameObject.scene);
                Debug.Log($"[Hollow Tower] Kept {existing.Length} spawn points and added {highSpots.Count} on high ground ({string.Join(", ", highSpots.Select(v => $"{v.y - main:0.0} m up"))}). Ctrl+Z undoes it.");
                return;
            }

            // 5. Replace the old spawn points.
            Undo.SetCurrentGroupName("Enemy Spawns With High Ground");
            int group = Undo.GetCurrentGroup();
            var old = Object.FindObjectsByType<EnemySpawnPoint>(FindObjectsInactive.Include);
            Transform parent = old.Length > 0 && old[0].transform.parent != null ? old[0].transform.parent : null;
            foreach (var o in old) if (o != null) Undo.DestroyObjectImmediate(o.gameObject);
            if (parent == null)
            {
                var pgo = new GameObject("EnemySpawnPoints");
                Undo.RegisterCreatedObjectUndo(pgo, "Spawn points");
                parent = pgo.transform;
            }
            int n = 0;
            foreach (var v in floorSpots) Make(parent, "Spawn Floor " + (++n), v, false);
            n = 0;
            foreach (var v in highSpots) Make(parent, "Spawn High Ground " + (++n), v, true);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(parent.gameObject.scene);

            string highs = highSpots.Count == 0 ? "none found" : string.Join(", ", highSpots.Select(v => $"{v.y - main:0.0} m up"));
            Debug.Log($"[Hollow Tower] Main floor at {main:0.00} m. Removed {old.Length} old spawn points. Added {floorSpots.Count} on the floor and {highSpots.Count} on high ground ({highs}). Yellow = high ground (Archers and Mages). Save the scene (Ctrl+S) if it looks right; Ctrl+Z undoes it.");
        }

        private static void Make(Transform parent, string name, Vector3 pos, bool high)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Spawn point");
            go.transform.SetParent(parent, true);
            go.transform.position = pos + Vector3.up * 0.05f;
            var sp = go.AddComponent<EnemySpawnPoint>();
            sp.radius = high ? 0.4f : 1.5f;
            sp.highGround = high;
        }

        private static Vector2Int Key(float x, float z) => new Vector2Int(Mathf.RoundToInt(x / Step), Mathf.RoundToInt(z / Step));
        private static Vector3 Pos(Vector2Int k) => new Vector3(k.x * Step, 0f, k.y * Step);

        private static bool Flat(Dictionary<Vector2Int, float> cells, Vector2Int k, float y, int r)
        {
            for (int dx = -r; dx <= r; dx++)
                for (int dz = -r; dz <= r; dz++)
                    if (!cells.TryGetValue(new Vector2Int(k.x + dx, k.y + dz), out float h) || Mathf.Abs(h - y) > 0.3f) return false;
            return true;
        }

        private static Vector3 NearestFloor(List<Vector2Int> floor, Vector3 p, float main)
        {
            var best = floor.OrderBy(k => (Pos(k) - new Vector3(p.x, 0f, p.z)).sqrMagnitude).Skip(0).Take(1).First();
            var v = Pos(best);
            // a bit further in, so the line goes over the edge and down
            Vector3 dir = new Vector3(v.x - p.x, 0f, v.z - p.z).normalized;
            v += dir * 3f; v.y = main;
            return v;
        }

        private static bool ClearLine(Vector3 a, Vector3 b)
        {
            var hits = Physics.RaycastAll(a, (b - a).normalized, Vector3.Distance(a, b), ~0, QueryTriggerInteraction.Ignore);
            foreach (var h in hits)
            {
                if (PlayerOnlyWall.ShotsPassThrough(h.collider)) continue;
                if (h.collider.GetComponentInParent<HollowTower.Core.Health>() != null) continue;
                if (Vector3.Distance(h.point, b) < 0.6f) continue; // the floor itself
                return false;
            }
            return true;
        }

        /// <summary>Farthest-point picking: spread-out spots, first the one furthest from 'from'.</summary>
        private static List<Vector3> Spread(List<Vector3> candidates, int max, float minGap, Vector3 from)
        {
            var picked = new List<Vector3>();
            if (candidates.Count == 0) return picked;
            Vector3 first = candidates.OrderBy(v => (v - from).sqrMagnitude).First();
            if (from == Vector3.zero || candidates.Count < 3) first = candidates[candidates.Count / 2];
            picked.Add(first);
            while (picked.Count < max)
            {
                Vector3 best = default; float bestD = -1f;
                foreach (var v in candidates)
                {
                    float d = picked.Min(p => (p - v).sqrMagnitude);
                    if (d > bestD) { bestD = d; best = v; }
                }
                if (bestD < minGap * minGap) break;
                picked.Add(best);
            }
            return picked;
        }

        private static bool TryBounds(GameObject root, out Bounds b)
        {
            b = default;
            bool any = false;
            var cols = root != null ? root.GetComponentsInChildren<Collider>() : Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude);
            foreach (var c in cols)
            {
                if (c.isTrigger) continue;
                if (!any) { b = c.bounds; any = true; } else b.Encapsulate(c.bounds);
            }
            if (!any && root != null)
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
            return any;
        }
    }
}
