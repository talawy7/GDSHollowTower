// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 9 Dec: Hollow Tower > Floor 3: Monsters, Fog And Abyss
// For Tala's Floor 3 layout (main hall x -5..21, z -61..-133, two pits, entrance at the bottom star):
//   1. Monsters: the enemy spawn points move from the old test floor onto Tala's level (8 points, away from
//      the pits); the player starts at the entrance star; the exit sits in the top room.
//   2. The old test floor (the blue square from "Create Run Scenes") is hidden (renderers off, not deleted).
//   3. Fog + mood: dark purple fog, dark background, purple ambient light.
//   9 Dec (v6): invisible walls around the two pits so the player can't fall in (enemies ignore them).
//   9 Dec (v5): clouds inside the two open pits, with wisps rising out of them.
//   9 Dec (v4): drifting mist: thin low clouds over the floor, thick fog banks rolling in the abyss.
//   9 Dec (v3): if Art/Environment/Abyss/AbyssBackdrop.png exists (Tala's painting) it becomes the background.
//   9 Dec (v2): deeper abyss: a second ring of big ruins far down, support pillars plunging under the level,
//      dark fog layers that hide the depths, glowing red cracks at the bottom.
//   4. "Abyss (outside the map)": broken arches, pillars and walls from Multistory Dungeons 2 floating around
//      and below the level, hanging chains, a red glow rising from below (and under the pits), drifting embers.
//      None of it has colliders, and it is excluded from the NavMesh, so it never blocks anything.
//      AbyssFallCatcher puts the player back on the floor if she walks off an open edge.
// 10 Dec: Hollow Tower > Boss: Fog And Abyss: the same fog, purple light and abyss around Tala's star plaza in
// the Boss scene (the abyss is built around the plaza's size and moved up to its floor height; no pits).
// Running it again rebuilds the Abyss (same layout) and puts the spawn points back. Ctrl+Z undoes it all.
// 11 Dec: the "abyss around a level" part is now BuildAbyssAround() (used by Boss and by Floor 4 in Floor4Mood).
//   The Boss menu item does exactly what it did before.

using System.Collections.Generic;
using HollowTower.Run;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class FloorAtmosphere
    {
        private const string Pack = "Assets/Multistory Dungeons 2/Prefabs/";
        private const string BackdropPath = "Assets/Art/Environment/Abyss/AbyssBackdrop.png";
        // Tala's Floor 3 (9 Dec)
        private static Rect Level = new Rect(-6f, -134f, 28f, 73f); // x, z, width, depth
        private static readonly Vector2[] Spawns =
        {
            new Vector2(-1f, -70f), new Vector2(17f, -70f), new Vector2(8f, -75f), new Vector2(-1f, -87f),
            new Vector2(17f, -87f), new Vector2(8f, -96f), new Vector2(-1f, -106f), new Vector2(15f, -106f),
        };
        private static readonly Vector2 PlayerStart = new Vector2(6f, -128f);
        private static readonly Vector2 ExitSpot = new Vector2(15f, -66f);
        private static Vector2[] Pits = { new Vector2(8.3f, -87f), new Vector2(6.1f, -106f) };
        private static Vector2[] PitSizes = { new Vector2(8.6f, 11f), new Vector2(7f, 12f) }; // inside size (x, z)
        private static Rect[] PitRects = { Rect.MinMaxRect(4f, -92.6f, 12.6f, -81.6f), Rect.MinMaxRect(2.6f, -112f, 9.7f, -100f) };

        public static readonly Color FogColor = new Color(0.10f, 0.06f, 0.13f);
        public static readonly Color Ambient = new Color(0.34f, 0.25f, 0.40f);
        public static readonly Color AbyssRed = new Color(1f, 0.16f, 0.08f);

        [MenuItem("Hollow Tower/Floor 3: Monsters, Fog And Abyss")]
        public static void SetUpFloor3()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "Floor3") { Debug.LogWarning("[Hollow Tower] Open Floor3 first."); return; }
            Undo.SetCurrentGroupName("Floor 3 monsters, fog and abyss");
            int group = Undo.GetCurrentGroup();
            var report = new List<string>();

            // ---------- 1. monsters ----------
            var points = new List<EnemySpawnPoint>(Object.FindObjectsByType<EnemySpawnPoint>());
            points.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            Transform parent = points.Count > 0 ? points[0].transform.parent : null;
            while (points.Count < Spawns.Length && points.Count > 0)
            {
                var copy = Object.Instantiate(points[0].gameObject, parent);
                copy.name = "SpawnPoint_" + (points.Count + 1);
                Undo.RegisterCreatedObjectUndo(copy, "Spawn point");
                points.Add(copy.GetComponent<EnemySpawnPoint>());
            }
            for (int i = 0; i < points.Count && i < Spawns.Length; i++)
            {
                Undo.RecordObject(points[i].transform, "Move spawn point");
                points[i].transform.position = OnFloor(Spawns[i], 0f);
            }
            report.Add($"{Mathf.Min(points.Count, Spawns.Length)} spawn points on your level");

            var player = GameObject.Find("Player");
            if (player != null)
            {
                Undo.RecordObject(player.transform, "Move player");
                player.transform.position = OnFloor(PlayerStart, 1f);
                player.transform.rotation = Quaternion.identity; // facing up the hall
                report.Add("player at the entrance star");
            }
            foreach (var exit in Object.FindObjectsByType<LevelExit>())
            {
                Undo.RecordObject(exit.transform, "Move exit");
                exit.transform.position = OnFloor(ExitSpot, 0f);
                report.Add("exit in the top room");
            }

            // ---------- 2. hide the old test floor ----------
            int hidden = 0;
            var level = GameObject.Find("Level (design here)");
            if (level != null)
                foreach (var r in level.GetComponentsInChildren<Renderer>())
                {
                    Vector3 c = r.bounds.center;
                    if (c.z > -30f && r.enabled) { Undo.RecordObject(r, "Hide test floor"); r.enabled = false; hidden++; }
                }
            if (hidden > 0) report.Add($"old test floor hidden ({hidden} pieces)");

            // ---------- 3. fog and mood ----------
            var rs = RenderSettingsObject();
            if (rs != null) Undo.RecordObject(rs, "Fog");
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogDensity = 0.024f; // 9 Dec: a bit thicker
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Ambient;
            var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            if (cam != null)
            {
                Undo.RecordObject(cam, "Background");
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = FogColor * 0.7f;
                cam.farClipPlane = Mathf.Max(cam.farClipPlane, 200f);
            }

            // ---------- 4. the abyss ----------
            if (!AssetDatabase.IsValidFolder("Assets/Art/Environment")) AssetDatabase.CreateFolder("Assets/Art", "Environment");
            if (!AssetDatabase.IsValidFolder("Assets/Art/Environment/Abyss")) AssetDatabase.CreateFolder("Assets/Art/Environment", "Abyss");
            var old = GameObject.Find("Abyss (outside the map)");
            if (old != null) Undo.DestroyObjectImmediate(old);
            var abyss = new GameObject("Abyss (outside the map)");
            Undo.RegisterCreatedObjectUndo(abyss, "Abyss");
            var mod = abyss.AddComponent<NavMeshModifier>();
            mod.ignoreFromBuild = true;
            BuildRuins(abyss.transform);
            BuildDeepRuins(abyss.transform);
            BuildDepthLayers(abyss.transform);
            BuildChains(abyss.transform);
            BuildGlow(abyss.transform);
            BuildEmbers(abyss.transform);
            BuildMist(abyss.transform);
            abyss.AddComponent<AbyssFallCatcher>(); // walking off an open edge puts you back on the floor
            BuildPitWalls(abyss.transform);
            var backdropTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BackdropPath);
            if (backdropTex != null)
            {
                // Tala's painted abyss replaces the flat red floor and the painted cracks
                abyss.AddComponent<AbyssBackdrop>().picture = backdropTex;
                foreach (var t in abyss.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Deep Red Floor" || t.name == "Glowing Cracks") Object.DestroyImmediate(t.gameObject);
                report.Add("your painted abyss as the background");
            }
            report.Add("fog, purple light and the abyss added");

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Hollow Tower] Floor 3: " + string.Join(", ", report) + ". Press Ctrl+S to keep it.");
        }

        [MenuItem("Hollow Tower/Boss: Fog And Abyss")]
        public static void SetUpBoss()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "Boss") { Debug.LogWarning("[Hollow Tower] Open the Boss scene first."); return; }

            // The plaza: Star Circles and bridges at the Warden Encounter's floor height.
            var enc = Object.FindAnyObjectByType<HollowTower.Enemies.Boss.WardenEncounter>();
            float floorY = enc != null ? enc.transform.position.y : 6f;
            bool any = false; Bounds b = default;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>())
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null) continue;
                string n = mf.sharedMesh.name;
                if (!(n.StartsWith("StarCircle") || n.StartsWith("StarPlazaBridge") || r.name.StartsWith("StarCircle"))) continue;
                if (Mathf.Abs(r.bounds.max.y - floorY) > 1.5f) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) { Debug.LogWarning("[Hollow Tower] No star plaza found at the Warden Encounter's height."); return; }

            Undo.SetCurrentGroupName("Boss fog and abyss");
            int group = Undo.GetCurrentGroup();
            int hidden = BuildAbyssAround(b, floorY, FogColor, Ambient, out _);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"[Hollow Tower] Boss: fog, purple light and the abyss around the plaza ({b.size.x + 4f:0} x {b.size.z + 4f:0} m), old test floor hidden ({hidden} pieces). Press Ctrl+S to keep it.");
        }

        /// <summary>
        /// 11 Dec: fog, the Floor 3 abyss (no pits) built around 'b' and lifted to 'floorY', the fall catcher and the
        /// backdrop painting. Hides the renderers of the old test floor ("Level (design here)"). Returns how many
        /// renderers were hidden; 'abyss' is the new "Abyss (outside the map)" object.
        /// </summary>
        public static int BuildAbyssAround(Bounds b, float floorY, Color fogColor, Color ambient, out GameObject abyssOut)
        {
            abyssOut = null;
            int hidden = 0;
            var keepLevel = Level; var keepPits = Pits; var keepSizes = PitSizes; var keepRects = PitRects;
            Level = Rect.MinMaxRect(b.min.x - 2f, b.min.z - 2f, b.max.x + 2f, b.max.z + 2f);
            Pits = new Vector2[0]; PitSizes = new Vector2[0]; PitRects = new Rect[0];
            try
            {
                var rs = RenderSettingsObject();
                if (rs != null) Undo.RecordObject(rs, "Fog");
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = fogColor;
                RenderSettings.fogDensity = 0.024f;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
                RenderSettings.ambientLight = ambient;
                var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
                if (cam != null)
                {
                    Undo.RecordObject(cam, "Background");
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = fogColor * 0.7f;
                    cam.farClipPlane = Mathf.Max(cam.farClipPlane, 200f);
                }

                // Hide the old blue test floor (renderers only; nothing is deleted).
                var level = GameObject.Find("Level (design here)");
                if (level != null)
                    foreach (var r in level.GetComponentsInChildren<Renderer>())
                        if (r.enabled) { Undo.RecordObject(r, "Hide test floor"); r.enabled = false; hidden++; }

                if (!AssetDatabase.IsValidFolder("Assets/Art/Environment/Abyss")) AssetDatabase.CreateFolder("Assets/Art/Environment", "Abyss");
                var old = GameObject.Find("Abyss (outside the map)");
                if (old != null) Undo.DestroyObjectImmediate(old);
                var abyss = new GameObject("Abyss (outside the map)");
                Undo.RegisterCreatedObjectUndo(abyss, "Abyss");
                abyss.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                BuildRuins(abyss.transform);
                BuildDeepRuins(abyss.transform);
                BuildDepthLayers(abyss.transform);
                BuildChains(abyss.transform);
                BuildGlow(abyss.transform);
                BuildEmbers(abyss.transform);
                BuildMist(abyss.transform);
                // Floor 3's floor is at about 1 m; lift everything to this level's floor.
                abyss.transform.position = new Vector3(0f, floorY - 1.1f, 0f);
                abyss.AddComponent<AbyssFallCatcher>();
                var backdropTex = AssetDatabase.LoadAssetAtPath<Texture2D>(BackdropPath);
                if (backdropTex != null)
                {
                    abyss.AddComponent<AbyssBackdrop>().picture = backdropTex;
                    foreach (var t in abyss.GetComponentsInChildren<Transform>(true))
                        if (t.name == "Deep Red Floor" || t.name == "Glowing Cracks") Object.DestroyImmediate(t.gameObject);
                }
                abyssOut = abyss;
            }
            finally
            {
                Level = keepLevel; Pits = keepPits; PitSizes = keepSizes; PitRects = keepRects;
            }
            return hidden;
        }

        // ---------- ruins ----------
        private static void BuildRuins(Transform root)
        {
            var rnd = new System.Random(3);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            string[] tall = { "Columns/Column_01", "Columns/Column_03", "Columns/Damaged_Column_01", "Columns/Damaged_Column_03",
                              "Columns/Damaged_Column_05", "Columns/Buttress_02" };
            string[] wide = { "Walls And Arches/Arch_Big_01", "Walls And Arches/Arch_Tall_01", "Walls And Arches/Damaged_Arch_Alley_02",
                              "Walls And Arches/Damaged_Arch_Alley_04", "Walls And Arches/Damaged_Wall_Left_01", "Base/Base_Ruined_01",
                              "Base/Base_Ruined_03", "Base/Base_Arch_Big_01", "Base/Base_Bridge_01", "Walls And Arches/Wall_Left_02_Damaged" };
            var parent = new GameObject("Floating Ruins").transform;
            parent.SetParent(root, false);
            Vector2 centre = Level.center;
            int placed = 0;
            for (int i = 0; i < 34; i++)
            {
                // a ring around the level, 6-40 m away from its edge
                float ang = i / 34f * Mathf.PI * 2f + R(-0.08f, 0.08f);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float edge = Mathf.Min(Level.width * 0.5f / Mathf.Max(0.01f, Mathf.Abs(dir.x)), Level.height * 0.5f / Mathf.Max(0.01f, Mathf.Abs(dir.y)));
                Vector2 p = centre + dir * (edge + R(10f, 42f)); // not too close: never in front of the fight
                bool isTall = rnd.NextDouble() < 0.45;
                string path = isTall ? tall[rnd.Next(tall.Length)] : wide[rnd.Next(wide.Length)];
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + path + ".prefab");
                if (prefab == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                float y = isTall ? R(-38f, -26f) : R(-24f, -5f); // everything stays below the floor
                go.transform.position = new Vector3(p.x, y, p.y);
                go.transform.rotation = Quaternion.Euler(R(-6f, 6f), R(0f, 360f), R(-8f, 8f)); // slightly broken / tilted
                float s = isTall ? R(1.6f, 2.6f) : R(1f, 1.8f);
                go.transform.localScale = Vector3.one * s;
                foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                placed++;
            }
            parent.name = $"Floating Ruins ({placed})";
        }

        // ---------- deeper layer ----------
        private static void BuildDeepRuins(Transform root)
        {
            var rnd = new System.Random(11);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var parent = new GameObject("Deep Ruins").transform;
            parent.SetParent(root, false);
            string[] big = { "Walls And Arches/Arch_Big_01", "Base/Base_Arch_Big_01", "Base/Base_Ruined_02", "Base/Base_Ruined_04",
                             "Base/Base_Bridge_01", "Walls And Arches/Arch_Tall_01", "Columns/Damaged_Column_02", "Columns/Damaged_Column_04" };
            string[] cols = { "Columns/Column_02", "Columns/Column_04", "Columns/Damaged_Column_01", "Columns/Buttress_03" };
            Vector2 c = Level.center;
            // far and deep: big shapes you only half see through the fog
            for (int i = 0; i < 26; i++)
            {
                float ang = R(0f, Mathf.PI * 2f);
                Vector2 p = c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * R(42f, 85f);
                Place(parent, big[rnd.Next(big.Length)], new Vector3(p.x, R(-85f, -38f), p.y),
                      Quaternion.Euler(R(-10f, 10f), R(0f, 360f), R(-12f, 12f)), R(2f, 4.5f));
            }
            // support pillars: tall columns stacked down into the dark under the level's edges
            for (float z = Level.yMin + 4f; z < Level.yMax; z += 14f)
                foreach (float x in new[] { Level.xMin + 1.5f, Level.xMax - 1.5f })
                {
                    string col = cols[rnd.Next(cols.Length)];
                    for (int k = 0; k < 4; k++)
                        Place(parent, col, new Vector3(x + R(-0.5f, 0.5f), -26f - k * 16f, z), Quaternion.Euler(0f, R(0f, 360f), 0f), 3.4f); // tops stay well under the floor
                }
        }

        private static void Place(Transform parent, string path, Vector3 pos, Quaternion rot, float scale)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + path + ".prefab");
            if (prefab == null) return;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = Vector3.one * scale;
            foreach (var col in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(col);
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ---------- depth: dark fog layers + red cracks at the bottom ----------
        private static void BuildDepthLayers(Transform root)
        {
            var parent = new GameObject("Depth Fog And Cracks").transform;
            parent.SetParent(root, false);
            Vector2 c = Level.center;

            // see-through dark sheets: everything below them looks deeper and hazier
            const string hazePath = "Assets/Art/Environment/Abyss/AbyssHaze.mat";
            var haze = AssetDatabase.LoadAssetAtPath<Material>(hazePath);
            if (haze == null) { haze = new Material(Shader.Find("Universal Render Pipeline/Unlit")); AssetDatabase.CreateAsset(haze, hazePath); }
            haze.shader = Shader.Find("Universal Render Pipeline/Unlit");
            haze.SetFloat("_Surface", 1f); haze.SetFloat("_Blend", 0f);
            haze.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            haze.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            haze.SetFloat("_ZWrite", 0f);
            haze.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            haze.SetOverrideTag("RenderType", "Transparent");
            haze.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 10;
            haze.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Environment/Abyss/AbyssGlow.png"));
            haze.SetColor("_BaseColor", new Color(FogColor.r * 0.6f, FogColor.g * 0.6f, FogColor.b * 0.6f, 0.75f));
            EditorUtility.SetDirty(haze);
            foreach (float y in new[] { -14f, -30f, -50f })
                Sheet(parent, "Dark Haze", haze, new Vector3(c.x, y, c.y), 260f);

            // glowing cracks at the bottom
            const string crackTexPath = "Assets/Art/Environment/Abyss/AbyssCracks.png";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(crackTexPath) == null)
            {
                var rnd = new System.Random(5);
                var tex = new Texture2D(512, 512, TextureFormat.RGBA32, false);
                var px = new Color[512 * 512];
                for (int n = 0; n < 40; n++)
                {
                    float x = rnd.Next(512), y = rnd.Next(512), a = (float)(rnd.NextDouble() * Mathf.PI * 2f);
                    int len = 30 + rnd.Next(90);
                    for (int i = 0; i < len; i++)
                    {
                        a += (float)(rnd.NextDouble() - 0.5f) * 0.7f;
                        x += Mathf.Cos(a) * 2f; y += Mathf.Sin(a) * 2f;
                        for (int dx = -3; dx <= 3; dx++)
                            for (int dy = -3; dy <= 3; dy++)
                            {
                                int ix = ((int)x + dx + 512) % 512, iy = ((int)y + dy + 512) % 512;
                                float f = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy) / 3.5f);
                                var o = px[iy * 512 + ix]; o.a = Mathf.Max(o.a, f);
                                px[iy * 512 + ix] = new Color(1f, 1f, 1f, o.a);
                            }
                    }
                }
                tex.SetPixels(px); tex.Apply();
                System.IO.File.WriteAllBytes(crackTexPath, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(crackTexPath);
            }
            var glow = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Environment/Abyss/AbyssGlow.mat");
            const string crackMatPath = "Assets/Art/Environment/Abyss/AbyssCracks.mat";
            var cracks = AssetDatabase.LoadAssetAtPath<Material>(crackMatPath);
            if (cracks == null && glow != null) { cracks = new Material(glow); AssetDatabase.CreateAsset(cracks, crackMatPath); }
            if (cracks != null)
            {
                cracks.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(crackTexPath));
                cracks.SetTextureScale("_BaseMap", new Vector2(4f, 4f));
                cracks.SetColor("_BaseColor", new Color(1f, 0.25f, 0.08f, 1f));
                EditorUtility.SetDirty(cracks);
                Sheet(parent, "Glowing Cracks", cracks, new Vector3(c.x, -44f, c.y), 300f);
            }
        }

        private static void Sheet(Transform parent, string name, Material m, Vector3 pos, float size)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = name;
            q.transform.SetParent(parent, false);
            q.transform.position = pos;
            q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            q.transform.localScale = Vector3.one * size;
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        // ---------- chains ----------
        private static void BuildChains(Transform root)
        {
            var parent = new GameObject("Hanging Chains").transform;
            parent.SetParent(root, false);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetColor("_BaseColor", new Color(0.16f, 0.13f, 0.15f));
            mat.SetFloat("_Metallic", 0.8f);
            mat.SetFloat("_Smoothness", 0.45f);

            const string matPath = "Assets/Art/Environment/Abyss/AbyssChain.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (existing == null) { AssetDatabase.CreateAsset(mat, matPath); existing = mat; }
            Vector3[] spots =
            {
                new Vector3(Level.xMin - 9f, 0, Level.yMax - 6f), new Vector3(Level.xMax + 11f, 0, Level.yMax - 20f),
                new Vector3(Level.xMin - 14f, 0, Level.center.y - 8f), new Vector3(Level.xMax + 8f, 0, Level.center.y + 12f),
                new Vector3(Level.xMin - 7f, 0, Level.yMin + 10f), new Vector3(Level.xMax + 15f, 0, Level.yMin + 4f),
            };
            for (int c = 0; c < spots.Length; c++)
            {
                var chain = new GameObject("Chain").transform;
                chain.SetParent(parent, false);
                chain.position = spots[c] + Vector3.up * 26f;
                int links = 34 + (c * 7) % 14;
                for (int i = 0; i < links; i++)
                {
                    var link = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Object.DestroyImmediate(link.GetComponent<Collider>());
                    link.name = "Link";
                    link.transform.SetParent(chain, false);
                    link.transform.localPosition = new Vector3(0, -i * 0.62f, 0);
                    link.transform.localRotation = Quaternion.Euler(0, i % 2 == 0 ? 0 : 90, 0);
                    link.transform.localScale = new Vector3(0.32f, 0.72f, 0.07f);
                    var r = link.GetComponent<MeshRenderer>();
                    r.sharedMaterial = existing;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
        }

        // ---------- red glow from below ----------
        private static void BuildGlow(Transform root)
        {
            var parent = new GameObject("Red Glow From Below").transform;
            parent.SetParent(root, false);
            // a huge glowing floor far below, fading at its edges
            const string texPath = "Assets/Art/Environment/Abyss/AbyssGlow.png";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(texPath) == null)
            {
                var tex = new Texture2D(256, 256, TextureFormat.RGBA32, false);
                for (int y = 0; y < 256; y++)
                    for (int x = 0; x < 256; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(127.5f, 127.5f)) / 128f;
                        float a = Mathf.Clamp01(1f - d); a = a * a;
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                tex.Apply();
                System.IO.File.WriteAllBytes(texPath, tex.EncodeToPNG());
                AssetDatabase.ImportAsset(texPath);
            }
            const string glowMatPath = "Assets/Art/Environment/Abyss/AbyssGlow.mat";
            var glowMat = AssetDatabase.LoadAssetAtPath<Material>(glowMatPath);
            if (glowMat == null)
            {
                glowMat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(glowMat, glowMatPath);
            }
            glowMat.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            glowMat.SetFloat("_Surface", 1f);   // transparent
            glowMat.SetFloat("_Blend", 2f);     // additive: only adds light, never a solid sheet
            glowMat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            glowMat.SetColor("_BaseColor", new Color(AbyssRed.r, AbyssRed.g, AbyssRed.b, 0.9f));
            glowMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            glowMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            glowMat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            glowMat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            glowMat.SetFloat("_ZWrite", 0f);
            glowMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glowMat.SetOverrideTag("RenderType", "Transparent");
            glowMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(glowMat);

            const string deepMatPath = "Assets/Art/Environment/Abyss/AbyssDeep.mat";
            var deepMat = AssetDatabase.LoadAssetAtPath<Material>(deepMatPath);
            if (deepMat == null)
            {
                deepMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(deepMat, deepMatPath);
            }
            deepMat.SetColor("_BaseColor", new Color(0.32f, 0.04f, 0.05f)); // dark red, the fog turns it purple far away
            EditorUtility.SetDirty(deepMat);

            void Glow(Vector3 pos, float size)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.name = "Glow";
                q.transform.SetParent(parent, false);
                q.transform.position = pos;
                q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                q.transform.localScale = Vector3.one * size;
                var r = q.GetComponent<MeshRenderer>();
                r.sharedMaterial = glowMat;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            void Light(Vector3 pos, float range, float intensity)
            {
                var go = new GameObject("Red Light");
                go.transform.SetParent(parent, false);
                go.transform.position = pos;
                var l = go.AddComponent<Light>();
                l.type = LightType.Point;
                l.color = AbyssRed;
                l.range = range;
                l.intensity = intensity;
                l.shadows = LightShadows.None;
            }
            Vector2 c = Level.center;
            var deep = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(deep.GetComponent<Collider>());
            deep.name = "Deep Red Floor";
            deep.transform.SetParent(parent, false);
            deep.transform.position = new Vector3(c.x, -45f, c.y);
            deep.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            deep.transform.localScale = Vector3.one * 500f;
            deep.GetComponent<MeshRenderer>().sharedMaterial = deepMat;
            deep.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // under the pits: a bright red glow you see through the holes
            foreach (var p in Pits)
            {
                Glow(new Vector3(p.x, -4f, p.y), 12f);
                Light(new Vector3(p.x, -3f, p.y), 12f, 6f);
            }
            // along the outside edges, lighting the walls from below
            for (float z = Level.yMin + 6f; z < Level.yMax; z += 18f)
            {
                Light(new Vector3(Level.xMin - 4f, -6f, z), 20f, 4f);
                Light(new Vector3(Level.xMax + 4f, -6f, z), 20f, 4f);
            }
        }

        // ---------- embers ----------
        private static void BuildEmbers(Transform root)
        {
            var go = new GameObject("Drifting Embers");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(Level.center.x, -12f, Level.center.y);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 18f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.45f, 0.15f), new Color(1f, 0.15f, 0.1f));
            main.gravityModifier = -0.03f;
            main.maxParticles = 700;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.rateOverTime = 45f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(Level.width + 70f, 4f, Level.height + 70f);
            var vel = ps.velocityOverLifetime; vel.enabled = true;
            vel.y = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
            vel.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            var noise = ps.noise; noise.enabled = true; noise.strength = 0.5f; noise.frequency = 0.25f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0.8f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            var m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f); // additive
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            const string p = "Assets/Art/Environment/Abyss/AbyssEmber.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (existing == null) { AssetDatabase.CreateAsset(m, p); existing = m; }
            existing.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Environment/Abyss/AbyssGlow.png")); // round embers
            EditorUtility.SetDirty(existing);
            r.sharedMaterial = existing;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        [MenuItem("Hollow Tower/Floor 3: Only Add Pit Walls")]
        public static void OnlyPitWalls()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != "Floor3") { Debug.LogWarning("[Hollow Tower] Open Floor3 first."); return; }
            var abyss = GameObject.Find("Abyss (outside the map)");
            if (abyss == null) { Debug.LogWarning("[Hollow Tower] Run Floor 3: Monsters, Fog And Abyss first."); return; }
            foreach (Transform t in abyss.transform)
                if (t.name.StartsWith("Pit Walls")) { Undo.DestroyObjectImmediate(t.gameObject); break; }
            BuildPitWalls(abyss.transform);
            var walls = abyss.transform.Find("Pit Walls (invisible)");
            if (walls != null) Undo.RegisterCreatedObjectUndo(walls.gameObject, "Pit walls");
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Hollow Tower] Invisible walls added around both pits (nothing else changed). Press Ctrl+S to keep it.");
        }

        // ---------- invisible walls around the pits ----------
        private static void BuildPitWalls(Transform root)
        {
            var parent = new GameObject("Pit Walls (invisible)").transform;
            parent.SetParent(root, false);
            float floorY = OnFloor(Level.center, 0f).y;
            const float h = 3f, t = 0.5f;
            foreach (var r in PitRects)
            {
                void Wall(Vector3 centre, Vector3 size)
                {
                    var w = new GameObject("Pit Wall");
                    w.transform.SetParent(parent, false);
                    w.transform.position = centre;
                    w.AddComponent<BoxCollider>().size = size;
                    w.AddComponent<PlayerOnlyWall>();
                }
                float y = floorY + h * 0.5f;
                Wall(new Vector3(r.center.x, y, r.yMin), new Vector3(r.width + t, h, t));
                Wall(new Vector3(r.center.x, y, r.yMax), new Vector3(r.width + t, h, t));
                Wall(new Vector3(r.xMin, y, r.center.y), new Vector3(t, h, r.height + t));
                Wall(new Vector3(r.xMax, y, r.center.y), new Vector3(t, h, r.height + t));
            }
        }

        // ---------- drifting mist ----------
        private static void BuildMist(Transform root)
        {
            const string matPath = "Assets/Art/Environment/Abyss/AbyssMist.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(m, matPath); }
            m.shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); // normal see-through blending, like real fog
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Environment/Abyss/AbyssGlow.png"));
            m.SetColor("_BaseColor", Color.white);
            EditorUtility.SetDirty(m);

            float floorY = OnFloor(Level.center, 0f).y;
            // thin clouds drifting across the floor
            Mist(root, "Low Mist (floor)", m, new Vector3(Level.center.x, floorY + 0.4f, Level.center.y),
                 new Vector3(Level.width + 6f, 0.6f, Level.height + 6f), 3.5f, 8f, 0.10f, 7f, new Color(0.55f, 0.42f, 0.7f));
            // thick banks below the edges and between the ruins
            foreach (var (off, size) in new[] {
                (new Vector3(-Level.width * 0.5f - 10f, 0, 0), new Vector3(16f, 6f, Level.height + 30f)),
                (new Vector3(Level.width * 0.5f + 10f, 0, 0), new Vector3(16f, 6f, Level.height + 30f)),
                (new Vector3(0, 0, Level.height * 0.5f + 10f), new Vector3(Level.width + 30f, 6f, 16f)),
                (new Vector3(0, 0, -Level.height * 0.5f - 10f), new Vector3(Level.width + 30f, 6f, 16f)) })
            {
                Mist(root, "Abyss Fog Bank", m, new Vector3(Level.center.x, floorY - 7f, Level.center.y) + off,
                     size, 9f, 20f, 0.32f, 10f, new Color(0.42f, 0.24f, 0.52f));
            }
            // clouds filling the open pits, and wisps drifting up out of them
            for (int i = 0; i < Pits.Length; i++)
            {
                var pit = Pits[i]; var sz = PitSizes[i];
                var c = new Vector3(pit.x, floorY, pit.y);
                var pc1 = Mist(root, "Pit Clouds", m, c + Vector3.down * 3.5f, new Vector3(sz.x - 1f, 3f, sz.y - 1f),
                     3f, 6f, 0.55f, 9f, new Color(0.62f, 0.28f, 0.52f));
                var pc2 = Mist(root, "Pit Clouds (red, deep)", m, c + Vector3.down * 7f, new Vector3(sz.x - 1f, 3f, sz.y - 1f),
                     4f, 7f, 0.6f, 7f, new Color(0.75f, 0.18f, 0.22f));
                foreach (var pc in new[] { pc1, pc2 })
                {
                    var v = pc.velocityOverLifetime; // stay inside the hole: almost no wind
                    v.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
                    v.z = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
                    var mm = pc.main; mm.startLifetime = new ParticleSystem.MinMaxCurve(8f, 12f);
                }
                var wisps = Mist(root, "Pit Wisps", m, c + Vector3.down * 1.5f, new Vector3(sz.x - 2f, 1f, sz.y - 2f),
                     1.5f, 3.5f, 0.22f, 5f, new Color(0.7f, 0.45f, 0.75f));
                var vel = wisps.velocityOverLifetime;
                vel.y = new ParticleSystem.MinMaxCurve(0.25f, 0.6f); // rise out of the hole
                vel.x = new ParticleSystem.MinMaxCurve(-0.05f, 0.05f);
                var main = wisps.main; main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
                wisps.GetComponent<ParticleSystemRenderer>().renderMode = ParticleSystemRenderMode.Billboard;
            }
            Mist(root, "Deep Fog", m, new Vector3(Level.center.x, floorY - 22f, Level.center.y),
                 new Vector3(Level.width + 90f, 10f, Level.height + 90f), 14f, 30f, 0.35f, 14f, new Color(0.3f, 0.14f, 0.36f));
        }

        private static ParticleSystem Mist(Transform root, string name, Material m, Vector3 pos, Vector3 box, float minSize, float maxSize,
                                 float alpha, float rate, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(14f, 24f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(color.r, color.g, color.b, alpha);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 300;
            var em = ps.emission; em.rateOverTime = rate;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = box;
            var vel = ps.velocityOverLifetime; vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0.15f, 0.45f); // a slow wind
            vel.y = new ParticleSystem.MinMaxCurve(-0.02f, 0.05f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var sz = ps.sizeOverLifetime; sz.enabled = true;
            sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.7f, 1f, 1.2f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.renderMode = ParticleSystemRenderMode.HorizontalBillboard; // lies flat, like ground fog seen from above
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.sortingFudge = 10f;
            return ps;
        }

        private static Vector3 OnFloor(Vector2 xz, float lift)
        {
            var from = new Vector3(xz.x, 30f, xz.y);
            float y = 1.13f;
            if (Physics.Raycast(from, Vector3.down, out var hit, 60f, ~(1 << 2), QueryTriggerInteraction.Ignore)) y = hit.point.y;
            return new Vector3(xz.x, y + lift, xz.y);
        }

        private static Object RenderSettingsObject()
        {
            var getter = typeof(RenderSettings).GetMethod("GetRenderSettings", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            return getter != null ? (Object)getter.Invoke(null, null) : null;
        }
    }
}
