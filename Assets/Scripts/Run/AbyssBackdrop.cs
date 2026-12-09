// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: Tala's painted abyss (Art/Environment/Abyss/AbyssBackdrop.png) shown behind everything.
// A big picture is placed far in front of the game camera and follows it, always filling the screen,
// so wherever you look past the floor you see the painting, with the floating ruins in front of it.
// It isn't touched by the fog (the painting has its own haze).

using UnityEngine;

namespace HollowTower.Run
{
    public class AbyssBackdrop : MonoBehaviour
    {
        public Texture2D picture;
        public Color tint = Color.white;
        [Tooltip("Slightly bigger than the screen so it never shows edges when the camera shakes.")]
        public float overscan = 1.15f;

        private Camera cam;
        private Transform quad;

        private void LateUpdate()
        {
            if (picture == null) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;
            if (quad == null) Build();
            float dist = cam.farClipPlane * 0.9f;
            float h = 2f * dist * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * overscan;
            float w = h * cam.aspect;
            float picAspect = (float)picture.width / picture.height;
            // cover the screen without stretching the painting
            if (w / h > picAspect) h = w / picAspect; else w = h * picAspect;
            quad.SetPositionAndRotation(cam.transform.position + cam.transform.forward * dist, cam.transform.rotation);
            quad.localScale = new Vector3(w, h, 1f);
        }

        private void Build()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(go.GetComponent<Collider>());
            go.name = "Abyss Backdrop";
            quad = go.transform;
            var m = new Material(Shader.Find("Sprites/Default")) { mainTexture = picture, color = tint };
            m.renderQueue = 1000; // drawn first, everything else in front
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }
    }
}
