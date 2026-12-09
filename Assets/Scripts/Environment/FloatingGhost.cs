// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: a pale ghost picture behind the cell bars on Floor 2 (placed by Floor2LayoutBuilder). Pure decoration:
// it floats up and down, drifts a little from side to side, fades in and out and always faces the camera.

using UnityEngine;

namespace HollowTower.Environment
{
    public class FloatingGhost : MonoBehaviour
    {
        [SerializeField] private float bob = 0.18f;
        [SerializeField] private float drift = 0.35f;
        [SerializeField] private float minAlpha = 0.25f, maxAlpha = 0.6f;

        private Vector3 home;
        private float seed;
        private Renderer rend;
        private MaterialPropertyBlock block;
        private Color baseColor;

        private void Start()
        {
            home = transform.position;
            seed = Random.value * 10f;
            rend = GetComponent<Renderer>();
            block = new MaterialPropertyBlock();
            if (rend != null && rend.sharedMaterial != null && rend.sharedMaterial.HasProperty("_BaseColor"))
                baseColor = rend.sharedMaterial.GetColor("_BaseColor");
            else baseColor = Color.white;
        }

        private void LateUpdate()
        {
            float t = Time.time + seed;
            transform.position = home + new Vector3(Mathf.Sin(t * 0.35f) * drift, Mathf.Sin(t * 1.1f) * bob, 0f);
            var cam = Camera.main;
            if (cam != null) transform.rotation = Quaternion.LookRotation(cam.transform.forward, Vector3.up);
            if (rend == null) return;
            float a = Mathf.Lerp(minAlpha, maxAlpha, 0.5f + 0.5f * Mathf.Sin(t * 0.8f));
            rend.GetPropertyBlock(block);
            block.SetColor("_BaseColor", new Color(baseColor.r, baseColor.g, baseColor.b, a));
            rend.SetPropertyBlock(block);
        }
    }
}
