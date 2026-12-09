// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: Hollow Tower > Debug > Check NavMesh Sources
// Lists what the level's NavMeshSurface would use to build the walkable area, so we can see why
// a part of the level (e.g. the star plaza) gets no NavMesh.

using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace HollowTower.EditorTools
{
    public static class NavMeshCheck
    {
        [MenuItem("Hollow Tower/Debug/Check NavMesh Sources")]
        public static void Check()
        {
            foreach (var s in Object.FindObjectsByType<NavMeshSurface>())
            {
                var sources = new List<NavMeshBuildSource>();
                var markups = new List<NavMeshBuildMarkup>();
                foreach (var m in Object.FindObjectsByType<NavMeshModifier>())
                    if (m.ignoreFromBuild) markups.Add(new NavMeshBuildMarkup { root = m.transform, ignoreFromBuild = true });
                NavMeshBuilder.CollectSources(null, s.layerMask, s.useGeometry, s.defaultArea, markups, sources);
                int high = 0, meshes = 0, unreadable = 0;
                foreach (var src in sources)
                {
                    if (src.shape == NavMeshBuildSourceShape.Mesh) { meshes++; if (src.sourceObject is Mesh me && !me.isReadable) unreadable++; }
                    if (src.transform.GetPosition().y > 20f) high++;
                }
                Debug.Log($"[NavMesh] {s.name}: collect {s.collectObjects}, geometry {s.useGeometry}, layers {s.layerMask.value}, {sources.Count} sources ({meshes} meshes, {unreadable} not readable), {high} above y 20 (the plaza).");
                var mods = Object.FindObjectsByType<NavMeshModifier>();
                foreach (var m in mods) Debug.Log($"[NavMesh] Modifier on {m.name}: ignore {m.ignoreFromBuild}, applyToChildren {m.applyToChildren}");
            }
        }
    }
}
