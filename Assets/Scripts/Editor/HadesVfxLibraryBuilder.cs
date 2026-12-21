// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 21 Dec (Tala: "make the VFX more alive, not cheap"): Hollow Tower > Build Hades VFX Library makes (or updates)
// Assets/Resources/HadesVfx.asset with the Hovl AAA Projectiles effects HadesFeel plays. Slots you already filled
// by hand are kept; only empty ones are filled.

using HollowTower.Spells;
using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class HadesVfxLibraryBuilder
    {
        private const string Asset = "Assets/Resources/HadesVfx.asset";
        private const string Hovl = "Assets/Hovl Studio/AAA Projectiles Vol 1/Prefabs/";

        [MenuItem("Hollow Tower/Build Hades VFX Library")]
        public static void Build()
        {
            var lib = AssetDatabase.LoadAssetAtPath<HadesVfxLibrary>(Asset);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<HadesVfxLibrary>();
                AssetDatabase.CreateAsset(lib, Asset);
            }
            int set = 0;
            set += Fill(ref lib.muzzle, "Flash 26");
            set += Fill(ref lib.smallHit, "Hit 13");
            set += Fill(ref lib.bigHit, "Hit 17");
            set += Fill(ref lib.death, "Hit 7");
            set += Fill(ref lib.soulHead, "Projectiles(transform)/Projectile 5");
            set += Fill(ref lib.warning, "Flash 19");
            set += Fill(ref lib.summon, "Hit 24");
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();
            Selection.activeObject = lib;
            Debug.Log($"Hades VFX Library: {set} slots filled ({Asset}).");
        }

        private static int Fill(ref GameObject slot, string name)
        {
            if (slot != null) return 0;
            slot = AssetDatabase.LoadAssetAtPath<GameObject>(Hovl + name + ".prefab");
            if (slot == null) { Debug.LogWarning("Hades VFX Library: not found: " + Hovl + name + ".prefab"); return 0; }
            return 1;
        }
    }
}
