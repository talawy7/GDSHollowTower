// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Makes a point light flicker softly like candle light (used by the Angel Shrine prefab).

using UnityEngine;

namespace HollowTower.Environment
{
    [RequireComponent(typeof(Light))]
    public class CandleFlicker : MonoBehaviour
    {
        [SerializeField] private float amount = 0.25f;
        [SerializeField] private float speed = 7f;

        private Light l;
        private float baseIntensity, seed;

        private void Awake()
        {
            l = GetComponent<Light>();
            baseIntensity = l.intensity;
            seed = Random.value * 100f;
        }

        private void Update()
        {
            float n = Mathf.PerlinNoise(seed, Time.time * speed) - 0.5f;
            l.intensity = baseIntensity * (1f + n * 2f * amount);
        }
    }
}
