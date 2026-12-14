// AI-assisted: Claude (Anthropic) wrote this script.
// Team changes: (none yet)
// 14 Dec (Tala: "fix it, I don't want any errors or the 999 yellow warnings"):
//   Hollow Tower > Fix Old Enemies (Goblin, Knight, Ghost)
//     These three prefabs had their 3D model in the Synty PolygonDungeon pack, which was removed from the
//     project on 4 Dec, so Unity reported "Missing Nested Prefab" errors and the Tutorial goblins were capsules.
//     Each prefab now becomes a full copy of a skeleton enemy (model, animations, AI):
//     Goblin = Skeleton Warrior, Knight = Skeleton Knight, Ghost = Skeleton Mage. The file (and its GUID)
//     stays the same, so the Tutorial scene still points at it and doesn't need to change.
//   Hollow Tower > Fix Old Import Settings (Warnings)
//     Asset-pack .meta files from old Unity versions cause "contains a ...Importer object at version N, below
//     the supported minimum ... Open and re-save the file to upgrade" warnings. This re-saves every .meta file
//     in the new format (AssetDatabase.ForceReserializeAssets, metadata only). Nothing in the game changes,
//     but many .meta files will show as changed in GitHub Desktop.
// 14 Dec (later, Tala: "change the dummy capsules, they look bad"):
//   Hollow Tower > Tutorial > Make Training Dummy Look
//     Builds Assets/Resources/TrainingDummyLook.prefab: a skeleton (idle pose, no weapons) standing against a
//     plain wooden post. TrainingDummy.cs shows it instead of its capsule at runtime.

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class ProjectCleanup
    {
        private const string SkelDir = "Assets/Prefabs/Enemies/Skeletons/";

        private static readonly (string oldPrefab, string skeleton)[] Pairs =
        {
            ("Assets/Prefabs/Enemies/Goblin.prefab", SkelDir + "Skeleton Warrior.prefab"),
            ("Assets/Prefabs/Enemies/Knight.prefab", SkelDir + "Skeleton Knight.prefab"),
            ("Assets/Prefabs/Enemies/Ghost.prefab",  SkelDir + "Skeleton Mage.prefab"),
        };

        [MenuItem("Hollow Tower/Fix Old Enemies (Goblin, Knight, Ghost)")]
        public static void FixOldEnemies()
        {
            int done = 0;
            foreach (var (oldPath, skelPath) in Pairs)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(skelPath) == null)
                { Debug.LogWarning($"[Hollow Tower] {skelPath} not found (run Make Skeleton Monsters first)."); continue; }
                var copy = PrefabUtility.LoadPrefabContents(skelPath);
                try
                {
                    copy.name = System.IO.Path.GetFileNameWithoutExtension(oldPath);
                    PrefabUtility.SaveAsPrefabAsset(copy, oldPath); // same file and GUID, skeleton inside
                    done++;
                }
                finally { PrefabUtility.UnloadPrefabContents(copy); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Hollow Tower] {done} old enemies are skeletons now (Goblin = Warrior, Knight = Knight, Ghost = Mage).");
        }

        [MenuItem("Hollow Tower/Fix Old Import Settings (Warnings)")]
        public static void FixOldImportSettings()
        {
            if (!EditorUtility.DisplayDialog("Fix old import settings",
                "Unity will re-save every .meta file in the project in the new format. This takes a few minutes, and GitHub Desktop will show many changed .meta files. Nothing in the game changes.",
                "Re-save", "Cancel")) return;
            var paths = AssetDatabase.GetAllAssetPaths()
                .Where(p => p.StartsWith("Assets/") && !AssetDatabase.IsValidFolder(p))
                .ToList();
            AssetDatabase.ForceReserializeAssets(paths, ForceReserializeAssetsOptions.ReserializeMetadata);
            Debug.Log($"[Hollow Tower] Re-saved the import settings of {paths.Count} files. Clear the Console: the old-version warnings should not come back.");
        }

        // ---------- training dummy look ----------

        private const string DummyPath = "Assets/Resources/TrainingDummyLook.prefab";

        [MenuItem("Hollow Tower/Tutorial/Make Training Dummy Look")]
        public static void MakeDummyLook()
        {
            string skelPath = SkelDir + "Skeleton Warrior.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(skelPath) == null)
            { Debug.LogWarning($"[Hollow Tower] {skelPath} not found (run Make Skeleton Monsters first)."); return; }

            var skel = PrefabUtility.LoadPrefabContents(skelPath);
            try
            {
                var model = skel.transform.Find("Model");
                if (model == null) { Debug.LogWarning("[Hollow Tower] Skeleton Warrior has no Model child."); return; }

                var root = new GameObject("TrainingDummyLook");
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, skel.scene);
                var body = Object.Instantiate(model.gameObject, root.transform, false);
                body.name = "Body";
                body.transform.localRotation = model.localRotation;
                body.transform.localScale = model.localScale;
                body.transform.localPosition = Vector3.zero;
                // Stand still: put every bone back in the model's rest pose (upright, arms out).
                BindPose(body);
                foreach (var a in body.GetComponentsInChildren<Animator>(true)) Object.DestroyImmediate(a);
                // No weapons on a dummy.
                foreach (var r in body.GetComponentsInChildren<Renderer>(true))
                {
                    string path = "";
                    for (var t = r.transform; t != null && t != body.transform; t = t.parent) path += t.name.ToLowerInvariant() + "/";
                    if (path.Contains("shield") || path.Contains("sword") || path.Contains("weapon") || path.Contains("axe")
                        || path.Contains("mace") || path.Contains("bow") || path.Contains("staff") || path.Contains("arrow"))
                        Object.DestroyImmediate(r.gameObject);
                }
                foreach (var m in body.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(m);
                foreach (var c in body.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                foreach (var rb in body.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(rb);

                // Stand the body on y = 0, a little in front of the post.
                var b = Bounds(body);
                var shift = new Vector3(-b.center.x, -b.min.y, -b.center.z);
                body.transform.localPosition = shift;
                b.center += shift;
                float height = b.size.y;

                var woodMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                woodMat.SetColor("_BaseColor", new Color(0.33f, 0.22f, 0.13f));
                woodMat.SetFloat("_Smoothness", 0.15f);
                AssetDatabase.CreateAsset(woodMat, "Assets/Resources/TrainingDummyWood.mat");

                float postTop = b.max.y + 0.25f;
                // (skinned-mesh bounds are not reliable here, so fixed sizes around the body's middle)
                float postZ = -0.24f;                          // just behind the back
                Part(root, PrimitiveType.Cylinder, "Post", new Vector3(0f, postTop * 0.5f, postZ), Vector3.zero, new Vector3(0.16f, postTop * 0.5f, 0.16f), woodMat);
                Part(root, PrimitiveType.Cylinder, "Top", new Vector3(0f, postTop - 0.05f, postZ), new Vector3(0f, 0f, 90f), new Vector3(0.11f, 0.35f, 0.11f), woodMat);

                PrefabUtility.SaveAsPrefabAsset(root, DummyPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"[Hollow Tower] Made {DummyPath} ({height:0.0} m). The tutorial dummies use it when you press Play.");
            }
            finally { PrefabUtility.UnloadPrefabContents(skel); }
        }

        /// <summary>Moves the bones back to the pose the mesh was made in (the rest pose).</summary>
        private static void BindPose(GameObject body)
        {
            var done = new HashSet<Transform>();
            var targets = new List<(Transform bone, Matrix4x4 world, int depth)>();
            foreach (var smr in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                var bones = smr.bones;
                var binds = smr.sharedMesh.bindposes;
                for (int i = 0; i < bones.Length && i < binds.Length; i++)
                {
                    var bone = bones[i];
                    if (bone == null || !done.Add(bone)) continue;
                    int depth = 0;
                    for (var t = bone; t != null; t = t.parent) depth++;
                    targets.Add((bone, smr.transform.localToWorldMatrix * binds[i].inverse, depth));
                }
            }
            foreach (var (bone, world, _) in targets.OrderBy(t => t.depth))
            {
                bone.position = world.GetColumn(3);
                var fwd = world.GetColumn(2); var up = world.GetColumn(1);
                if (fwd.sqrMagnitude > 1e-6f && up.sqrMagnitude > 1e-6f) bone.rotation = Quaternion.LookRotation(fwd, up);
            }
        }

        private static bool Regex(string n)
        {
            n = n.ToLowerInvariant();
            return n.Contains("finger") || n.Contains("thumb") || n.Contains("index") || n.Contains("middle") || n.Contains("ring") || n.Contains("pinky") || n.Contains("end");
        }

        private static void Part(GameObject root, PrimitiveType type, string name, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, root.scene);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = name;
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = euler;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
