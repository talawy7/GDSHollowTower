// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Hollow Tower > Make Witch (Yennefer)
// Sets up Assets/Art/Characters/Yennefer/Yennefer.fbx as a Humanoid character and saves
// Assets/Prefabs/Made Models/Yennefer.prefab (Animator + capsule collider), facing -Z.
// The model (3 Dec, prepared by Claude): her head, hair and body skeletons were merged into one,
// broken shading on the face fixed, posed in a clean T-pose (rest pose), 1.67 m tall.
// Because she is Humanoid, any Humanoid animation works on her, e.g. Mixamo animations downloaded
// "Without Skin" and imported with Rig > Animation Type = Humanoid.
//
// NOTE: Yennefer is a CD Projekt (The Witcher) character and this model appears to be taken from
// the Fortnite outfit. Fine for the course build; replace it before any public release.
// Credit (Sketchfab, CC-BY-4.0 as uploaded): "Yennefer of Vengerberg" by Cradle of the Cube.
//
// Animations: put Mixamo FBX files (downloaded "Without Skin") in Art/Characters/Yennefer/Animations.
// Making the prefab also sets them to Humanoid + in-place and builds Yennefer.controller:
//   Idle (default, any file with "Idle" in its name) <-> Walk (file with "Walk"), float parameter "Speed"
//   (> 0.1 walks). Other clips are added as extra states you can play by name (Animator.Play("<name>")).

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class YenneferBuilder
    {
        private const string Dir = "Assets/Art/Characters/Yennefer";
        private const string FbxPath = Dir + "/Yennefer.fbx";
        private const string PrefabDir = "Assets/Prefabs/Made Models";
        private const string PrefabPath = PrefabDir + "/Yennefer.prefab";

        [MenuItem("Hollow Tower/Make Witch (Yennefer)")]
        public static void Make()
        {
            var imp = AssetImporter.GetAtPath(FbxPath) as ModelImporter;
            if (imp == null) { Debug.LogWarning("[Hollow Tower] Missing " + FbxPath); return; }
            if (!AssetDatabase.IsValidFolder(PrefabDir)) AssetDatabase.CreateFolder("Assets/Prefabs", "Made Models");

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            Material Mat(string part, float smooth)
            {
                string path = $"{Dir}/Yennefer_{part}.mat";
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
                m.shader = shader;
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Metallic", 0f);
                m.SetFloat("_Smoothness", smooth);
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Dir}/Yennefer_{part}.png");
                if (t != null) m.SetTexture("_BaseMap", t);
                EditorUtility.SetDirty(m);
                return m;
            }
            var mats = new System.Collections.Generic.Dictionary<string, Material>
            {
                ["Yennefer_Body"] = Mat("Body", 0.25f),
                ["Yennefer_Head"] = Mat("Head", 0.35f),
                ["Yennefer_Eyes"] = Mat("Eyes", 0.8f),
                ["Yennefer_Hair"] = Mat("Hair", 0.45f),
            };

            // Model import: Humanoid, and its 4 material slots point at our URP materials.
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = false;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (var kv in mats) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            imp.SaveAndReimport();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = "Model";
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++)
                {
                    string n = shared[i] != null ? shared[i].name : "";
                    foreach (var kv in mats) if (n.StartsWith(kv.Key)) shared[i] = kv.Value;
                }
                r.sharedMaterials = shared;
                r.updateWhenOffscreen = false;
            }
            var root = new GameObject("Yennefer");
            go.transform.SetParent(root.transform, false);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // face -Z
            // Animator lives on the model (where the avatar is).
            var anim = go.GetComponent<Animator>();
            if (anim == null) anim = go.AddComponent<Animator>(); // (not ??: Unity's fake-null breaks it)
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(FbxPath)) if (a is Avatar av) anim.avatar = av;
            anim.applyRootMotion = false;
            anim.runtimeAnimatorController = BuildController();
            var col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.84f, 0f); col.radius = 0.3f; col.height = 1.68f;

            bool human = anim.avatar != null && anim.avatar.isHuman;
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[Hollow Tower] Yennefer prefab saved: " + PrefabPath + (human ? " (Humanoid OK)" : " (avatar NOT human - check Rig tab)"));
            EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));

            // If the player already uses Yennefer, rebuild her inside the Player prefab too.
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab");
            if (playerPrefab != null && playerPrefab.transform.Find("Character (Yennefer)") != null)
                PlayerCharacterSwap.UseYennefer();
        }

        private const string AnimDir = Dir + "/Animations";

        private static AnimatorController BuildController()
        {
            if (!AssetDatabase.IsValidFolder(AnimDir)) return null;
            var clips = new List<AnimationClip>();
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { AnimDir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var imp = AssetImporter.GetAtPath(path) as ModelImporter;
                if (imp == null) continue;
                string name = Path.GetFileNameWithoutExtension(path);
                bool loop = name.Contains("Idle") || name.Contains("Walk") || name.Contains("Run");  // (Backward_Walking also loops)
                imp.animationType = ModelImporterAnimationType.Human;
                imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                imp.importAnimation = true;
                var src = imp.defaultClipAnimations;
                if (src.Length > 0)
                {
                    var c = src[0];
                    c.name = name;
                    c.loopTime = loop;
                    c.lockRootRotation = true;        // stays facing forward; turning is the game's job
                    c.lockRootHeightY = true;
                    // Forward travel in the clip is taken OUT of the pose (root motion, which the Animator ignores),
                    // so she walks in place and the game moves her. Otherwise her body drifts ahead and snaps back
                    // when she stops / the walk loops (3 Dec). Falls and get-ups keep it (they end somewhere else).
                    bool keepTravel = name.Contains("Falling") || name.Contains("Getting") || name.Contains("Dying");
                    c.lockRootPositionXZ = keepTravel;
                    c.keepOriginalOrientation = true;
                    c.keepOriginalPositionY = true;
                    c.keepOriginalPositionXZ = true;
                    if (name.Contains("Start_Walking"))
                    {
                        // Tala's walk (3 Dec): skip the start, loop one clean straight cycle (frames 39-81).
                        c.firstFrame = 39; c.lastFrame = 81; c.loopTime = true;
                    }
                    if (name.Contains("Turn_180") || name.Contains("Left_Turn")) c.loopTime = false; // not used for walking
                    // Casts: skip the long wind-up so the hand push lines up with the spell (3 Dec).
                    // (frame of the push: Q 27, E 37, normal attack 56; start a few frames before it)
                    if (name.Contains("Magic_Attack_04")) { c.firstFrame = 21; c.lastFrame = 79; }
                    if (name.Contains("Magic_Attack_02")) { c.firstFrame = 29; c.lastFrame = 69; }
                    if (name.Contains("Magic_Spell_Casting")) { c.firstFrame = 47; c.lastFrame = 89; }
                    imp.clipAnimations = new[] { c };
                }
                imp.SaveAndReimport();
                foreach (var a in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (a is AnimationClip clip && !clip.name.StartsWith("__preview__")) clips.Add(clip);
            }
            if (clips.Count == 0) return null;

            string ctrlPath = Dir + "/Yennefer.controller";
            // Reuse the same controller file (same GUID), so prefabs that use it never lose it.
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            else
            {
                ctrl.parameters = new AnimatorControllerParameter[0];
                ctrl.layers = new AnimatorControllerLayer[0];
                foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(ctrlPath))
                    if (sub != ctrl && sub != null && !(sub is AvatarMask)) Object.DestroyImmediate(sub, true);
                ctrl.AddLayer("Base Layer");
            }
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Forward", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("WalkRate", AnimatorControllerParameterType.Float);  // walk playback speed, matches movement
            foreach (var t in new[] { "Dodge", "Hit", "Die", "GetUp", "Cast", "BigCast", "QCast" }) ctrl.AddParameter(t, AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Choosing", AnimatorControllerParameterType.Bool);
            var sm = ctrl.layers[0].stateMachine;

            AnimationClip Find(params string[] keys)
            {
                foreach (var c in clips) foreach (var k in keys) if (c.name.Contains(k)) return c;
                return null;
            }
            var cIdle = Find("Breathing");
            if (cIdle == null) foreach (var c in clips) if (c.name.Contains("Idle") && !c.name.Contains("Block")) { cIdle = c; break; }
            var cBack = Find("Backward");
            AnimationClip cWalk = Find("Start_Walking");   // Tala picked this one (3 Dec)
            if (cWalk == null)
                foreach (var c in clips)
                    if (c.name.Contains("Walk") && c != cBack && !c.name.Contains("Turn_180")) { cWalk = c; break; }
            var cDodge = Find("Dodg", "Roll");
            var cHit = Find("Livershot", "Hit", "Impact");
            var cDie = Find("Falling", "Dying", "Death");
            var cUp = Find("Getting_Up", "Getting Up", "Stand_Up", "Standing_Up");

            float row = 0;
            AnimatorState Add(AnimationClip c, string n, float speed = 1f)
            {
                if (c == null) return null;
                var st = sm.AddState(n, new Vector3(300, row += 70, 0)); st.motion = c; st.speed = speed; return st;
            }
            var idle = Add(cIdle, "Idle");
            var walk = Add(cWalk, "Walk");
            var back = Add(cBack, "WalkBack");
            var dodge = Add(cDodge, "Dodge", 2.4f);   // the game's dodge is quick
            var hit = Add(cHit, "Hit", 1.5f);
            var die = Add(cDie, "Die");
            var up = Add(cUp, "GetUp", 1.2f);
            if (idle != null) sm.defaultState = idle;
            foreach (var st in new[] { walk, back })
                if (st != null) { st.speedParameterActive = true; st.speedParameter = "WalkRate"; }

            AnimatorStateTransition T(AnimatorState from, AnimatorState to, float dur = 0.2f)
            {
                var t = from.AddTransition(to); t.hasExitTime = false; t.duration = dur; return t;
            }
            if (idle != null && walk != null)
            {
                var t = T(idle, walk); t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed");
                if (back != null) t.AddCondition(AnimatorConditionMode.Greater, -0.3f, "Forward");
                T(walk, idle).AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            }
            if (idle != null && back != null)
            {
                var t = T(idle, back); t.AddCondition(AnimatorConditionMode.Greater, 0.1f, "Speed"); t.AddCondition(AnimatorConditionMode.Less, -0.3f, "Forward");
                T(back, idle).AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
                if (walk != null)
                {
                    T(walk, back).AddCondition(AnimatorConditionMode.Less, -0.4f, "Forward");
                    T(back, walk).AddCondition(AnimatorConditionMode.Greater, -0.2f, "Forward");
                }
            }
            void FromAny(AnimatorState to, string trigger, float dur)
            {
                if (to == null) return;
                var t = sm.AddAnyStateTransition(to); t.hasExitTime = false; t.duration = dur; t.canTransitionToSelf = false;
                t.AddCondition(AnimatorConditionMode.If, 0, trigger);
            }
            FromAny(dodge, "Dodge", 0.05f);
            FromAny(hit, "Hit", 0.1f);
            FromAny(die, "Die", 0.1f);
            FromAny(up, "GetUp", 0f);
            foreach (var st in new[] { dodge, hit, up })
            {
                if (st == null || idle == null) continue;
                var t = st.AddTransition(idle); t.hasExitTime = true; t.exitTime = 0.9f; t.duration = 0.15f;
            }
            // ---- upper body layer: casting plays on arms/chest only, legs keep walking ----
            var cCast = Find("Magic_Spell_Casting", "Spell_Casting", "Spell Casting");
            var cBig = Find("Magic_Attack_02");
            var cQ = Find("Magic_Attack_04");
            var cReady = Find("Block_Idle", "Block Idle");
            AnimatorState cast = null, big = null, qc = null, ready = null;
            if (cCast != null || cBig != null || cQ != null || cReady != null)
            {
                var mask = UpperBodyMask();
                ctrl.AddLayer("UpperBody");
                var layers = ctrl.layers;
                layers[1].avatarMask = mask; layers[1].defaultWeight = 1f; layers[1].blendingMode = AnimatorLayerBlendingMode.Override;
                ctrl.layers = layers;
                var usm = ctrl.layers[1].stateMachine;
                float r2 = 0;
                AnimatorState U(AnimationClip c, string n, float speed)
                {
                    var st = usm.AddState(n, new Vector3(300, r2 += 70, 0)); st.motion = c; st.speed = speed; return st;
                }
                var empty = U(null, "Empty", 1f); usm.defaultState = empty;
                if (cCast != null) cast = U(cCast, "Cast", 2.0f);      // trimmed clip -> about 0.7 s
                if (cBig != null) big = U(cBig, "BigCast", 1.4f);
                if (cQ != null) qc = U(cQ, "QCast", 1.3f);
                if (cReady != null) ready = U(cReady, "Ready", 1f);
                void UAny(AnimatorState to, string trig)
                {
                    if (to == null) return;
                    var t = usm.AddAnyStateTransition(to); t.hasExitTime = false; t.duration = 0.08f; t.canTransitionToSelf = true;
                    t.AddCondition(AnimatorConditionMode.If, 0, trig);
                }
                UAny(cast, "Cast"); UAny(big, "BigCast"); UAny(qc, "QCast");
                foreach (var st in new[] { cast, big, qc })
                {
                    if (st == null) continue;
                    var t = st.AddTransition(empty); t.hasExitTime = true; t.exitTime = 0.85f; t.duration = 0.2f;
                }
                if (ready != null)
                {
                    var t1 = empty.AddTransition(ready); t1.hasExitTime = false; t1.duration = 0.2f; t1.AddCondition(AnimatorConditionMode.If, 0, "Choosing");
                    var t2 = ready.AddTransition(empty); t2.hasExitTime = false; t2.duration = 0.2f; t2.AddCondition(AnimatorConditionMode.IfNot, 0, "Choosing");
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[Hollow Tower] Yennefer.controller: cast={N(cast)} bigCast={N(big)} qCast={N(qc)} ready={N(ready)}");
            Debug.Log($"[Hollow Tower] Yennefer.controller: idle={N(idle)} walk={N(walk)} back={N(back)} dodge={N(dodge)} hit={N(hit)} die={N(die)} getUp={N(up)}");
            return ctrl;
        }

        private static string N(AnimatorState s) => s != null && s.motion != null ? s.motion.name : "-";

        private static AvatarMask UpperBodyMask()
        {
            string path = Dir + "/Yennefer_UpperBody.mask";
            var m = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
            if (m == null) { m = new AvatarMask(); AssetDatabase.CreateAsset(m, path); }
            for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
            {
                var part = (AvatarMaskBodyPart)i;
                bool on = part == AvatarMaskBodyPart.Body || part == AvatarMaskBodyPart.Head ||
                          part == AvatarMaskBodyPart.LeftArm || part == AvatarMaskBodyPart.RightArm ||
                          part == AvatarMaskBodyPart.LeftFingers || part == AvatarMaskBodyPart.RightFingers ||
                          part == AvatarMaskBodyPart.LeftHandIK || part == AvatarMaskBodyPart.RightHandIK;
                m.SetHumanoidBodyPartActive(part, on);
            }
            EditorUtility.SetDirty(m);
            return m;
        }
    }
}