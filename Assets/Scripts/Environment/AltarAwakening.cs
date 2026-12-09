// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: the altar in the middle of Floor 2 (placed by Floor2LayoutBuilder). When the last wave is beaten
// the rune ring wakes up: a bright flash, a burst of spirits shooting up, and from then on the ring pulses
// faster and the light stays stronger, so the player sees where the exit is.
// Only listens to the WaveSpawner's "floor cleared"; the exit itself is opened by LevelExit as before.

using HollowTower.Run;
using UnityEngine;

namespace HollowTower.Environment
{
    public class AltarAwakening : MonoBehaviour
    {
        [SerializeField] private Light altarLight;
        [SerializeField] private ParticleSystem pulse;     // the rune ring's pulse
        [SerializeField] private ParticleSystem spirits;   // spirits rising from the ring's edge
        [SerializeField] private ParticleSystem burst;     // a one-off burst of spirits
        [SerializeField] private float flashTime = 2.5f;

        private WaveSpawner spawner;
        private float baseIntensity, time = -1f;

        // filled in by the level builder
        public void Setup(Light l, ParticleSystem pulseSystem, ParticleSystem spiritSystem, ParticleSystem burstSystem)
        {
            altarLight = l; pulse = pulseSystem; spirits = spiritSystem; burst = burstSystem;
        }

        private void Start()
        {
            if (altarLight != null) baseIntensity = altarLight.intensity;
            spawner = FindAnyObjectByType<WaveSpawner>();
            if (spawner == null) return;
            if (spawner.Cleared) Awaken();
            else spawner.OnFloorCleared += Awaken;
        }

        private void OnDestroy()
        {
            if (spawner != null) spawner.OnFloorCleared -= Awaken;
        }

        public void Awaken()
        {
            time = 0f;
            if (burst != null) burst.Emit(140);
            if (pulse != null) { var m = pulse.main; m.simulationSpeed = 2.2f; }
            if (spirits != null) { var e = spirits.emission; e.rateOverTimeMultiplier *= 3f; }
        }

        private void Update()
        {
            if (time < 0f || altarLight == null) return;
            time += Time.deltaTime;
            // a quick flash up to 6x, then it settles at 2x
            float flash = time < 0.25f ? time / 0.25f : Mathf.Clamp01(1f - (time - 0.25f) / flashTime);
            altarLight.intensity = baseIntensity * (2f + 4f * flash);
        }
    }
}
