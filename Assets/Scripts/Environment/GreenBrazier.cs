// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 11 Dec: makes a Fire Pillar (BrazierFire) burn green, for the Floor 2 hall. Put it next to BrazierFire on the
// same object. BrazierFire itself is not changed: this sets its light colour before it starts, then recolours
// the flame and embers it builds.

using System.Collections;
using UnityEngine;

namespace HollowTower.Environment
{
    public class GreenBrazier : MonoBehaviour
    {
        [SerializeField] private Color lightColor = new Color(0.25f, 1f, 0.45f);
        [SerializeField] private float lightIntensity = 3f;
        [SerializeField] private float lightRange = 8f;

        private void Awake()
        {
            var fire = GetComponent<BrazierFire>();
            if (fire == null) return;
            fire.spiritFire = false;
            fire.lightColor = lightColor;
            fire.lightIntensity = lightIntensity;
            fire.lightRange = lightRange;
        }

        private IEnumerator Start()
        {
            yield return null; // BrazierFire builds its fire in Start
            foreach (var ps in GetComponentsInChildren<ParticleSystem>(true))
            {
                if (ps.name == "Flame")
                {
                    var col = ps.colorOverLifetime;
                    var g = new Gradient();
                    g.SetKeys(new[] { new GradientColorKey(new Color(0.85f, 1f, 0.8f), 0f), new GradientColorKey(new Color(0.3f, 1f, 0.45f), 0.35f),
                                      new GradientColorKey(new Color(0.05f, 0.55f, 0.2f), 1f) },
                              new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.12f), new GradientAlphaKey(0.5f, 0.6f), new GradientAlphaKey(0f, 1f) });
                    col.color = g;
                }
                else if (ps.name == "Embers")
                {
                    var main = ps.main;
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.7f, 1f, 0.6f), new Color(0.2f, 0.9f, 0.35f));
                }
            }
        }
    }
}
