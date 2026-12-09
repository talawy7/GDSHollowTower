// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: marks an invisible wall that only stops the player walking (e.g. around the pits on Floor 3).
// Spells and enemy bolts fly through it (SpellProjectile / EnemyProjectile skip it), and it is not part of
// the NavMesh when it sits under "Abyss (outside the map)".

using UnityEngine;

namespace HollowTower.Run
{
    public class PlayerOnlyWall : MonoBehaviour { }
}
