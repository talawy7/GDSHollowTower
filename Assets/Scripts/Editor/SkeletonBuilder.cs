// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 10 Dec: Hollow Tower > Make Skeleton Monsters
//   Turns the Skeleton Mega Pack (Assets/Skeleton Mega Pack) into six enemy types for the game:
//   Brute, Warrior, Knight, Archer, Mage and King (see SkeletonEnemy.cs for what each one does).
//   - The pack's materials are switched to URP Lit (they were made for the old Standard shader and
//     would show pink). Textures, colours, normal maps and double-sided / cut-out parts are kept.
//   - The pack's animations: idle / walk / run loop, and the body stays on the spot (no drifting).
//   - One Animator Controller per kind (Art/Characters/Skeletons): a Speed blend (idle > walk > run)
//     and the states SkeletonEnemy plays (Attack, Attack2, Special, Hit, Death, ...).
//   - EnemyData assets (Data/Enemies/Skeleton*.asset). Made once; if they exist they are NOT changed,
//     so tune the numbers there freely.
//   - Prefabs: Prefabs/Enemies/Skeletons/Skeleton <Kind>.prefab (Health, NavMeshAgent, collider,
//     SkeletonEnemy, EnemyAnimator for the hit / frozen tint). Put them in a FloorData wave to use them.
//   Nothing in any scene is changed. Safe to run again.
// Hollow Tower > Debug > Spawn Skeletons Near Player (Play mode): one of each, to try them out.
// 10 Dec (later): Prefabs/Enemies/Skeletons/ArrowVisual.prefab: the pack's Arrow model, turned so its tip points
//   forward (+Z) and about 0.9 m long. The Archer shoots it instead of a plain glowing ball.
// 10 Dec (later): the FBX files are only re-imported when their settings change (no repeated pack warnings).
// 10 Dec (later): the Mage's bolts get the Lightning spell's effect (Data/Elements, ElementData.projectile).

using System.Collections.Generic;
using HollowTower.Data;
using HollowTower.Enemies;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;

namespace HollowTower.EditorTools
{
    public static class SkeletonBuilder
    {
        private const string Pack = "Assets/Skeleton Mega Pack";
        private const string ControllerDir = "Assets/Art/Characters/Skeletons";
        private const string DataDir = "Assets/Data/Enemies";
        private const string PrefabDir = "Assets/Prefabs/Enemies/Skeletons";

        private class Kind
        {
            public SkeletonKind kind;
            public string name, fbx, prefab;
            public float height, radius, special;
            public Dictionary<string, string[]> roles; // state name -> clip names to try (first found wins)
            public System.Action<EnemyData> stats;
        }

        private static string[] C(params string[] names) => names;

        private static List<Kind> Kinds() => new List<Kind>
        {
            new Kind
            {
                kind = SkeletonKind.Brute, name = "Brute", height = 1.9f, radius = 0.45f, special = 7f,
                fbx = Pack + "/Male Human Skeleton/Mesh/Skeleton.fbx",
                prefab = Pack + "/Male Human Skeleton/Prefab/Skeleton 1.prefab",
                roles = new Dictionary<string, string[]>
                {
                    { "Idle", C("Idle") }, { "Walk", C("Walk") }, { "Run", C("RunWithWeapon", "Walk2") },
                    { "Attack", C("AttackOneHanded1") }, { "Attack2", C("AttackOneHanded2") },
                    { "Special", C("AggressiveOneHanded") }, { "Hit", C("GetDamage1") }, { "Death", C("Death") },
                },
                stats = d => Set(d, "SkeletonBrute", "Skeleton Brute", 45, 3.6f, 9, 1.7f, 0.45f, 0.45f, 1.1f, 1.6f, 2),
            },
            new Kind
            {
                kind = SkeletonKind.Warrior, name = "Warrior", height = 2.0f, radius = 0.5f, special = 8f,
                fbx = Pack + "/SkeletonWarrior/Mesh/SkeletonWarrior.fbx",
                prefab = Pack + "/SkeletonWarrior/Prefabs/SkeletonWarrior.prefab",
                roles = new Dictionary<string, string[]>
                {
                    { "Idle", C("Idle") }, { "Walk", C("Walk") }, { "Run", C("Run") },
                    { "Attack", C("Attack") }, { "Attack2", C("Attack2") }, { "Special", C("Casting", "Idle2") },
                    { "Charge", C("Run") }, { "Kick", C("Kick") }, { "Hit", C("Impact") }, { "Death", C("Death") },
                },
                stats = d => Set(d, "SkeletonWarrior", "Skeleton Warrior", 70, 3.2f, 12, 1.9f, 0.55f, 0.5f, 1.3f, 1.7f, 3),
            },
            new Kind
            {
                kind = SkeletonKind.Knight, name = "Knight", height = 2.2f, radius = 0.55f, special = 6f,
                fbx = Pack + "/SkeletonKnight/Mesh/SkeletonKnight.fbx",
                prefab = Pack + "/SkeletonKnight/Prefab/SkeletonKnight.prefab",
                roles = new Dictionary<string, string[]>
                {
                    { "Idle", C("Idle") }, { "Walk", C("Walk") }, { "Run", C("Run") },
                    { "Attack", C("Attack1") }, { "Attack2", C("Attack2") }, { "Special", C("Attack3") },
                    { "Buff", C("Buff", "Buff2") }, { "Hit", C("Impact") }, { "Death", C("Death1") },
                },
                stats = d => Set(d, "SkeletonKnight", "Skeleton Knight", 130, 2.4f, 20, 2.4f, 0.9f, 0.8f, 1.6f, 1.8f, 4),
            },
            new Kind
            {
                kind = SkeletonKind.Archer, name = "Archer", height = 1.9f, radius = 0.45f, special = 9f,
                fbx = Pack + "/SkeletonArcher/Mesh/SkeletonArcher.fbx",
                prefab = Pack + "/SkeletonArcher/Prefab/SkeletonArcher.prefab",
                roles = new Dictionary<string, string[]>
                {
                    { "Idle", C("Idle") }, { "Walk", C("Walk") }, { "Run", C("Run") },
                    { "Attack", C("DrawArrow") }, { "Release", C("Shoot", "AimRecoil") },
                    { "Melee", C("MeleeAttack1") }, { "Hit", C("React1") }, { "Death", C("Death1") },
                },
                stats = d =>
                {
                    Set(d, "SkeletonArcher", "Skeleton Archer", 35, 3.3f, 8, 1.8f, 0.7f, 0.4f, 1.8f, 1.6f, 2);
                    d.preferredDistance = 9f; d.retreatDistance = 5f;
                },
            },
            new Kind
            {
                kind = SkeletonKind.Mage, name = "Mage", height = 1.95f, radius = 0.45f, special = 8f,
                fbx = Pack + "/SkeletonMage/Mesh/SkeletonMage.fbx",
                prefab = Pack + "/SkeletonMage/Prefab/SkeletonMage.prefab",
                roles = new Dictionary<string, string[]>
                {
                    { "Idle", C("Idle") }, { "Walk", C("Walk") }, { "Run", C("Run") },
                    { "Attack", C("CastingAttack1") }, { "Attack2", C("CastingAttack2") }, { "Special", C("CastingAttack3") },
                    { "Channel", C("IdleCasting") }, { "Melee", C("MeleeAttack1") }, { "Hit", C("Hurt1") }, { "Death", C("Death") },
                },
                stats = d =>
                {
                    Set(d, "SkeletonMage", "Skeleton Mage", 40, 3.0f, 10, 1.8f, 0.6f, 0.4f, 2.0f, 1.6f, 3);
                    d.preferredDistance = 8f; d.retreatDistance = 4.5f;
                    d.projectileSpeed = 9f; d.projectileRadius = 0.32f; d.projectileColor = new Color(0.6f, 0.3f, 1f);
                },
            },
            new Kind
            {
                kind = SkeletonKind.King, name = "King", height = 2.9f, radius = 0.8f, special = 6f,
                fbx = Pack + "/SkeletonKing/Mesh/SkeletonKing.fbx",
                prefab = Pack + "/SkeletonKing/Prefab/SkeletonKing.prefab",
                roles = new Dictionary<string, string[]>
                {
                    { "Idle", C("IdleTwoHanded1", "Idle1") }, { "Walk", C("WalkTwoHanded", "Walk") }, { "Run", C("RunTwoHanded") },
                    { "Attack", C("AttackTwoHanded1") }, { "Attack2", C("AttackTwoHanded2") }, { "Special", C("AttackTwoHanded3") },
                    { "Cast", C("Casting") }, { "Hit", C("HitReactionTwoHanded", "HitReactionTwoHanded2") }, { "Death", C("Death") },
                },
                stats = d =>
                {
                    Set(d, "SkeletonKing", "Skeleton King", 420, 2.6f, 26, 2.8f, 1.0f, 0.9f, 1.8f, 2.4f, 15);
                    d.eliteHealthMultiplier = 1.6f; d.eliteDamageMultiplier = 1.25f; d.eliteScale = 1.1f;
                },
            },
        };

        private static readonly HashSet<string> LoopRoles = new HashSet<string> { "Idle", "Walk", "Run", "Channel", "Charge" };

        private static void Set(EnemyData d, string id, string display, float hp, float speed, float dmg, float range,
                                float windup, float recovery, float cooldown, float area, int ink)
        {
            d.id = id; d.displayName = display; d.maxHealth = hp; d.moveSpeed = speed; d.turnSpeed = 420f;
            d.detectionRange = 16f; d.attackDamage = dmg; d.attackRange = range; d.attackWindup = windup;
            d.attackRecovery = recovery; d.attackCooldown = cooldown; d.attackAreaRadius = area; d.soulInk = ink;
        }

        [MenuItem("Hollow Tower/Make Skeleton Monsters")]
        public static void Make()
        {
            if (!AssetDatabase.IsValidFolder(Pack))
            {
                Debug.LogWarning("[Hollow Tower] Skeleton Mega Pack not found at " + Pack + ". Import it first.");
                return;
            }
            Folder(ControllerDir); Folder(DataDir); Folder(PrefabDir);

            int mats = ConvertMaterials();
            GameObject brute = null;
            var made = new List<string>();
            try
            {
                var kinds = Kinds();
                for (int i = 0; i < kinds.Count; i++)
                {
                    var k = kinds[i];
                    EditorUtility.DisplayProgressBar("Make Skeleton Monsters", k.name, (float)i / kinds.Count);
                    var prefab = MakeOne(k, brute);
                    if (prefab == null) continue;
                    if (k.kind == SkeletonKind.Brute) brute = prefab;
                    made.Add(k.name);
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Hollow Tower] Skeletons made ({string.Join(", ", made)}) in {PrefabDir}. {mats} pack materials switched to URP. " +
                      "Add them to a FloorData wave, or try them with Debug > Spawn Skeletons Near Player.");
        }

        private static GameObject MakeOne(Kind k, GameObject brute)
        {
            var packPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(k.prefab);
            if (packPrefab == null) { Debug.LogWarning("[Hollow Tower] Skeletons: missing " + k.prefab); return null; }

            var controller = MakeController(k);

            string dataPath = $"{DataDir}/Skeleton{k.name}.asset";
            var data = AssetDatabase.LoadAssetAtPath<EnemyData>(dataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<EnemyData>();
                k.stats(data);
                AssetDatabase.CreateAsset(data, dataPath);
            }

            var root = new GameObject("Skeleton " + k.name);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(packPrefab);
            model.name = "Model";
            model.transform.SetParent(root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;

            // Same size as the other enemies, feet on the floor.
            var b = Bounds(model);
            if (b.size.y > 0.01f)
            {
                model.transform.localScale *= k.height / b.size.y;
                b = Bounds(model);
                model.transform.localPosition = new Vector3(0f, -b.min.y, 0f);
            }

            var animator = model.GetComponentInChildren<Animator>();
            if (animator == null) animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = true;
            foreach (var c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach (var rb in model.GetComponentsInChildren<Rigidbody>()) Object.DestroyImmediate(rb);

            var col = root.AddComponent<CapsuleCollider>();
            col.radius = k.radius; col.height = k.height; col.center = new Vector3(0f, k.height * 0.5f, 0f);

            var enemy = root.AddComponent<SkeletonEnemy>(); // adds Health and NavMeshAgent
            enemy.kind = k.kind;
            enemy.specialCooldown = k.special;
            if (k.kind == SkeletonKind.King) enemy.minionPrefab = brute;
            if (k.kind == SkeletonKind.Archer) enemy.arrowVfx = MakeArrowVisual();
            if (k.kind == SkeletonKind.Mage)
                foreach (var g in AssetDatabase.FindAssets("t:ElementData"))
                {
                    var ed = AssetDatabase.LoadAssetAtPath<ElementData>(AssetDatabase.GUIDToAssetPath(g));
                    if (ed == null || ed.type != ElementType.Lightning || ed.projectile == null) continue;
                    enemy.magicBoltVfx = ed.projectile.vfx;
                    enemy.magicBoltHitVfx = ed.projectile.hitVfx;
                }
            var so = new SerializedObject(enemy);
            so.FindProperty("data").objectReferenceValue = data;
            so.ApplyModifiedPropertiesWithoutUndo();

            var agent = root.GetComponent<NavMeshAgent>();
            agent.radius = k.radius; agent.height = k.height; agent.speed = data.moveSpeed;

            var anim = root.AddComponent<EnemyAnimator>();
            var ao = new SerializedObject(anim);
            ao.FindProperty("model").objectReferenceValue = model.transform;
            ao.ApplyModifiedPropertiesWithoutUndo();

            string path = $"{PrefabDir}/Skeleton {k.name}.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        /// <summary>The pack's arrow, tip pointing +Z, ~0.9 m long, centred. Saved as ArrowVisual.prefab.</summary>
        private static GameObject MakeArrowVisual()
        {
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + "/SkeletonArcher/Prefab/Arrow.prefab");
            if (src == null) return null;
            var root = new GameObject("ArrowVisual");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(src);
            inst.transform.SetParent(root.transform, false);
            foreach (var c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach (var rb in inst.GetComponentsInChildren<Rigidbody>()) Object.DestroyImmediate(rb);

            // All the arrow's points, in the root's space.
            var pts = new List<Vector3>();
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>())
                if (mf.sharedMesh != null)
                    foreach (var v in mf.sharedMesh.vertices) pts.Add(root.transform.InverseTransformPoint(mf.transform.TransformPoint(v)));
            foreach (var sm in inst.GetComponentsInChildren<SkinnedMeshRenderer>())
                if (sm.sharedMesh != null)
                    foreach (var v in sm.sharedMesh.vertices) pts.Add(root.transform.InverseTransformPoint(sm.transform.TransformPoint(v)));
            if (pts.Count == 0) { Object.DestroyImmediate(root); return null; }

            Vector3 min = pts[0], max = pts[0];
            foreach (var p in pts) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
            Vector3 size = max - min;
            int axis = size.x >= size.y && size.x >= size.z ? 0 : size.y >= size.z ? 1 : 2;
            float lo = min[axis], hi = max[axis], len = Mathf.Max(0.0001f, hi - lo);
            // The feathers are the wider end, so the tip is the other end.
            float WidthNear(float end)
            {
                float w = 0f;
                foreach (var p in pts)
                    if (Mathf.Abs(p[axis] - end) < len * 0.15f)
                    {
                        var q = p; q[axis] = 0f;
                        Vector3 c = (min + max) * 0.5f; c[axis] = 0f;
                        w = Mathf.Max(w, (q - c).magnitude);
                    }
                return w;
            }
            float tipSign = WidthNear(hi) <= WidthNear(lo) ? 1f : -1f;
            Vector3 dir = Vector3.zero; dir[axis] = tipSign;

            float scale = 0.9f / len;
            Vector3 centre = (min + max) * 0.5f;
            var rot = Quaternion.FromToRotation(dir, Vector3.forward);
            inst.transform.localRotation = rot * inst.transform.localRotation;
            inst.transform.localScale = inst.transform.localScale * scale;
            inst.transform.localPosition = rot * (inst.transform.localPosition - centre) * scale;

            string path = PrefabDir + "/ArrowVisual.prefab";
            var saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return saved;
        }

        private static Bounds Bounds(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // ---------- animations ----------

        private static string Short(string clip)
        {
            int i = clip.LastIndexOf('|');
            return i >= 0 ? clip.Substring(i + 1) : clip;
        }

        private static AnimatorController MakeController(Kind k)
        {
            // Loop the moving clips, keep the body on the spot.
            var imp = AssetImporter.GetAtPath(k.fbx) as ModelImporter;
            var loopClips = new HashSet<string>();
            foreach (var role in k.roles) if (LoopRoles.Contains(role.Key)) foreach (var n in role.Value) loopClips.Add(n.ToLowerInvariant());
            if (imp != null)
            {
                var clips = imp.clipAnimations;
                if (clips == null || clips.Length == 0) clips = imp.defaultClipAnimations;
                bool changed = imp.clipAnimations == null || imp.clipAnimations.Length == 0;
                foreach (var c in clips)
                {
                    bool loop = loopClips.Contains(Short(c.name).ToLowerInvariant());
                    if (c.loopTime != loop || !c.lockRootRotation || !c.lockRootHeightY || !c.lockRootPositionXZ
                        || !c.keepOriginalOrientation || !c.keepOriginalPositionY || !c.keepOriginalPositionXZ) changed = true;
                    c.loopTime = loop;
                    c.lockRootRotation = c.lockRootHeightY = c.lockRootPositionXZ = true;
                    c.keepOriginalOrientation = c.keepOriginalPositionY = c.keepOriginalPositionXZ = true;
                }
                // 10 Dec: only re-import when something changed (each re-import repeats the pack's own FBX warnings).
                if (changed) { imp.clipAnimations = clips; imp.SaveAndReimport(); }
            }

            var all = new List<AnimationClip>();
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(k.fbx))
                if (o is AnimationClip ac && !ac.name.StartsWith("__preview")) all.Add(ac);

            AnimationClip Find(string role)
            {
                if (!k.roles.TryGetValue(role, out var names)) return null;
                foreach (var n in names)
                    foreach (var c in all) if (Short(c.name).Equals(n, System.StringComparison.OrdinalIgnoreCase)) return c;
                foreach (var n in names)
                    foreach (var c in all) if (Short(c.name).IndexOf(n, System.StringComparison.OrdinalIgnoreCase) >= 0) return c;
                Debug.LogWarning($"[Hollow Tower] Skeleton {k.name}: no animation for {role}.");
                return null;
            }

            // Reuse the controller if it exists (keeps its ID, so prefab links never break).
            string path = $"{ControllerDir}/Skeleton{k.name}.controller";
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(path);
            else
            {
                foreach (var p in ctrl.parameters) ctrl.RemoveParameter(p);
                var old = ctrl.layers[0].stateMachine;
                foreach (var t in old.anyStateTransitions) old.RemoveAnyStateTransition(t);
                foreach (var st in old.states) old.RemoveState(st.state);
                foreach (var sub in old.stateMachines) old.RemoveStateMachine(sub.stateMachine);
            }
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var sm = ctrl.layers[0].stateMachine;

            // Idle > walk > run on Speed (0..1, from EnemyAnimator).
            var loco = sm.AddState("Locomotion", new Vector3(300, 0, 0));
            var tree = new BlendTree { name = "Locomotion", blendParameter = "Speed", useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, ctrl);
            tree.hideFlags = HideFlags.HideInHierarchy;
            var idle = Find("Idle"); var walk = Find("Walk"); var run = Find("Run");
            if (idle != null) tree.AddChild(idle, 0f);
            if (walk != null) tree.AddChild(walk, 0.35f);
            if (run != null) tree.AddChild(run, 1f);
            loco.motion = tree;
            sm.defaultState = loco;

            int row = 0;
            foreach (var role in k.roles.Keys)
            {
                if (role == "Idle" || role == "Walk" || role == "Run") continue;
                var clip = Find(role);
                if (clip == null) continue;
                var st = sm.AddState(role, new Vector3(600, 60 * row++, 0));
                st.motion = clip;
                if (role == "Death") continue; // stays down
                var back = st.AddTransition(loco);
                back.hasExitTime = true;
                back.exitTime = role == "Channel" || role == "Charge" ? 3f : 0.92f;
                back.duration = 0.15f;
            }
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        // ---------- materials ----------

        /// <summary>Standard / custom built-in shaders -> URP Lit, keeping the textures. Returns how many changed.</summary>
        private static int ConvertMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) return 0;
            int n = 0;
            foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { Pack }))
            {
                var path = AssetDatabase.GUIDToAssetPath(g);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m == null || m.shader == null) continue;
                string sn = m.shader.name;
                if (sn.StartsWith("Universal Render Pipeline") || sn.StartsWith("Shader Graphs")) continue;

                Texture Tex(string p) => m.HasProperty(p) ? m.GetTexture(p) : null;
                float F(string p, float def) => m.HasProperty(p) ? m.GetFloat(p) : def;
                var main = Tex("_MainTex"); var bump = Tex("_BumpMap"); var metal = Tex("_MetallicGlossMap");
                var occ = Tex("_OcclusionMap"); var emi = Tex("_EmissionMap");
                Color col = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                Color emiC = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
                float mode = F("_Mode", 0f), cutoff = F("_Cutoff", 0.5f), gloss = F("_Glossiness", 0.4f), metallic = F("_Metallic", 0f);
                string low = (sn + " " + m.name).ToLowerInvariant();
                bool twoSided = low.Contains("double") || low.Contains("twoside") || low.Contains("two side") || low.Contains("hair") || low.Contains("fur");
                bool cut = mode >= 1f || low.Contains("transparen") || low.Contains("hair") || low.Contains("fur") || low.Contains("alpha");

                m.shader = lit;
                if (main != null) m.SetTexture("_BaseMap", main);
                m.SetColor("_BaseColor", col);
                if (bump != null) { m.SetTexture("_BumpMap", bump); m.EnableKeyword("_NORMALMAP"); }
                if (metal != null) { m.SetTexture("_MetallicGlossMap", metal); m.EnableKeyword("_METALLICSPECGLOSSMAP"); }
                if (occ != null) { m.SetTexture("_OcclusionMap", occ); m.EnableKeyword("_OCCLUSIONMAP"); }
                m.SetFloat("_Smoothness", gloss);
                m.SetFloat("_Metallic", metallic);
                if (emi != null || emiC.maxColorComponent > 0.01f)
                {
                    if (emi != null) m.SetTexture("_EmissionMap", emi);
                    m.SetColor("_EmissionColor", emiC);
                    m.EnableKeyword("_EMISSION");
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                }
                if (cut)
                {
                    m.SetFloat("_AlphaClip", 1f);
                    m.SetFloat("_Cutoff", mode >= 2f ? 0.3f : cutoff);
                    m.EnableKeyword("_ALPHATEST_ON");
                    m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
                }
                if (twoSided) m.SetFloat("_Cull", 0f);
                EditorUtility.SetDirty(m);
                n++;
            }
            AssetDatabase.SaveAssets();
            return n;
        }

        private static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }

        // ---------- try them ----------

        [MenuItem("Hollow Tower/Debug/Spawn Skeletons Near Player")]
        public static void SpawnTest()
        {
            if (!Application.isPlaying) { Debug.LogWarning("[Hollow Tower] Press Play first."); return; }
            var player = Object.FindAnyObjectByType<HollowTower.Player.PlayerController>();
            if (player == null) { Debug.LogWarning("[Hollow Tower] No player in this scene."); return; }
            int i = 0;
            foreach (var g in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabDir }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g));
                if (prefab == null) continue;
                // Try 9 m away, then closer, until there is floor (NavMesh) there.
                Vector3 dir = Quaternion.Euler(0f, i++ * 60f, 0f) * Vector3.forward;
                Vector3 p = player.transform.position;
                for (float dist = 9f; dist >= 2f; dist -= 1.5f)
                    if (NavMesh.SamplePosition(player.transform.position + dir * dist, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)) { p = hit.position; break; }
                var go = Object.Instantiate(prefab, p, Quaternion.identity);
                var e = go.GetComponent<EnemyBase>();
                if (e != null) e.Alert();
            }
        }
    }
}
