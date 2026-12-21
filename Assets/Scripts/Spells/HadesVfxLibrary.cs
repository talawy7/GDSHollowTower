// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 21 Dec (Tala: "make the VFX you added today more alive, not cheap and simple"): the Hovl effects HadesFeel plays.
// Lives at Assets/Resources/HadesVfx.asset (Hollow Tower > Build Hades VFX Library fills it). Swap any slot in the
// Inspector to try another effect; an empty slot falls back to the simple effect made in code.

using UnityEngine;

namespace HollowTower.Spells
{
    [CreateAssetMenu(menuName = "Hollow Tower/Hades VFX Library", fileName = "HadesVfx")]
    public class HadesVfxLibrary : ScriptableObject
    {
        [Header("Shooting")]
        [Tooltip("At her hand on every shot (element colour).")]
        public GameObject muzzle;
        public float muzzleScale = 0.7f;
        [Tooltip("Normal player hits, and where enemy shots land.")]
        public GameObject smallHit;
        public float smallHitScale = 0.6f;
        [Tooltip("Big player hits (E / Fusion).")]
        public GameObject bigHit;
        public float bigHitScale = 1.4f;

        [Header("Monsters")]
        [Tooltip("When a monster dies (its soul colour).")]
        public GameObject death;
        public float deathScale = 1.6f;
        [Tooltip("The head of each soul flying to the witch.")]
        public GameObject soulHead;
        public float soulHeadScale = 0.35f;
        [Tooltip("When a monster starts an attack (at its chest).")]
        public GameObject warning;
        public float warningScale = 0.6f;
        [Tooltip("When a monster comes out of its summon circle.")]
        public GameObject summon;
        public float summonScale = 1.3f;

        private static HadesVfxLibrary current;
        private static bool looked;
        public static HadesVfxLibrary Current
        {
            get
            {
                if (!looked) { looked = true; current = Resources.Load<HadesVfxLibrary>("HadesVfx"); }
                return current;
            }
        }
    }
}
