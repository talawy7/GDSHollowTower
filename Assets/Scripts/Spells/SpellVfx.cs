// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Plays particle effect prefabs (e.g. the Hovl Studio pack) as VISUALS ONLY.
// Those prefabs come with their own movement, Rigidbody, colliders and scripts;
// we strip all of that so our own spell code stays in charge of movement,
// hits and reactions. Works with any particle prefab you drop into an
// ElementData / EnemyData visual slot.

using UnityEngine;

namespace HollowTower.Spells
{
    public static class SpellVfx
    {
        private static Transform inactiveHolder;

        /// <summary>Visual that follows a moving spell. Returns the instance (keep it for DetachAndFade).</summary>
        public static GameObject Attach(Transform parent, GameObject prefab, float scale)
        {
            if (prefab == null) return null;
            var inst = CreateStripped(prefab);
            inst.transform.SetParent(parent, false); // becomes active here, particles start playing
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = prefab.transform.localScale * scale;
            return inst;
        }

        /// <summary>One-shot effect (cast flash, impact) that cleans itself up.</summary>
        public static void Spawn(GameObject prefab, Vector3 position, Quaternion rotation, float scale)
        {
            if (prefab == null) return;
            var inst = CreateStripped(prefab);
            inst.transform.SetParent(null, false);
            inst.transform.SetPositionAndRotation(position, rotation);
            inst.transform.localScale = prefab.transform.localScale * scale;
            Object.Destroy(inst, Lifetime(inst));
        }

        /// <summary>
        /// When a spell ends: leave its visual behind, stop it emitting new particles
        /// and let the existing ones (trails, smoke) fade out naturally.
        /// </summary>
        public static void DetachAndFade(GameObject vfx)
        {
            if (vfx == null) return;
            vfx.transform.SetParent(null, true);
            foreach (var ps in vfx.GetComponentsInChildren<ParticleSystem>())
                ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            foreach (var light in vfx.GetComponentsInChildren<Light>()) light.enabled = false;
            Object.Destroy(vfx, Lifetime(vfx));
        }

        // Instantiate under an inactive parent so the prefab's own scripts never run
        // (no Awake, no Start), then remove scripts, physics and colliders.
        private static GameObject CreateStripped(GameObject prefab)
        {
            if (inactiveHolder == null)
            {
                var holder = new GameObject("VfxHolder (inactive)");
                holder.SetActive(false);
                inactiveHolder = holder.transform;
            }

            var inst = Object.Instantiate(prefab, inactiveHolder);
            foreach (var mb in inst.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
            foreach (var rb in inst.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);
            foreach (var col in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
            foreach (var light in inst.GetComponentsInChildren<Light>(true)) light.shadows = LightShadows.None;
            return inst;
        }

        /// <summary>How long until every particle in the effect is gone (clamped to 0.5 - 5 s).</summary>
        private static float Lifetime(GameObject go)
        {
            float t = 0.5f;
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
            {
                var main = ps.main;
                t = Mathf.Max(t, main.duration + main.startLifetime.constantMax);
            }
            return Mathf.Min(t, 5f);
        }
    }
}
