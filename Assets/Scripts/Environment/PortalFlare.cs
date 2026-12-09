// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: a ghost portal on Floor 2 (placed by Floor2LayoutBuilder). When a wave starts and an enemy appears
// on this portal, it flares: its light jumps up, the swirl spins fast for a moment and sparks burst out.
// Only listens to the WaveSpawner; it does not change how enemies spawn.

using HollowTower.Enemies;
using HollowTower.Run;
using UnityEngine;

namespace HollowTower.Environment
{
    public class PortalFlare : MonoBehaviour
    {
        [SerializeField] private float radius = 2.5f;      // enemies this close count as "came out of this portal"
        [SerializeField] private float flareTime = 1.4f;
        [SerializeField] private Light portalLight;
        [SerializeField] private ParticleSystem[] swirls;
        [SerializeField] private ParticleSystem burst;

        private WaveSpawner spawner;
        private float baseIntensity, flare;

        // filled in by the level builder
        public void Setup(Light l, ParticleSystem[] swirlSystems, ParticleSystem sparks)
        {
            portalLight = l; swirls = swirlSystems; burst = sparks;
        }

        private void Start()
        {
            if (portalLight != null) baseIntensity = portalLight.intensity;
            spawner = FindAnyObjectByType<WaveSpawner>();
            if (spawner != null) spawner.OnWaveStarted += OnWaveStarted;
        }

        private void OnDestroy()
        {
            if (spawner != null) spawner.OnWaveStarted -= OnWaveStarted;
        }

        private void OnWaveStarted(int wave)
        {
            foreach (var e in FindObjectsByType<EnemyBase>())
            {
                Vector3 d = e.transform.position - transform.position;
                d.y = 0f;
                if (d.magnitude < radius) { Flare(); return; }
            }
        }

        public void Flare()
        {
            flare = 1f;
            if (burst != null) burst.Emit(45);
        }

        private void Update()
        {
            if (flare <= 0f) return;
            flare = Mathf.Max(0f, flare - Time.deltaTime / flareTime);
            float k = flare * flare;
            if (portalLight != null) portalLight.intensity = baseIntensity * (1f + 5f * k);
            if (swirls == null) return;
            foreach (var s in swirls)
            {
                if (s == null) continue;
                var main = s.main;
                main.simulationSpeed = 1f + 4f * k;
            }
        }
    }
}
