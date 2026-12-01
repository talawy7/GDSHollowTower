// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// EDITOR ONLY. Menu: Hollow Tower > Create Tutorial Scene
// Makes Assets/LevelScenes/Run/Tutorial.unity: a placeholder training room ("The Scribe's Memory")
// with the player, 5 training dummies, 3 goblin spawn points and the TutorialManager.
// It never overwrites an existing Tutorial scene: redesign the room freely, keep the Player,
// the dummies (TrainingDummy) and the "GoblinSpawn" objects.

using HollowTower.CameraSystem;
using HollowTower.Core;
using HollowTower.Rooms;
using HollowTower.Testing;
using HollowTower.Tutorial;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using B = HollowTower.EditorTools.SpellTestSceneBuilder;

namespace HollowTower.EditorTools
{
    public static class TutorialSceneBuilder
    {
        private const string ScenePath = "Assets/LevelScenes/Run/Tutorial.unity";
        private const string PlayerPrefabPath = "Assets/Prefabs/Player.prefab";
        private const int PlayerLayer = 2;

        [MenuItem("Hollow Tower/Create Tutorial Scene")]
        public static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                B.AddSceneToBuildSettings(ScenePath);
                Debug.Log("[Hollow Tower] Tutorial scene already exists (kept yours). It is in the Build Settings.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (playerPrefab == null) { Debug.LogError("[Hollow Tower] Missing " + PlayerPrefabPath + ". Run 'Create Run Scenes' first."); return; }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            var a = B.EnsureCoreAssets();

            var sun = Object.FindAnyObjectByType<Light>();
            if (sun != null)
            {
                sun.intensity = 0.6f;
                sun.color = new Color(1f, 0.75f, 0.75f);
                sun.transform.rotation = Quaternion.Euler(55f, -35f, 0f);
            }

            // Room (placeholder): 28 x 22 with walls.
            var level = new GameObject("Level (design here)");
            var surface = level.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~(1 << PlayerLayer);
            level.AddComponent<RuntimeNavMeshBaker>();
            var lt = level.transform;
            float w = 28f, d = 22f;
            B.Block("Floor", lt, new Vector3(0, -0.5f, 0), new Vector3(w, 1, d), a.floorMat);
            B.Block("Wall_N", lt, new Vector3(0, 0.5f, d / 2 + 0.5f), new Vector3(w + 2, 1, 1), a.wallMat);
            B.Block("Wall_S", lt, new Vector3(0, 0.5f, -d / 2 - 0.5f), new Vector3(w + 2, 1, 1), a.wallMat);
            B.Block("Wall_E", lt, new Vector3(w / 2 + 0.5f, 0.5f, 0), new Vector3(1, 1, d), a.wallMat);
            B.Block("Wall_W", lt, new Vector3(-w / 2 - 0.5f, 0.5f, 0), new Vector3(1, 1, d), a.wallMat);

            // Player
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.position = new Vector3(0, 1f, -7f);

            var cam = Object.FindAnyObjectByType<Camera>();
            if (cam != null)
            {
                cam.backgroundColor = new Color(0.06f, 0.02f, 0.03f);
                cam.clearFlags = CameraClearFlags.SolidColor;
                var tdc = cam.gameObject.AddComponent<TopDownCamera>();
                B.SetRef(tdc, "target", player.transform);
            }

            // Damage numbers etc. (same helper as the other scenes)
            var hud = new GameObject("TestHUD").AddComponent<SpellTestHUD>();
            var hso = new SerializedObject(hud);
            hso.FindProperty("player").objectReferenceValue = player;
            B.SetArray(hso.FindProperty("allElements"), a.fire, a.ice, a.lightning);
            hso.ApplyModifiedPropertiesWithoutUndo();

            // Dummies in an arc in front of the player.
            var dummies = new GameObject("Dummies").transform;
            Vector3[] spots = { new Vector3(-6, 1, -3), new Vector3(-3, 1, -1.5f), new Vector3(0, 1, -1), new Vector3(3, 1, -1.5f), new Vector3(6, 1, -3) };
            for (int i = 0; i < spots.Length; i++) Dummy($"Dummy_{i + 1}", dummies, spots[i], a.dummyMat);

            // Goblin spawn points (the final test).
            var gs = new GameObject("GoblinSpawns").transform;
            Vector3[] gspots = { new Vector3(-10, 0, 8), new Vector3(10, 0, 8), new Vector3(0, 0, 9) };
            for (int i = 0; i < gspots.Length; i++)
            {
                var g = new GameObject($"GoblinSpawn_{i + 1}");
                g.transform.SetParent(gs, false);
                g.transform.position = gspots[i];
            }

            // Tutorial logic
            var tm = new GameObject("TutorialManager").AddComponent<TutorialManager>();
            var so = new SerializedObject(tm);
            so.FindProperty("fire").objectReferenceValue = a.fire;
            so.FindProperty("ice").objectReferenceValue = a.ice;
            so.FindProperty("lightning").objectReferenceValue = a.lightning;
            so.FindProperty("goblinPrefab").objectReferenceValue = a.goblin;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            B.AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Hollow Tower] Tutorial scene created: " + ScenePath + ". Redesign the room freely; keep the Player, dummies and GoblinSpawn points.");
        }

        private static void Dummy(string name, Transform parent, Vector3 pos, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            var health = go.AddComponent<Health>();
            var hso = new SerializedObject(health);
            hso.FindProperty("maxHealth").floatValue = 150f;
            hso.FindProperty("team").enumValueIndex = (int)Team.Enemy;
            hso.ApplyModifiedPropertiesWithoutUndo();
            go.AddComponent<TrainingDummy>();
        }
    }
}
