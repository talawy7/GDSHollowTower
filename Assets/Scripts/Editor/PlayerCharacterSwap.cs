// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Hollow Tower > Player Look > Use Yennefer      : puts the Yennefer model inside Assets/Prefabs/Player.prefab
//                                                  and hides the capsule (and its facing cube). Every scene that
//                                                  uses the Player prefab gets her.
// Hollow Tower > Player Look > Use Capsule Again : removes her and shows the capsule again.
// Nothing else on the player changes (CharacterController, scripts, size of the hit box).

using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class PlayerCharacterSwap
    {
        private const string PlayerPath = "Assets/Prefabs/Player.prefab";
        private const string YenPath = "Assets/Prefabs/Made Models/Yennefer.prefab";
        private const string ChildName = "Character (Yennefer)";

        [MenuItem("Hollow Tower/Player Look/Use Yennefer")]
        public static void UseYennefer()
        {
            var yen = AssetDatabase.LoadAssetAtPath<GameObject>(YenPath);
            if (yen == null) { Debug.LogWarning("[Hollow Tower] Run 'Make Witch (Yennefer)' first."); return; }
            var root = PrefabUtility.LoadPrefabContents(PlayerPath);
            try
            {
                var old = root.transform.Find(ChildName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                SetCapsuleVisible(root, false);

                var cc = root.GetComponent<CharacterController>();
                float bottom = cc != null ? cc.center.y - cc.height / 2f : -1f;

                var ch = (GameObject)PrefabUtility.InstantiatePrefab(yen, root.transform);
                ch.name = ChildName;
                ch.transform.localPosition = new Vector3(0f, bottom, 0f);       // feet on the ground
                ch.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);    // prefab faces -Z; player forward is +Z
                ch.transform.localScale = Vector3.one * 1.08f;                  // ~1.8 m, close to the 2 m capsule
                var col = ch.GetComponent<Collider>(); if (col != null) Object.DestroyImmediate(col); // player has its CharacterController
                foreach (var t in ch.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = root.layer;

                if (root.GetComponent<HollowTower.Player.PlayerAnimator>() == null) root.AddComponent<HollowTower.Player.PlayerAnimator>();
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPath);
                Debug.Log("[Hollow Tower] Player now uses Yennefer (capsule hidden).");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [MenuItem("Hollow Tower/Player Look/Use Capsule Again")]
        public static void UseCapsule()
        {
            var root = PrefabUtility.LoadPrefabContents(PlayerPath);
            try
            {
                var old = root.transform.Find(ChildName);
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var pa = root.GetComponent<HollowTower.Player.PlayerAnimator>(); if (pa != null) Object.DestroyImmediate(pa);
                SetCapsuleVisible(root, true);
                PrefabUtility.SaveAsPrefabAsset(root, PlayerPath);
                Debug.Log("[Hollow Tower] Player is the capsule again.");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static void SetCapsuleVisible(GameObject root, bool on)
        {
            var mr = root.GetComponent<MeshRenderer>(); if (mr != null) mr.enabled = on;
            var marker = root.transform.Find("FacingMarker");
            if (marker != null) { var r = marker.GetComponent<MeshRenderer>(); if (r != null) r.enabled = on; }
        }
    }
}
