// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: marks an invisible wall that only stops the player walking (e.g. around the pits on Floor 3).
// Spells and enemy bolts fly through it (SpellProjectile / EnemyProjectile skip it), and it is not part of
// the NavMesh when it sits under "Abyss (outside the map)".
// 10 Dec: ShotsPassThrough() also lets spells, bolts and the Warden's beam fly over railings (Tala), so you can
// shoot across the plaza's railings. Railings are found by name (Railing..., Rail Part..., Baluster...).

using System.Collections.Generic;
using UnityEngine;

namespace HollowTower.Run
{
    public class PlayerOnlyWall : MonoBehaviour
    {
        private static readonly Dictionary<Collider, bool> cache = new Dictionary<Collider, bool>();

        /// <summary>True for invisible player-only walls and for railings: shots fly through them.</summary>
        public static bool ShotsPassThrough(Collider c)
        {
            if (c == null) return false;
            if (cache.TryGetValue(c, out bool v)) return v;
            v = c.GetComponent<PlayerOnlyWall>() != null;
            Transform t = c.transform;
            for (int i = 0; i < 4 && t != null && !v; i++, t = t.parent)
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("railing") || n.StartsWith("rail part") || n.Contains("balust")) v = true;
            }
            if (cache.Count > 4000) cache.Clear();
            cache[c] = v;
            return v;
        }
    }
}
