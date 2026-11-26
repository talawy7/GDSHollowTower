// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// EDITOR ONLY. Menu: Hollow Tower > Apply Hovl Spell Effects
// Puts effects from "Hovl Studio/AAA Projectiles Vol 1" into the visual slots
// of the Fire / Ice / Lightning assets and the Ghost's bolt:
//   flying effect = "Projectile N", cast flash = its "Flash N", hit = its "Hit N".
// Only the visual fields are changed; damage and other numbers are untouched.
// Don't like a choice? Change the numbers in the table below and run it again,
// or just drag another prefab into the slot in the Inspector.

using HollowTower.Data;
using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class SpellVfxSetup
    {
        private const string HovlDir = "Assets/Hovl Studio/AAA Projectiles Vol 1/Prefabs/Projectiles(transform)";

        // Which Hovl projectile number goes where, and how big. Chosen by color:
        // Fire = orange/red, Ice = blue, Lightning = purple / electric, Ghost = green.
        private static readonly (string element, int normal, int projectile, int orb, int nova)[] Table =
        {
            ("Fire",      11, 16, 3, 19),
            ("Ice",        8, 14, 26, 22),
            ("Lightning", 20, 2, 17, 7),
        };
        private const int GhostBolt = 1;

        private const float NormalScale = 1.1f, ProjectileScale = 0.9f, OrbScale = 1.4f, NovaScale = 1.0f;

        [MenuItem("Hollow Tower/Apply Hovl Spell Effects")]
        public static void Apply()
        {
            if (!AssetDatabase.IsValidFolder(HovlDir))
            {
                Debug.LogError("[Hollow Tower] Hovl folder not found: " + HovlDir);
                return;
            }

            foreach (var row in Table)
            {
                var e = AssetDatabase.LoadAssetAtPath<ElementData>($"Assets/Data/Elements/{row.element}.asset");
                if (e == null) { Debug.LogWarning($"[Hollow Tower] {row.element}.asset not found, skipped."); continue; }

                SetVisuals(e.normalAttack, row.normal, NormalScale);
                SetVisuals(e.projectile, row.projectile, ProjectileScale);
                SetVisuals(e.orb, row.orb, OrbScale);
                SetVisuals(e.nova, row.nova, NovaScale);
                EditorUtility.SetDirty(e);
            }

            var ghost = AssetDatabase.LoadAssetAtPath<EnemyData>("Assets/Data/Enemies/Ghost.asset");
            if (ghost != null)
            {
                var bolt = LoadProjectile(GhostBolt);
                ghost.projectileVfx = bolt;
                ghost.projectileHitVfx = FindLinked(bolt, "hit");
                ghost.projectileVfxScale = 0.8f;
                EditorUtility.SetDirty(ghost);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[Hollow Tower] Hovl spell effects applied to Fire, Ice, Lightning and the Ghost bolt.");
        }

        private static void SetVisuals(AttackData attack, int number, float scale)
        {
            var projectile = LoadProjectile(number);
            if (projectile == null) return;
            attack.vfx = projectile;
            attack.castVfx = FindLinked(projectile, "flash");
            attack.hitVfx = FindLinked(projectile, "hit");
            attack.vfxScale = scale;
        }

        private static GameObject LoadProjectile(int number)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>($"{HovlDir}/Projectile {number}.prefab");
            if (go == null) Debug.LogWarning($"[Hollow Tower] Hovl Projectile {number} not found.");
            return go;
        }

        /// <summary>Reads the "hit" or "flash" prefab the Hovl projectile points to (its own ProjectileMover script).</summary>
        private static GameObject FindLinked(GameObject projectile, string field)
        {
            if (projectile == null) return null;
            foreach (var mb in projectile.GetComponents<MonoBehaviour>())
            {
                if (mb == null) continue;
                var prop = new SerializedObject(mb).FindProperty(field);
                if (prop != null && prop.propertyType == SerializedPropertyType.ObjectReference)
                    return prop.objectReferenceValue as GameObject;
            }
            return null;
        }
    }
}
