// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// 3 Dec (v2): also fixes walls and other flat pieces that touch face to face, tiles that are almost
//             (not exactly) the same height, and thicker tiles; bigger nudge (1 cm per layer).
//
// Hollow Tower > Fix Flickering Tiles In Open Scene
// Fixes "z-fighting": two pieces drawn in the same place, so their textures flicker through each other.
//   1. Exact duplicates (same mesh, same position, rotation and scale): the extra copies are hidden
//      (their Mesh Renderer is switched off; nothing is deleted).
//   2. Flat pieces (floor tiles, wall panels, ceilings) whose big faces lie in the same plane and overlap:
//      each overlapping piece is nudged 1 cm per layer (floors up, walls sideways out of the shared plane),
//      so one always draws on top. Too small to see or walk on differently.
// Everything goes through Undo (Ctrl+Z). The scene is marked changed but not saved: press Ctrl+S after.

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class OverlapFixer
    {
        private const float Step = 0.01f;           // nudge per overlap layer (metres)
        private const float SamePlane = 0.015f;     // faces closer than this fight
        private const float MinOverlap = 0.05f;     // metres of overlap on both other axes (not just touching edges)
        private const float Thin = 1.2f;            // a piece counts as flat on an axis when it is thinner than this
        private const float Wide = 0.5f;            // ...and at least this big on the other two

        [MenuItem("Hollow Tower/Fix Flickering Tiles In Open Scene")]
        public static void Fix()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var renderers = new List<MeshRenderer>();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || r.gameObject.scene != scene) continue;
                if (r.GetComponentInParent<HollowTower.Player.PlayerController>() != null) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                renderers.Add(r);
            }
            Undo.SetCurrentGroupName("Fix Flickering Tiles");
            int group = Undo.GetCurrentGroup();

            // 1. exact duplicates
            int hidden = 0;
            var seen = new HashSet<(Mesh, string)>();
            var live = new List<MeshRenderer>();
            foreach (var r in renderers)
            {
                var t = r.transform;
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                Vector3 p = t.position, e = t.rotation.eulerAngles, s = t.lossyScale;
                var key = (mesh, $"{Mathf.RoundToInt(p.x * 100)}|{Mathf.RoundToInt(p.y * 100)}|{Mathf.RoundToInt(p.z * 100)}|" +
                             $"{Mathf.RoundToInt(e.x) % 360}|{Mathf.RoundToInt(e.y) % 360}|{Mathf.RoundToInt(e.z) % 360}|" +
                             $"{Mathf.RoundToInt(s.x * 100)}|{Mathf.RoundToInt(s.y * 100)}|{Mathf.RoundToInt(s.z * 100)}");
                if (!seen.Add(key))
                {
                    Undo.RecordObject(r, "Hide duplicate");
                    r.enabled = false;
                    hidden++;
                }
                else live.Add(r);
            }

            // 2. flat pieces sharing a plane, per axis: Y = floors/ceilings, X and Z = walls
            int nudged = 0;
            var moved = new HashSet<Transform>();
            var startBox = new Dictionary<MeshRenderer, Bounds>();
            foreach (var r in live) startBox[r] = r.bounds;
            for (int axis = 0; axis < 3; axis++)
            {
                var flat = new List<MeshRenderer>();
                foreach (var r in live)
                {
                    var sz = startBox[r].size;
                    int a1 = (axis + 1) % 3, a2 = (axis + 2) % 3;
                    if (sz[axis] < Thin && sz[a1] > Wide && sz[a2] > Wide && sz[axis] < Mathf.Min(sz[a1], sz[a2])) flat.Add(r);
                }
                // Floors: lift the higher-sorted one. Walls: sort by position on that axis and push outward.
                flat.Sort((a, b) => startBox[a].center[axis].CompareTo(startBox[b].center[axis]));
                var layer = new Dictionary<MeshRenderer, int>();
                for (int i = 0; i < flat.Count; i++)
                {
                    var a = flat[i];
                    var ba = startBox[a];
                    int level = 0;
                    for (int j = i - 1; j >= 0; j--)
                    {
                        var b = flat[j];
                        var bb = startBox[b];
                        if (ba.center[axis] - bb.center[axis] > SamePlane + Thin) break;   // sorted: nothing further can touch
                        bool sameFace = Mathf.Abs(ba.max[axis] - bb.max[axis]) < SamePlane
                                     || Mathf.Abs(ba.min[axis] - bb.min[axis]) < SamePlane;
                        if (!sameFace || !Overlaps(ba, bb, axis)) continue;
                        int other = layer.TryGetValue(b, out var l) ? l : 0;
                        level = Mathf.Max(level, other + 1);
                    }
                    layer[a] = level;
                    if (level > 0 && moved.Add(a.transform))
                    {
                        Vector3 dir = Vector3.zero; dir[axis] = 1f;
                        Undo.RecordObject(a.transform, "Nudge tile");
                        a.transform.position += dir * (Step * level);
                        nudged++;
                    }
                }
            }

            Undo.CollapseUndoOperations(group);
            if (hidden + nudged > 0) EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Hollow Tower] Flickering fix in '{scene.name}': hid {hidden} duplicate pieces, nudged {nudged} overlapping " +
                      $"floor/wall pieces by 1 cm (checked {renderers.Count} pieces). Press Ctrl+S to keep it; Ctrl+Z undoes it.");
        }

        private static bool Overlaps(Bounds a, Bounds b, int axis)
        {
            for (int k = 0; k < 3; k++)
            {
                if (k == axis) continue;
                float o = Mathf.Min(a.max[k], b.max[k]) - Mathf.Max(a.min[k], b.min[k]);
                if (o <= MinOverlap) return false;
            }
            return true;
        }
    }
}
