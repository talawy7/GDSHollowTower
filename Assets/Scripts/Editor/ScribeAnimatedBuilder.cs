// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Hollow Tower > Make Scribe (Animated)   (5 Dec)
// The Scribe's sculpt had no skeleton, so Claude rigged it in Blender (Mixamo bone names, T-pose):
// Assets/Art/Characters/Scribe/Rigged/Scribe_Rigged.fbx. This tool:
//   1. imports it as a Humanoid, with her existing materials (Art/Characters/Scribe/Materials) put back on
//   2. builds Scribe.controller: Idle (Breathing) <-> Walk (the player's walk), driven by "Speed"
//   3. saves a copy of the old still model as Prefabs/Made Models/ScribeModel_Static.prefab (once)
//   4. replaces Resources/ScribeModel.prefab (what ScribeNPC loads) with the animated one
// To go back: copy ScribeModel_Static.prefab over Resources/ScribeModel.prefab.

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class ScribeAnimatedBuilder
    {
        private const string Dir = "Assets/Art/Characters/Scribe";
        private const string RigDir = Dir + "/Rigged";
        private const string Fbx = RigDir + "/Scribe_Rigged.fbx";
        private const string Ctrl = RigDir + "/Scribe.controller";
        private const string PlayerAnims = "Assets/Art/Characters/Yennefer/Animations";
        private const string ResPrefab = "Assets/Resources/ScribeModel.prefab";
        private const string Backup = "Assets/Prefabs/Made Models/ScribeModel_Static.prefab";

        [MenuItem("Hollow Tower/Make Scribe (Animated)")]
        public static void Make()
        {
            var imp = AssetImporter.GetAtPath(Fbx) as ModelImporter;
            if (imp == null) { Debug.LogWarning("[Hollow Tower] Missing " + Fbx); return; }

            // 1. Humanoid + her old materials
            imp.animationType = ModelImporterAnimationType.Human;
            imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            imp.importAnimation = false;
            imp.isReadable = false;
            imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { Dir + "/Materials" }))
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (mat != null) imp.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mat.name), mat);
            }
            imp.SaveAndReimport();
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Fbx);
            Avatar avatar = null;
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath(Fbx)) if (a is Avatar av) avatar = av;
            if (avatar == null || !avatar.isHuman)
            {
                Debug.LogWarning("[Hollow Tower] The Scribe's skeleton didn't map as a Humanoid. Check the FBX's Rig tab.");
                return;
            }

            // 2. controller from the player's clips
            var clips = new List<AnimationClip>();
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { PlayerAnims }))
                foreach (var a in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)))
                    if (a is AnimationClip c && !c.name.StartsWith("__preview__")) clips.Add(c);
            AnimationClip Find(string key) { foreach (var c in clips) if (c.name.Contains(key)) return c; return null; }
            var idle = Find("Breathing");
            var walk = Find("Start_Walking");
            if (idle == null || walk == null) { Debug.LogWarning("[Hollow Tower] Missing the player's Breathing / Start_Walking clips in " + PlayerAnims); return; }

            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(Ctrl);
            if (ctrl == null) ctrl = AnimatorController.CreateAnimatorControllerAtPath(Ctrl);
            else
            {
                ctrl.parameters = new AnimatorControllerParameter[0];
                ctrl.layers = new AnimatorControllerLayer[0];
                foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(Ctrl))
                    if (sub != ctrl && sub != null) Object.DestroyImmediate(sub, true);
                ctrl.AddLayer("Base Layer");
            }
            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            var sm = ctrl.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle"); sIdle.motion = idle;
            var sWalk = sm.AddState("Walk"); sWalk.motion = walk;
            sm.defaultState = sIdle;
            var t1 = sIdle.AddTransition(sWalk); t1.hasExitTime = false; t1.duration = 0.25f;
            t1.AddCondition(AnimatorConditionMode.Greater, 0.15f, "Speed");
            var t2 = sWalk.AddTransition(sIdle); t2.hasExitTime = false; t2.duration = 0.3f;
            t2.AddCondition(AnimatorConditionMode.Less, 0.1f, "Speed");
            EditorUtility.SetDirty(ctrl);

            // 3. keep the old still model
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ResPrefab) != null && AssetDatabase.LoadAssetAtPath<GameObject>(Backup) == null)
                AssetDatabase.CopyAsset(ResPrefab, Backup);

            // 4. the animated prefab ScribeNPC loads
            var root = new GameObject("ScribeModel");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            inst.transform.SetParent(root.transform, false);
            var anim = inst.GetComponent<Animator>();
            if (anim == null) anim = inst.AddComponent<Animator>();
            anim.avatar = avatar;
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            PrefabUtility.SaveAsPrefabAsset(root, ResPrefab);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            Debug.Log("[Hollow Tower] The Scribe is animated now (Resources/ScribeModel). Old still model kept at " + Backup);
        }
    }
}
