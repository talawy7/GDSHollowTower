// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 10 Dec (Tala's drawing on Floor 4): an X-shaped cornice piece for where two cornice rings cross
// (the "figure 8"). Two straight cornice runs (the pack's Cornice_01, same stone and profile as Cornice_Curved_01)
// cross in the middle. Change it in the Inspector and it rebuilds right away:
//   Arm Length   how far each arm reaches (match your ring ends)
//   Arm Length B the second arm (0 = same as Arm Length)
//   Angle        how open the X is (90 = plus shape, smaller = narrower X)
//   Flip A / B   turn an arm around if its inner step faces the wrong way
// Made by Hollow Tower > Make Cornice Cross (Prefabs/Made Models/CorniceCross.prefab). Drag it into the level.
// The prefab itself is saved empty; the arms are built when it is placed (so they can be rebuilt freely).

using UnityEngine;

namespace HollowTower.Environment
{
    [ExecuteAlways]
    public class CorniceCross : MonoBehaviour
    {
        [Tooltip("The straight cornice piece that is repeated along each arm (Cornice_01).")]
        public GameObject piece;
        [Min(0.5f)] public float armLength = 8f;
        [Tooltip("0 = same as Arm Length.")]
        [Min(0f)] public float armLengthB = 0f;
        [Range(10f, 170f)] public float angle = 90f;
        public bool flipA, flipB;

        private const string ArmName = "Arm";

        [ContextMenu("Rebuild")]
        public void Rebuild()
        {
            if (piece == null) return;
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var c = transform.GetChild(i);
                if (c.name.StartsWith(ArmName)) DestroyImmediate(c.gameObject);
            }
            BuildArm("Arm A", -angle * 0.5f, armLength, flipA);
            BuildArm("Arm B", angle * 0.5f, armLengthB > 0f ? armLengthB : armLength, flipB);
        }

        private void BuildArm(string name, float yaw, float length, bool flip)
        {
            var arm = new GameObject(name).transform;
            arm.SetParent(transform, false);
            arm.localRotation = Quaternion.Euler(0f, yaw + (flip ? 180f : 0f), 0f);

            // How long one piece is, and which way it runs (measured once on a copy).
            var probe = Instantiate(piece);
            probe.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var b = LocalBounds(probe);
            DestroyImmediate(probe);
            bool alongX = b.size.x >= b.size.z;
            float pieceLen = Mathf.Max(0.05f, alongX ? b.size.x : b.size.z);
            Quaternion toZ = alongX ? Quaternion.Euler(0f, -90f, 0f) : Quaternion.identity; // run along the arm's Z
            Vector3 centreOffset = -(toZ * new Vector3(b.center.x, 0f, b.center.z));

            int count = Mathf.Max(1, Mathf.CeilToInt(length / pieceLen - 0.01f));
            float stretch = length / (count * pieceLen); // last fit: stretch every piece a little so the arm is exact
            for (int i = 0; i < count; i++)
            {
                var p = Instantiate(piece, arm);
                p.name = "Piece " + (i + 1);
                float z = -length * 0.5f + pieceLen * stretch * (i + 0.5f);
                p.transform.localRotation = toZ;
                Vector3 s = p.transform.localScale;
                if (alongX) s.x *= stretch; else s.z *= stretch;
                p.transform.localScale = s;
                p.transform.localPosition = new Vector3(centreOffset.x * stretch, 0f, z + centreOffset.z * stretch);
                foreach (var col in p.GetComponentsInChildren<Collider>()) col.enabled = true;
            }
        }

        private static Bounds LocalBounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = new Bounds(Vector3.zero, Vector3.zero);
            bool any = false;
            foreach (var r in rs)
            {
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        private void OnEnable()
        {
            // The prefab is saved without its arms (Unity can't delete parts of a placed prefab), so a placed one
            // builds them here the first time.
            for (int i = 0; i < transform.childCount; i++) if (transform.GetChild(i).name.StartsWith(ArmName)) return;
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorApplication.delayCall += () =>
                {
                    if (this == null || UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this)) return;
                    for (int i = 0; i < transform.childCount; i++) if (transform.GetChild(i).name.StartsWith(ArmName)) return;
                    Rebuild();
                };
                return;
            }
#endif
            Rebuild();
        }

#if UNITY_EDITOR
        private float lastLen, lastLenB, lastAngle; private bool lastFA, lastFB; private GameObject lastPiece;

        private void OnValidate()
        {
            if (Application.isPlaying) return;
            if (lastPiece == piece && lastLen == armLength && lastLenB == armLengthB && lastAngle == angle && lastFA == flipA && lastFB == flipB) return;
            lastPiece = piece; lastLen = armLength; lastLenB = armLengthB; lastAngle = angle; lastFA = flipA; lastFB = flipB;
            UnityEditor.EditorApplication.delayCall += () =>
            {
                if (this == null || UnityEditor.PrefabUtility.IsPartOfPrefabAsset(this)) return;
                Rebuild();
            };
        }
#endif
    }
}
