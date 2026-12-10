// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: Hollow Tower > Make Warden Boss
//   Sets up the Warden model (Art/Characters/Warden: "Wizard - DOOM: The Dark Ages - Rigged" by wrimpr,
//   Sketchfab, CC-BY-4.0, credit in CREDIT.txt), its URP materials, and the prefab:
//   Prefabs/Made Models/Warden.prefab = Health + collider + WardenBoss + WardenAnimator + the model.
// Hollow Tower > Set Up Warden Boss (Boss Scene)
//   Adds a "Warden Encounter" to the open Boss scene (where he lands; the yellow circle is the arena).
//   Nothing else in the scene is changed. Save the scene after (Ctrl+S).
// Hollow Tower > Debug > Start Warden Fight Now (Play mode): skip the waves and call him.
// 10 Dec: the controller is reused (emptied and refilled), not deleted and made again, so the prefab's
//   link to it can't break. WardenAnimator also gets a direct link to it.

using HollowTower.Enemies.Boss;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowTower.EditorTools
{
    public static class WardenBuilder
    {
        private const string Dir = "Assets/Art/Characters/Warden";
        private const string Fbx = Dir + "/Warden.fbx";
        private const string TexDir = Dir + "/Textures";
        private const string PrefabPath = "Assets/Prefabs/Made Models/Warden.prefab";
        private const float Scale = 1.5f;
        private static readonly string[] Sets = { "1001", "1002", "1003", "1004", "1005", "1006", "1007", "1011", "1012", "1013", "1014", "1015", "1016" };

        [MenuItem("Hollow Tower/Make Warden Boss")]
        public static void Make()
        {
            var imp = AssetImporter.GetAtPath(Fbx) as ModelImporter;
            if (imp == null) { Debug.LogWarning("[Hollow Tower] Missing " + Fbx); return; }

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (var id in Sets)
            {
                var m = MakeMaterial(lit, id);
                imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "W" + id), m);
            }
            // 9 Dec (v2): the Mixamo animations Tala sent (no skin) are retargeted onto his arms, spine and head
            // in Blender and baked into Warden.fbx as takes: Idle, Cast, Attack, Attack2, Channel, Death, Hit, plus a hand-made Talk for the cutscene.
            imp.animationType = ModelImporterAnimationType.Generic;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = true;
            imp.importBlendShapes = false;
            imp.SaveAndReimport();
            var clips = imp.defaultClipAnimations;
            foreach (var c in clips)
            {
                string n = ClipName(c.takeName);
                c.name = n;
                c.loopTime = n == "Idle" || n == "Channel" || n == "Talk";
                c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
                c.keepOriginalOrientation = c.keepOriginalPositionY = c.keepOriginalPositionXZ = true;
            }
            imp.clipAnimations = clips;
            imp.SaveAndReimport();
            var controller = MakeController();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            var root = new GameObject("Warden");
            // Root > Float (bobs, sinks, vanishes when he teleports) > Model (the FBX, with the Animator).
            var floatT = new GameObject("Float").transform;
            floatT.SetParent(root.transform, false);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.name = "Model";
            inst.transform.SetParent(floatT, false);
            inst.transform.localScale = Vector3.one * Scale; // a boss should tower over the witch
            var animator = inst.GetComponent<Animator>();
            if (animator == null) animator = inst.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Float so the tips of his tentacles hang about half a metre above the floor.
            float low = float.MaxValue, top = float.MinValue;
            foreach (var t in inst.GetComponentsInChildren<Transform>())
            {
                string n = t.name.ToLowerInvariant();
                if (n.Contains("tentacle") && n.Contains("part03")) low = Mathf.Min(low, t.position.y);
                if (n.Contains("head_part01")) top = Mathf.Max(top, t.position.y);
            }
            if (low == float.MaxValue) low = 0f;
            float lift = 0.55f - low;
            floatT.localPosition = new Vector3(0f, lift, 0f);
            float headY = top == float.MinValue ? 4.5f : top + lift;

            root.AddComponent<HollowTower.Core.Health>();
            var col = root.AddComponent<CapsuleCollider>();
            col.radius = 1.6f;
            col.height = Mathf.Max(3f, headY + 0.6f);
            col.center = new Vector3(0f, col.height * 0.5f, 0f);
            var anim = root.AddComponent<WardenAnimator>();
            anim.model = floatT;
            anim.controller = controller;
            var boss = root.AddComponent<WardenBoss>();
            // His bolts and blasts use the same effects as the witch's Fire / Ice / Lightning spells.
            foreach (var g in AssetDatabase.FindAssets("t:ElementData"))
            {
                var ed = AssetDatabase.LoadAssetAtPath<HollowTower.Data.ElementData>(AssetDatabase.GUIDToAssetPath(g));
                if (ed == null) continue;
                int i = (int)ed.type;
                if (i < 0 || i > 2) continue;
                boss.boltVfx[i] = ed.projectile.vfx;
                boss.hitVfx[i] = ed.projectile.hitVfx;
                boss.castVfx[i] = ed.projectile.castVfx;
            }

            foreach (var r in inst.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.updateWhenOffscreen = true; // bones move in code; keep him visible
                r.shadowCastingMode = ShadowCastingMode.On;
            }

            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Made Models")) AssetDatabase.CreateFolder("Assets/Prefabs", "Made Models");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Hollow Tower] Warden made: {PrefabPath} (head at {headY:0.0} m). Next: open the Boss scene and run Set Up Warden Boss (Boss Scene).");
        }

        private static string ClipName(string take)
        {
            foreach (var n in new[] { "Attack2", "Attack", "Idle", "Cast", "Channel", "Death", "Hit", "Talk" })
                if (take.EndsWith(n) || take.Contains("|" + n)) return n;
            return take;
        }

        /// <summary>Idle loop; triggers Cast, Attack, Attack2, Hit, Die; bool Channel (the beam / ink).</summary>
        private static UnityEditor.Animations.AnimatorController MakeController()
        {
            string path = Dir + "/Warden.controller";
            // 10 Dec: reuse it (keeps its ID, so links to it stay good); just empty it first.
            var ctrl = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(path);
            if (ctrl == null) ctrl = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath(path);
            else
            {
                foreach (var p in ctrl.parameters) ctrl.RemoveParameter(p);
                var old = ctrl.layers[0].stateMachine;
                foreach (var t in old.anyStateTransitions) old.RemoveAnyStateTransition(t);
                foreach (var st in old.states) old.RemoveState(st.state);
                foreach (var sub in old.stateMachines) old.RemoveStateMachine(sub.stateMachine);
            }
            ctrl.AddParameter("Cast", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Attack2", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Hit", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Die", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Channel", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("Talking", AnimatorControllerParameterType.Bool);

            var clips = new System.Collections.Generic.Dictionary<string, AnimationClip>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(Fbx))
                if (o is AnimationClip c && !c.name.StartsWith("__preview")) clips[c.name] = c;

            var sm = ctrl.layers[0].stateMachine;
            UnityEditor.Animations.AnimatorState S(string name, Vector3 pos)
            {
                var st = sm.AddState(name, pos);
                if (clips.TryGetValue(name, out var clip)) st.motion = clip;
                else Debug.LogWarning("[Hollow Tower] Warden: no animation called " + name + " in the FBX.");
                return st;
            }
            var idle = S("Idle", new Vector3(300, 0, 0));
            sm.defaultState = idle;
            var channel = S("Channel", new Vector3(300, 120, 0));
            var death = S("Death", new Vector3(600, 240, 0));

            foreach (var (state, trigger) in new[] { ("Cast", "Cast"), ("Attack", "Attack"), ("Attack2", "Attack2"), ("Hit", "Hit") })
            {
                var st = S(state, new Vector3(600, 60 * (System.Array.IndexOf(new[] { "Cast", "Attack", "Attack2", "Hit" }, state)), 0));
                var t = sm.AddAnyStateTransition(st);
                t.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, trigger);
                t.duration = 0.15f; t.canTransitionToSelf = false;
                var back = st.AddTransition(idle);
                back.hasExitTime = true; back.exitTime = 0.9f; back.duration = 0.25f;
            }
            var toCh = sm.AddAnyStateTransition(channel);
            toCh.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "Channel");
            toCh.duration = 0.25f; toCh.canTransitionToSelf = false;
            var fromCh = channel.AddTransition(idle);
            fromCh.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0f, "Channel");
            fromCh.duration = 0.3f;
            // 10 Dec: hand-made talking animation for the cutscene (hands kept apart, staff hand steady).
            var talkState = S("Talk", new Vector3(300, 240, 0));
            var toTalk = sm.AddAnyStateTransition(talkState);
            toTalk.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "Talking");
            toTalk.duration = 0.4f; toTalk.canTransitionToSelf = false;
            var fromTalk = talkState.AddTransition(idle);
            fromTalk.AddCondition(UnityEditor.Animations.AnimatorConditionMode.IfNot, 0f, "Talking");
            fromTalk.duration = 0.4f;
            var toDeath = sm.AddAnyStateTransition(death);
            toDeath.AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "Die");
            toDeath.duration = 0.2f; toDeath.canTransitionToSelf = false;
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        private static Material MakeMaterial(Shader lit, string id)
        {
            string path = $"{Dir}/W{id}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
            m.shader = lit;
            bool cutout = id == "1007"; // the torn robe
            m.SetTexture("_BaseMap", Tex($"W{id}_Albedo.{(cutout ? "png" : "jpg")}", TextureKind.Color, cutout));
            m.SetColor("_BaseColor", Color.white);

            var n = Tex($"W{id}_Normal.jpg", TextureKind.Normal, false);
            if (n != null) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); }
            var ms = Tex($"W{id}_MetalSmooth.png", TextureKind.Data, false);
            if (ms != null) { m.SetTexture("_MetallicGlossMap", ms); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness", 0.7f); }
            else m.SetFloat("_Smoothness", 0.3f);

            var e = Tex($"W{id}_Emission.jpg", TextureKind.Color, false);
            if (e != null)
            {
                m.SetTexture("_EmissionMap", e);
                m.SetColor("_EmissionColor", new Color(1f, 0.35f, 0.08f) * 2.2f);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            else { m.DisableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }

            m.SetFloat("_Cull", 0f); // the model is double-sided
            m.doubleSidedGI = true;
            if (cutout)
            {
                m.SetFloat("_AlphaClip", 1f);
                m.SetFloat("_Cutoff", 0.4f);
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.AlphaTest;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        private enum TextureKind { Color, Normal, Data }

        private static Texture2D Tex(string file, TextureKind kind, bool alpha)
        {
            string path = $"{TexDir}/{file}";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return null;
            bool dirty = false;
            if (kind == TextureKind.Normal && ti.textureType != TextureImporterType.NormalMap) { ti.textureType = TextureImporterType.NormalMap; dirty = true; }
            if (kind == TextureKind.Data && ti.sRGBTexture) { ti.sRGBTexture = false; dirty = true; }
            if (alpha && !ti.alphaIsTransparency) { ti.alphaIsTransparency = true; dirty = true; }
            if (ti.maxTextureSize != 1024) { ti.maxTextureSize = 1024; dirty = true; }
            if (dirty) ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        [MenuItem("Hollow Tower/Set Up Warden Boss (Boss Scene)")]
        public static void SetUpScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null) { Debug.LogWarning("[Hollow Tower] Run Make Warden Boss first."); return; }
            var existing = Object.FindAnyObjectByType<WardenEncounter>();
            if (existing != null)
            {
                existing.wardenPrefab = prefab;
                if (existing.coverPillarPrefab == null) existing.coverPillarPrefab = FindPrefab("Column_02");
                EditorUtility.SetDirty(existing);
                Selection.activeObject = existing.gameObject;
                Debug.Log("[Hollow Tower] The Warden Encounter was already here; updated its prefab. Save the scene (Ctrl+S).");
                return;
            }

            // Land in the middle of the arena. If the scene has Star Circle floors (Tala's plaza), use the biggest one.
            Vector3 pos = Vector3.zero;
            float radius = 13f;
            bool onCircle = false;
            Bounds best = default;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>())
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || !(mf.sharedMesh.name.StartsWith("StarCircle") || r.name.StartsWith("StarCircle"))) continue;
                if (!onCircle || r.bounds.extents.x > best.extents.x) { best = r.bounds; onCircle = true; }
            }
            if (onCircle)
            {
                pos = new Vector3(best.center.x, best.max.y, best.center.z);
                radius = Mathf.Max(5f, best.extents.x * 0.85f);
            }
            else
            {
            var player = Object.FindAnyObjectByType<HollowTower.Player.PlayerController>();
            HollowTower.Run.LevelExit victory = null;
            foreach (var ex in Object.FindObjectsByType<HollowTower.Run.LevelExit>())
                if (ex.Type == HollowTower.Run.ExitType.Victory) victory = ex;
            if (player != null && victory != null) pos = Vector3.Lerp(player.transform.position, victory.transform.position, 0.55f);
            else if (victory != null) pos = victory.transform.position + Vector3.back * 10f;
            pos.y = 0f;
            }

            var go = new GameObject("Warden Encounter");
            Undo.RegisterCreatedObjectUndo(go, "Warden Encounter");
            go.transform.position = pos;
            var enc = go.AddComponent<WardenEncounter>();
            enc.wardenPrefab = prefab;
            enc.arenaRadius = radius;
            enc.coverPillarPrefab = FindPrefab("Column_02");
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeObject = go;
            Debug.Log($"[Hollow Tower] Warden Encounter added to {scene.name} at {pos} (arena radius {radius:0.0} m{(onCircle ? ", on the biggest Star Circle" : "")}). Move it where he should land; the yellow circle is the arena. Save the scene (Ctrl+S).");
        }

        [MenuItem("Hollow Tower/Put Enemy Spawn Points On Star Circles (Open Scene)")]
        public static void SpawnPointsOnCircles()
        {
            var enc = Object.FindAnyObjectByType<WardenEncounter>();
            Vector3 c = enc != null ? enc.transform.position : Vector3.zero;
            var circles = new System.Collections.Generic.List<Bounds>();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>())
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || !(mf.sharedMesh.name.StartsWith("StarCircle") || r.name.StartsWith("StarCircle"))) continue;
                if (enc != null && Mathf.Abs(r.bounds.max.y - c.y) > 2f) continue;
                if (Vector3.Distance(new Vector3(r.bounds.center.x, c.y, r.bounds.center.z), c) > 80f) continue;
                circles.Add(r.bounds);
            }
            if (circles.Count == 0) { Debug.LogWarning("[Hollow Tower] No Star Circles found near the Warden Encounter."); return; }
            // The circle the fight starts on (nearest the encounter) is left out, so waves come from the outer circles.
            circles.Sort((a, b) => Vector3.Distance(a.center, c).CompareTo(Vector3.Distance(b.center, c)));
            var outer = circles.Count > 1 ? circles.GetRange(1, circles.Count - 1) : circles;
            var points = Object.FindObjectsByType<HollowTower.Run.EnemySpawnPoint>();
            for (int i = 0; i < points.Length; i++)
            {
                var b = outer[i % outer.Count];
                int round = i / outer.Count;
                float a = round * 2.3f;
                Vector3 off = round == 0 ? Vector3.zero : new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * b.extents.x * 0.45f;
                Undo.RecordObject(points[i].transform, "Spawn points on circles");
                points[i].transform.position = new Vector3(b.center.x, b.max.y, b.center.z) + off;
                Undo.RecordObject(points[i], "Spawn points on circles");
                points[i].radius = Mathf.Max(1.5f, b.extents.x * 0.35f);
                EditorUtility.SetDirty(points[i]);
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[Hollow Tower] {points.Length} enemy spawn points put on {outer.Count} outer Star Circles. Save the scene (Ctrl+S).");
        }

        [MenuItem("Hollow Tower/Debug/Start Warden Fight Now")]
        public static void StartNow()
        {
            if (!Application.isPlaying) { Debug.LogWarning("[Hollow Tower] Press Play first."); return; }
            var enc = Object.FindAnyObjectByType<WardenEncounter>();
            if (enc == null) { Debug.LogWarning("[Hollow Tower] No Warden Encounter in this scene."); return; }
            foreach (var e in Object.FindObjectsByType<HollowTower.Enemies.EnemyBase>())
            {
                var h = e.GetComponent<HollowTower.Core.Health>();
                if (h != null) h.TakeDamage(99999f);
            }
            enc.Begin(() =>
            {
                foreach (var ex in Object.FindObjectsByType<HollowTower.Run.LevelExit>())
                    if (ex.Type != HollowTower.Run.ExitType.StartRun) ex.Open();
            });
        }

        private static GameObject FindPrefab(string name)
        {
            foreach (var g in AssetDatabase.FindAssets(name + " t:Prefab"))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                if (System.IO.Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<GameObject>(p);
            }
            return null;
        }
    }
}
