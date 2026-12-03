// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// A box in the level that gives the camera its own angle while the player is inside (3 Dec, Tala).
// Put it on an empty GameObject in the middle of a room and set Size to cover the room (no collider, so it
// never blocks spells, aiming or the NavMesh).
// TopDownCamera turns smoothly to the zone's Pitch / Yaw when she walks in, and back to the
// project angle when she is in no zone. If zones overlap, the smallest one wins.
// The blue arrow in the Scene view shows which way "up on the screen" points in that zone.

using System.Collections.Generic;
using UnityEngine;

namespace HollowTower.CameraSystem
{
    public class CameraZone : MonoBehaviour
    {
        [Tooltip("How far the camera tilts down. 90 = straight down.")]
        [Range(30f, 90f)] public float pitch = 50f;
        [Tooltip("Which way the camera faces (0 = looking toward +Z / north, 90 = toward +X / east).")]
        public float yaw = 45f;
        [Tooltip("Multiplies the camera distance in this zone (1 = normal, 1.3 = further out for a big room).")]
        [Range(0.6f, 1.8f)] public float distanceScale = 1f;
        [Tooltip("Size of the box (metres), centred on this object. Rotation is ignored.")]
        public Vector3 size = new Vector3(20f, 12f, 20f);

        private static readonly List<CameraZone> zones = new List<CameraZone>();
        private void OnEnable()
        {
            if (!zones.Contains(this)) zones.Add(this);
        }

        private void OnDisable() => zones.Remove(this);

        public Bounds Box => new Bounds(transform.position, size);
        public bool Contains(Vector3 p) => Box.Contains(p);
        private float Volume => size.x * size.y * size.z;

        /// <summary>The smallest zone that contains this point, or null.</summary>
        public static CameraZone Find(Vector3 p)
        {
            CameraZone best = null;
            foreach (var z in zones)
                if (z != null && z.isActiveAndEnabled && z.Contains(p) && (best == null || z.Volume < best.Volume)) best = z;
            return best;
        }

        private void OnDrawGizmos()
        {
            var b = Box;
            Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.15f);
            Gizmos.DrawCube(b.center, b.size);
            Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.9f);
            Gizmos.DrawWireCube(b.center, b.size);
            Vector3 c = new Vector3(b.center.x, b.min.y + 0.5f, b.center.z);
            Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            float len = Mathf.Min(b.size.x, b.size.z) * 0.35f;
            Gizmos.DrawLine(c, c + dir * len);
            Gizmos.DrawLine(c + dir * len, c + dir * len * 0.8f + Quaternion.Euler(0f, yaw + 90f, 0f) * Vector3.forward * len * 0.15f);
            Gizmos.DrawLine(c + dir * len, c + dir * len * 0.8f - Quaternion.Euler(0f, yaw + 90f, 0f) * Vector3.forward * len * 0.15f);
        }
    }
}
