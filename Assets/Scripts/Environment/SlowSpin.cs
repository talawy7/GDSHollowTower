// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 10 Dec: turns an object slowly around its up axis (the rune rings on the Floor 2 altar turn against each other).

using UnityEngine;

namespace HollowTower.Environment
{
    public class SlowSpin : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 4f;

        public void SetSpeed(float d) => degreesPerSecond = d;

        private void Update()
        {
            transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f, Space.World);
        }
    }
}
