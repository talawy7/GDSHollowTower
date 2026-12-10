// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 11 Dec (Tala: "add light torches around, and make this floor green and pink"):
// Hollow Tower > Floor 4: Torches And Green-Pink Look (Open Scene)
//   1. Torches: the Fire Pillar (80% size) as standing torches along the edges of the floor Tala built
//      (her floor pieces anywhere in the scene, not the template's BaseFloor), about every 7 m, a little in from the edge, away from enemy spawn points
//      and the exit. Flames alternate light green and pink (BrazierFire custom colours).
//      They go under "Torches (Claude)"; running it again replaces only that group.
//   2. Look: soft dark-green fog and camera background, gentle green ambient light, pale pink sun.
// Models and materials are not changed. Ctrl+Z undoes it. The scene is not saved.
// 11 Dec: Hollow Tower > Floor 4: Abyss And Fog (Open Scene) (Tala: "and fog out, the abyss fog")
//   The Floor 3 / Boss abyss (FloorAtmosphere.BuildAbyssAround) around Tala's Floor 4, at her floor's height, with
//   green fog. Then it is coloured green and pink: lights and particles alternate green / pink, its materials
//   become green copies (Art/Environment/Abyss/Floor4, Floor 3's originals stay), and a green copy of the abyss
//   painting is the background. The old blue template floor under "Level (design here)" is hidden (still solid).
// 11 Dec: Hollow Tower > Floor 4: Pink And Green Fog Layers (Open Scene) (Tala: "pink fog too, green fog down, pink fog up")
//   Soft cloud particles in group "Fog Layers (Claude)": thick green fog low (under the floor and in the abyss),
//   pink haze high (2-9 m above the floor, only outside the floor edges so it never hides the fight).
//   Running it again replaces only that group. Uses the abyss mist material. Ctrl+Z undoes it.
//   Same day (Tala: "the pink fog is so up, make it lower"): pink haze now from floor level to about 2.5 m.
//   Then ("make it more lower"): pink haze now just below the floor edge (0.5 - 2.5 m under it), above the green.
// 11 Dec: Hollow Tower > Floor 4: Enemy Spawns On Floor (Open Scene) (Tala: "add the monsters there")
//   Moves the scene's EnemySpawnPoints onto Tala's floor (and adds some up to 8): open spots well inside her floor
//   pieces, spread apart, at least 9 m from the player start and away from torches. The waves (skeletons,
//   Floor4.asset) then appear on her level. Floor pieces are not touched. Ctrl+Z undoes it.
// 11 Dec: Hollow Tower > Floor 4: More Particles (Open Scene) (Tala: "add more particle effects")
//   Group "Particles (Claude)": green and pink fireflies drifting over the floor, sparks rising out of the abyss
//   along the floor edges, and soft pink motes falling from above. Glow material: Abyss/Floor4/Floor4Sparkle.mat.
//   Same day (Tala: "the particles look cheap and low poly"): rebuilt with the Hovl Studio AAA materials
//   (Point19, Spark5, Star2, Smoke24; used, not changed): twinkling fireflies that light the floor around them,
//   stretched sparks streaking up from the abyss, turning star glints falling, soft green/pink wisps.
//   Then (Tala: "star effects in the sky, no, they look childish"): the falling star glints are removed.
// 11 Dec: Hollow Tower > Debug > Floor 4: List Things Under The Floor: logs every visible object just under the
//   floor level (to find the grey boxes Tala saw in the figure-8 holes). Changes nothing.
// 11 Dec: Hollow Tower > Floor 4: Hide Collider Boxes (Open Scene) (Tala: "make the gray box not visible")
//   The grey boxes were the "..._Collider" helper meshes of the Floor_Rounded pieces, drawn with a renderer.
//   Only their Mesh Renderer is turned off; the colliders stay, so walking and falling work the same.
//   Found with the Debug list: the grey boxes in the holes are the grey "Lit" cubes under "FloorBase", so those
//   are hidden the same way (renderer off, still solid).
// 11 Dec: Hollow Tower > Floor 4: Torches Use Floor Texture (Open Scene) (Tala: "make the texture of torches same of ground")
//   The stone parts of the torches in "Torches (Claude)" get the material most used by Tala's floor tiles.
//   Only these scene copies change (prefab overrides); the FirePillar prefab and other floors keep theirs.
//   Glowing parts (emission on, transparent or particle materials) and the flames are left alone.
//   Same day (Tala: "do them how you did in the boss level"): the floor atlas did not fit the pillar, so now it
//   works like Boss: Dark Blue Look: torch materials are reset, then only "PillarStone" becomes the ground stone
//   (StarCircle/CircleFloor); copper and fire stay.

using System.Collections.Generic;
using System.IO;
using HollowTower.Run;
using HollowTower.Environment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class Floor4Mood
    {
        private const string PillarPath = "Assets/Prefabs/Made Models/FirePillar.prefab";
        private const string GroupName = "Torches (Claude)";
        private const float Spacing = 7f, Inset = 0.9f, Scale = 0.8f, Step = 1f;

        private static readonly Color Green = new Color(0.45f, 1f, 0.55f), GreenTip = new Color(0.08f, 0.55f, 0.25f);
        private static readonly Color Pink = new Color(1f, 0.5f, 0.85f), PinkTip = new Color(0.75f, 0.12f, 0.55f);
        private static readonly Color Fog = new Color(0.04f, 0.1f, 0.07f);
        private static readonly Color Ambient = new Color(0.3f, 0.42f, 0.34f);
        private static readonly Color Sun = new Color(1f, 0.78f, 0.9f);

        [MenuItem("Hollow Tower/Floor 4: Torches And Green-Pink Look (Open Scene)")]
        public static void Run()
        {
            var report = new List<string>();
            Mood(report);
            int n = Torches(report);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log("[Hollow Tower] Floor 4 look: " + string.Join(", ", report) + $". {n} torches under \"{GroupName}\". Ctrl+Z undoes it; save with Ctrl+S if you like it.");
        }

        private static void Mood(List<string> report)
        {
            var getter = typeof(RenderSettings).GetMethod("GetRenderSettings", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            var rs = getter != null ? getter.Invoke(null, null) as Object : null;
            if (rs != null) Undo.RecordObject(rs, "Floor 4 look");
            RenderSettings.fog = true;
            RenderSettings.fogColor = Fog;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Ambient;
            var cam = Camera.main;
            if (cam != null) { Undo.RecordObject(cam, "Floor 4 look"); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Fog * 0.8f; }
            foreach (var l in Object.FindObjectsByType<Light>())
                if (l.type == LightType.Directional) { Undo.RecordObject(l, "Floor 4 look"); l.color = Sun; }
            report.Add("green fog and ambient, pink sun");
        }

        private const string AbyssDir = "Assets/Art/Environment/Abyss/Floor4";
        private static readonly Color AbyssFog = new Color(0.05f, 0.13f, 0.08f);
        private const float GreenHue = 0.37f, PinkHue = 0.9f;

        [MenuItem("Hollow Tower/Floor 4: Abyss And Fog (Open Scene)")]
        public static void AbyssAndFog()
        {
            if (!FloorArea(out Bounds area, out float floorY)) { Debug.LogWarning("[Hollow Tower] Floor 4: no floor pieces with colliders found."); return; }
            Undo.SetCurrentGroupName("Floor 4 abyss and fog");
            int group = Undo.GetCurrentGroup();
            int hidden = FloorAtmosphere.BuildAbyssAround(area, floorY, AbyssFog, Ambient, out GameObject abyss);
            int mats = 0;
            if (abyss != null) mats = GreenPink(abyss);
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
            Debug.Log($"[Hollow Tower] Floor 4: green fog and a green-pink abyss around the level ({area.size.x:0} x {area.size.z:0} m, floor at {floorY:0.0} m), {mats} abyss materials coloured, old template floor hidden ({hidden} pieces). Ctrl+Z undoes it; Ctrl+S keeps it.");
        }

        private const string FogGroup = "Fog Layers (Claude)";

        [MenuItem("Hollow Tower/Floor 4: Pink And Green Fog Layers (Open Scene)")]
        public static void FogLayers()
        {
            if (!FloorArea(out Bounds area, out float floorY)) { Debug.LogWarning("[Hollow Tower] Floor 4: no floor pieces with colliders found."); return; }
            var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Environment/Abyss/AbyssMist.mat");
            if (m == null) { Debug.LogWarning("[Hollow Tower] Floor 4: run 'Floor 4: Abyss And Fog' first (the mist material is missing)."); return; }
            Undo.SetCurrentGroupName("Floor 4 fog layers");
            int group = Undo.GetCurrentGroup();
            var old = GameObject.Find(FogGroup);
            if (old != null) Undo.DestroyObjectImmediate(old);
            var root = new GameObject(FogGroup);
            Undo.RegisterCreatedObjectUndo(root, "Fog layers");

            Vector3 c = new Vector3(area.center.x, floorY, area.center.z);
            float w = area.size.x, d = area.size.z;
            var green = new Color(0.25f, 0.8f, 0.42f);
            var deepGreen = new Color(0.1f, 0.5f, 0.25f);
            var pink = new Color(1f, 0.5f, 0.85f);
            int n = 0;

            // green, low: a layer just under the floor and a thick one deeper in the abyss
            FogLayer(root.transform, "Green Fog (low)", m, c + Vector3.down * 3f, new Vector3(w + 40f, 2.5f, d + 40f), 10f, 22f, 0.42f, 18f, green, true); n++;
            FogLayer(root.transform, "Green Fog (deep)", m, c + Vector3.down * 10f, new Vector3(w + 80f, 5f, d + 80f), 16f, 32f, 0.5f, 16f, deepGreen, true); n++;

            // pink, high: haze hanging around the outside of the floor
            const float gap = 4f, band = 14f;
            foreach (var (off, size) in new[] {
                (new Vector3(-w * 0.5f - gap - band * 0.5f, 0, 0), new Vector3(band, 7f, d + 2f * (gap + band))),
                (new Vector3( w * 0.5f + gap + band * 0.5f, 0, 0), new Vector3(band, 7f, d + 2f * (gap + band))),
                (new Vector3(0, 0, -d * 0.5f - gap - band * 0.5f), new Vector3(w, 7f, band)),
                (new Vector3(0, 0,  d * 0.5f + gap + band * 0.5f), new Vector3(w, 7f, band)) })
            {
                FogLayer(root.transform, "Pink Fog (high)", m, c + Vector3.down * 1.5f + off, new Vector3(size.x, 2f, size.z), 5f, 11f, 0.28f, 8f, pink, false); n++;
            }

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log($"[Hollow Tower] Floor 4: {n} fog layers added (green low, pink high) under '{FogGroup}'. Ctrl+Z undoes it; Ctrl+S keeps it.");
        }

        private static void FogLayer(Transform root, string name, Material m, Vector3 pos, Vector3 box,
                                     float minSize, float maxSize, float alpha, float rate, Color color, bool flat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(14f, 24f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(color.r, color.g, color.b, alpha);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            var em = ps.emission; em.rateOverTime = rate;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = box;
            var vel = ps.velocityOverLifetime; vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.03f, 0.05f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.06f, 0.06f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.renderMode = flat ? ParticleSystemRenderMode.HorizontalBillboard : ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortingFudge = 10f;
        }

        [MenuItem("Hollow Tower/Floor 4: Torches Use Floor Texture (Open Scene)")]
        public static void TorchesFloorTexture()
        {
            var ground = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Environment/StarCircle/CircleFloor.mat");
            var torches = GameObject.Find(GroupName);
            if (ground == null || torches == null) { Debug.LogWarning("[Hollow Tower] Floor 4: CircleFloor material or 'Torches (Claude)' group not found."); return; }

            Undo.SetCurrentGroupName("Floor 4 torches ground stone");
            int group = Undo.GetCurrentGroup(), changed = 0;
            foreach (var r in torches.GetComponentsInChildren<Renderer>(true))
            {
                // undo the first try (whole torch in the floor atlas): back to the Fire Pillar's own materials
                if (PrefabUtility.IsPartOfPrefabInstance(r))
                {
                    var so = new SerializedObject(r);
                    var prop = so.FindProperty("m_Materials");
                    if (prop != null && prop.prefabOverride) PrefabUtility.RevertPropertyOverride(prop, InteractionMode.UserAction);
                }
                // then like the Boss level: only the stone becomes ground stone, copper and fire stay
                var mats = r.sharedMaterials; bool any = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] != null && mats[i].name == "PillarStone") { mats[i] = ground; any = true; }
                if (!any) continue;
                Undo.RecordObject(r, "Pillar stone");
                r.sharedMaterials = mats;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                changed++;
            }
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log($"[Hollow Tower] Floor 4: {changed} torches now use the ground stone (CircleFloor), like the Boss level; copper and fire unchanged. The FirePillar prefab is unchanged. Ctrl+Z undoes it.");
        }

        [MenuItem("Hollow Tower/Floor 4: Enemy Spawns On Floor (Open Scene)")]
        public static void SpawnsOnFloor()
        {
            var floorCols = new HashSet<Collider>();
            Bounds area = default; bool any = false;
            foreach (var c in Object.FindObjectsByType<Collider>())
            {
                if (c.isTrigger || !IsFloor(c.transform)) continue;
                floorCols.Add(c);
                if (!any) { area = c.bounds; any = true; } else area.Encapsulate(c.bounds);
            }
            if (!any) { Debug.LogWarning("[Hollow Tower] Floor 4: no floor pieces with colliders found."); return; }
            Physics.SyncTransforms();

            bool FloorAt(Vector3 xz, out float y)
            {
                y = 0f;
                var hits = Physics.RaycastAll(new Vector3(xz.x, area.max.y + 5f, xz.z), Vector3.down, area.size.y + 20f, ~0, QueryTriggerInteraction.Ignore);
                float best = float.NegativeInfinity; Collider top = null;
                foreach (var h in hits) if (h.point.y > best) { best = h.point.y; top = h.collider; }
                if (top == null || !floorCols.Contains(top)) return false; // something else (a column, a torch) stands here
                y = best; return true;
            }

            var player = GameObject.FindWithTag("Player");
            Vector3 start = player != null ? player.transform.position : area.center;
            var torches = new List<Vector3>();
            var tg = GameObject.Find(GroupName);
            if (tg != null) foreach (Transform t in tg.transform) torches.Add(t.position);

            // open spots: floor here and 2.5 m around at the same height
            var spots = new List<Vector3>();
            var around = new[] { new Vector3(2.5f, 0, 0), new Vector3(-2.5f, 0, 0), new Vector3(0, 0, 2.5f), new Vector3(0, 0, -2.5f),
                                 new Vector3(1.8f, 0, 1.8f), new Vector3(-1.8f, 0, 1.8f), new Vector3(1.8f, 0, -1.8f), new Vector3(-1.8f, 0, -1.8f) };
            for (float x = area.min.x + 1f; x <= area.max.x; x += 1.5f)
                for (float z = area.min.z + 1f; z <= area.max.z; z += 1.5f)
                {
                    var p = new Vector3(x, 0f, z);
                    if (!FloorAt(p, out float y)) continue;
                    bool open = true;
                    foreach (var d in around) if (!FloorAt(p + d, out float y2) || Mathf.Abs(y2 - y) > 0.3f) { open = false; break; }
                    if (!open) continue;
                    p.y = y;
                    if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(start.x, start.z)) < 9f) continue;
                    bool nearTorch = false;
                    foreach (var t in torches) if (Vector2.Distance(new Vector2(p.x, p.z), new Vector2(t.x, t.z)) < 2.5f) { nearTorch = true; break; }
                    if (!nearTorch) spots.Add(p);
                }
            if (spots.Count == 0) { Debug.LogWarning("[Hollow Tower] Floor 4: no open floor spots found for enemies."); return; }

            var points = new List<HollowTower.Run.EnemySpawnPoint>(Object.FindObjectsByType<HollowTower.Run.EnemySpawnPoint>());
            int want = Mathf.Max(points.Count, 8);
            // spread out: start with the spot farthest from the player, then always the spot farthest from those chosen
            var chosen = new List<Vector3>();
            Vector3 first = spots[0]; float far = -1f;
            foreach (var p in spots) { float d = Vector3.Distance(p, start); if (d > far) { far = d; first = p; } }
            chosen.Add(first);
            while (chosen.Count < want && chosen.Count < spots.Count)
            {
                Vector3 bestP = spots[0]; float bestD = -1f;
                foreach (var p in spots)
                {
                    float m = float.MaxValue;
                    foreach (var c in chosen) m = Mathf.Min(m, Vector3.Distance(p, c));
                    if (m > bestD) { bestD = m; bestP = p; }
                }
                if (bestD < 3f) break;
                chosen.Add(bestP);
            }

            Undo.SetCurrentGroupName("Floor 4 enemy spawns");
            int group = Undo.GetCurrentGroup();
            Transform parent = points.Count > 0 ? points[0].transform.parent : null;
            if (parent == null)
            {
                var g = new GameObject("Enemy Spawns (Claude)");
                Undo.RegisterCreatedObjectUndo(g, "Enemy spawns");
                parent = g.transform;
            }
            for (int i = 0; i < chosen.Count; i++)
            {
                HollowTower.Run.EnemySpawnPoint sp;
                if (i < points.Count) sp = points[i];
                else
                {
                    var go = new GameObject("EnemySpawn " + (i + 1));
                    Undo.RegisterCreatedObjectUndo(go, "Enemy spawn");
                    go.transform.SetParent(parent, false);
                    sp = go.AddComponent<HollowTower.Run.EnemySpawnPoint>();
                }
                Undo.RecordObject(sp.transform, "Move enemy spawn");
                sp.transform.position = chosen[i] + Vector3.up * 0.1f;
            }
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log($"[Hollow Tower] Floor 4: {chosen.Count} enemy spawn points now on your floor ({points.Count} moved, {Mathf.Max(0, chosen.Count - points.Count)} added). Ctrl+Z undoes it.");
        }

        private const string ParticleGroup = "Particles (Claude)";

        [MenuItem("Hollow Tower/Floor 4: More Particles (Open Scene)")]
        public static void MoreParticles()
        {
            if (!FloorArea(out Bounds area, out float floorY)) { Debug.LogWarning("[Hollow Tower] Floor 4: no floor pieces with colliders found."); return; }
            var point = Hovl("Point19bcg"); var spark = Hovl("Spark5bcg"); var smoke = Hovl("Smoke24bcg");
            if (point == null || spark == null || smoke == null)
            { Debug.LogWarning("[Hollow Tower] Floor 4: Hovl Studio materials not found (Assets/Hovl Studio/AAA Projectiles Vol 1/Materials)."); return; }

            Undo.SetCurrentGroupName("Floor 4 particles");
            int group = Undo.GetCurrentGroup();
            var old = GameObject.Find(ParticleGroup);
            if (old != null) Undo.DestroyObjectImmediate(old);
            var root = new GameObject(ParticleGroup);
            Undo.RegisterCreatedObjectUndo(root, "Particles");

            var c = new Vector3(area.center.x, floorY, area.center.z);
            float w = area.size.x, d = area.size.z;
            var green = new Color(0.35f, 1f, 0.5f);
            var pink = new Color(1f, 0.38f, 0.82f);
            int n = 0;

            // 1. fireflies: Hovl glow points that twinkle and wander; some light up the floor around them
            foreach (var col in new[] { green, pink })
            {
                var ps = Fx(root.transform, col == green ? "Fireflies (green)" : "Fireflies (pink)", point,
                            c + Vector3.up * 1.6f, new Vector3(w, 2.4f, d), col, 0.18f, 0.34f, 7f, 12f, 6f, 120);
                var noise = ps.noise; noise.enabled = true; noise.strength = 0.7f; noise.frequency = 0.3f; noise.scrollSpeed = 0.15f; noise.quality = ParticleSystemNoiseQuality.High;
                var size = ps.sizeOverLifetime; size.enabled = true; // twinkle
                size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                    new Keyframe(0f, 0f), new Keyframe(0.15f, 1f), new Keyframe(0.35f, 0.55f), new Keyframe(0.55f, 1.1f),
                    new Keyframe(0.75f, 0.6f), new Keyframe(0.9f, 1f), new Keyframe(1f, 0f)));
                var lights = ps.lights; lights.enabled = true; lights.ratio = 0.12f; lights.maxLights = 8;
                lights.light = FireflyLight(root.transform, col); lights.useParticleColor = true;
                lights.rangeMultiplier = 1f; lights.intensityMultiplier = 1f; lights.sizeAffectsRange = false;
                n++;
            }

            // 2. sparks streaking up out of the abyss along the four edges (stretched Hovl sparks)
            const float edge = 3f;
            int side = 0;
            foreach (var (off, box) in new[] {
                (new Vector3(-w * 0.5f - edge, 0, 0), new Vector3(4f, 1f, d + 8f)),
                (new Vector3( w * 0.5f + edge, 0, 0), new Vector3(4f, 1f, d + 8f)),
                (new Vector3(0, 0, -d * 0.5f - edge), new Vector3(w + 8f, 1f, 4f)),
                (new Vector3(0, 0,  d * 0.5f + edge), new Vector3(w + 8f, 1f, 4f)) })
            {
                var ps = Fx(root.transform, "Rising Sparks", spark, c + Vector3.down * 5f + off, box,
                            side++ % 2 == 0 ? green : pink, 0.12f, 0.25f, 3.5f, 6f, 9f, 120);
                var vel = ps.velocityOverLifetime; vel.enabled = true;
                vel.x = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
                vel.y = new ParticleSystem.MinMaxCurve(1.6f, 3.2f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.2f, 0.2f);
                var noise = ps.noise; noise.enabled = true; noise.strength = 0.5f; noise.frequency = 0.6f;
                var r = ps.GetComponent<ParticleSystemRenderer>();
                r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.12f; r.lengthScale = 2.5f;
                n++;
            }

            // 4. soft wisps curling up out of the abyss, green and pink
            side = 0;
            foreach (var (off, box) in new[] {
                (new Vector3(-w * 0.5f - edge, 0, 0), new Vector3(3f, 1f, d)),
                (new Vector3( w * 0.5f + edge, 0, 0), new Vector3(3f, 1f, d)),
                (new Vector3(0, 0, -d * 0.5f - edge), new Vector3(w, 1f, 3f)),
                (new Vector3(0, 0,  d * 0.5f + edge), new Vector3(w, 1f, 3f)) })
            {
                var col = side++ % 2 == 0 ? green : pink;
                var ps = Fx(root.transform, "Abyss Wisps", smoke, c + Vector3.down * 3f + off, box,
                            new Color(col.r, col.g, col.b, 0.35f), 2.5f, 4.5f, 5f, 8f, 2.5f, 40);
                var vel = ps.velocityOverLifetime; vel.enabled = true;
                vel.x = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
                vel.y = new ParticleSystem.MinMaxCurve(0.4f, 0.8f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
                var main = ps.main; main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
                var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
                var size = ps.sizeOverLifetime; size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.4f));
                n++;
            }

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log($"[Hollow Tower] Floor 4: {n} Hovl particle effects added under '{ParticleGroup}' (fireflies with light, rising sparks, abyss wisps). Ctrl+Z undoes it.");
        }

        private static Material Hovl(string name)
        {
            foreach (var guid in AssetDatabase.FindAssets(name + " t:Material", new[] { "Assets/Hovl Studio" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<Material>(path);
            }
            return null;
        }

        private static Light FireflyLight(Transform root, Color col)
        {
            var go = new GameObject("Firefly Light (template)");
            go.transform.SetParent(root, false);
            go.transform.position = new Vector3(0f, -500f, 0f); // only the template for the particle lights: parked far below, lights nothing
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.range = 3.5f; l.intensity = 2.2f; l.color = col;
            l.shadows = LightShadows.None;
            return l;
        }

        private static ParticleSystem Fx(Transform root, string name, Material m, Vector3 pos, Vector3 box, Color color,
                                         float minSize, float maxSize, float minLife, float maxLife, float rate, int max)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true; main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(minLife, maxLife);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.1f);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, 0.35f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            var em = ps.emission; em.rateOverTime = rate;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = box;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.renderMode = ParticleSystemRenderMode.Billboard;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return ps;
        }

        [MenuItem("Hollow Tower/Debug/Floor 4: List Things Under The Floor")]
        public static void ListUnderFloor()
        {
            if (!FloorArea(out Bounds area, out float floorY)) { Debug.LogWarning("[Hollow Tower] Floor 4: no floor pieces found."); return; }
            var lines = new List<string>();
            foreach (var r in Object.FindObjectsByType<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer) continue;
                var b = r.bounds;
                if (b.max.y > floorY + 0.2f || b.max.y < floorY - 4f) continue;           // top just under the floor
                if (b.max.x < area.min.x || b.min.x > area.max.x || b.max.z < area.min.z || b.min.z > area.max.z) continue;
                string mat = r.sharedMaterial != null ? r.sharedMaterial.name : "none";
                if (r.gameObject.hideFlags != HideFlags.None) mat += "  [hidden in Hierarchy: " + r.gameObject.hideFlags + "]";
                lines.Add($"{HierPath(r.transform)}  | center {b.center.x:0.0},{b.center.z:0.0}  | top {b.max.y:0.00}  size {b.size.x:0.0}x{b.size.y:0.0}x{b.size.z:0.0}  | {mat}");
            }
            Directory.CreateDirectory("Logs");
            File.WriteAllLines("Logs/Floor4UnderFloor.txt", lines);
            Debug.Log($"[Hollow Tower] Floor 4: {lines.Count} visible things with their top just under the floor ({floorY:0.00}), full list in Logs/Floor4UnderFloor.txt:\n" + string.Join("\n", lines));
        }

        private static string HierPath(Transform t) => t.parent == null ? t.name : HierPath(t.parent) + "/" + t.name;

        [MenuItem("Hollow Tower/Floor 4: Hide Collider Boxes (Open Scene)")]
        public static void HideColliderBoxes()
        {
            Undo.SetCurrentGroupName("Hide collider boxes");
            int group = Undo.GetCurrentGroup(), n = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
            {
                bool underBase = r.transform.root.name == "FloorBase";   // Tala's grey base cubes under the floor
                if (!r.enabled || !(underBase || r.name.ToLowerInvariant().Contains("collider"))) continue;
                Undo.RecordObject(r, "Hide collider box");
                r.enabled = false;
                if (PrefabUtility.IsPartOfPrefabInstance(r)) PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                n++;
            }
            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log($"[Hollow Tower] Floor 4: {n} grey collider boxes hidden (renderer off, collider kept). Ctrl+Z undoes it.");
        }

        /// <summary>Tala's floor pieces: the area they cover and the usual floor height.</summary>
        private static bool FloorArea(out Bounds area, out float floorY)
        {
            area = default; floorY = 0f;
            var tops = new List<float>();
            bool any = false;
            foreach (var c in Object.FindObjectsByType<Collider>())
            {
                if (c.isTrigger || !IsFloor(c.transform)) continue;
                if (!any) { area = c.bounds; any = true; } else area.Encapsulate(c.bounds);
                tops.Add(c.bounds.max.y);
            }
            if (!any) return false;
            tops.Sort();
            floorY = tops[tops.Count / 2];
            return true;
        }

        private static int GreenPink(GameObject abyss)
        {
            if (!AssetDatabase.IsValidFolder(AbyssDir)) AssetDatabase.CreateFolder("Assets/Art/Environment/Abyss", "Floor4");
            var copies = new Dictionary<Material, Material>();
            Material ToGreen(Material m)
            {
                if (m == null || m.name.EndsWith("_Green")) return m;
                if (copies.TryGetValue(m, out var c)) return c;
                string path = $"{AbyssDir}/{m.name}_Green.mat";
                c = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (c == null) { c = new Material(m); AssetDatabase.CreateAsset(c, path); }
                else c.CopyPropertiesFromMaterial(m);
                foreach (var prop in new[] { "_BaseColor", "_Color", "_EmissionColor", "_TintColor" })
                    if (c.HasProperty(prop)) c.SetColor(prop, Hue(c.GetColor(prop), GreenHue));
                EditorUtility.SetDirty(c);
                copies[m] = c;
                return c;
            }
            foreach (var r in abyss.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++) { var g = ToGreen(mats[i]); if (g != mats[i]) { mats[i] = g; changed = true; } }
                if (changed) { Undo.RecordObject(r, "Green abyss"); r.sharedMaterials = mats; }
            }
            int k = 0;
            foreach (var l in abyss.GetComponentsInChildren<Light>(true))
            {
                Undo.RecordObject(l, "Green-pink light");
                l.color = k++ % 2 == 0 ? Green : Pink;
            }
            k = 0;
            foreach (var ps in abyss.GetComponentsInChildren<ParticleSystem>(true))
            {
                Undo.RecordObject(ps, "Green-pink particles");
                float hue = k++ % 3 == 2 ? PinkHue : GreenHue; // mostly green, some pink
                var main = ps.main;
                var sc = main.startColor;
                if (sc.mode == ParticleSystemGradientMode.TwoColors) main.startColor = new ParticleSystem.MinMaxGradient(Hue(sc.colorMin, hue), Hue(sc.colorMax, hue));
                else main.startColor = Hue(sc.color, hue);
                EditorUtility.SetDirty(ps);
            }
            var backdrop = abyss.GetComponent<AbyssBackdrop>();
            if (backdrop != null && backdrop.picture != null)
            {
                var pic = GreenPainting(backdrop.picture);
                if (pic != null) { Undo.RecordObject(backdrop, "Green painting"); backdrop.picture = pic; backdrop.tint = Color.white; }
            }
            return copies.Count;
        }

        /// <summary>Same brightness and alpha, new hue.</summary>
        private static Color Hue(Color c, float hue)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            var o = Color.HSVToRGB(hue + (h - 0.5f) * 0.03f, Mathf.Max(s, 0.35f), v, true);
            o.a = c.a;
            return o;
        }

        /// <summary>A green copy of the abyss painting (the bright parts turn pink). The original stays for Floor 3.</summary>
        private static Texture2D GreenPainting(Texture2D src)
        {
            string srcPath = AssetDatabase.GetAssetPath(src);
            if (string.IsNullOrEmpty(srcPath)) return src;
            string outPath = AbyssDir + "/AbyssBackdrop_Green.png";
            if (!File.Exists(outPath))
            {
                var tex = new Texture2D(2, 2);
                tex.LoadImage(File.ReadAllBytes(srcPath));
                var px = tex.GetPixels32();
                for (int i = 0; i < px.Length; i++)
                {
                    Color c = px[i];
                    Color.RGBToHSV(c, out float h, out float s, out float v);
                    float nh = v > 0.6f ? PinkHue : GreenHue + Mathf.Sin(h * Mathf.PI * 2f) * 0.03f;
                    Color o = Color.HSVToRGB(nh, s * 0.85f, v * 0.85f);
                    o.a = c.a;
                    px[i] = o;
                }
                tex.SetPixels32(px);
                File.WriteAllBytes(outPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(outPath);
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        private static int Torches(List<string> report)
        {
            var pillar = AssetDatabase.LoadAssetAtPath<GameObject>(PillarPath);
            if (pillar == null) { report.Add("no torches (FirePillar prefab missing, run Make Fire Pillar)"); return 0; }

            var old = GameObject.Find(GroupName);
            if (old != null) Undo.DestroyObjectImmediate(old);

            // Floor pieces of Tala's level, and the area they cover.
            var floorCols = new HashSet<Collider>();
            Bounds area = default; bool any = false;
            foreach (var c in Object.FindObjectsByType<Collider>())
            {
                if (c.isTrigger || !IsFloor(c.transform)) continue;
                floorCols.Add(c);
                if (!any) { area = c.bounds; any = true; } else area.Encapsulate(c.bounds);
            }
            if (!any) { report.Add("no torches (the floor pieces have no colliders)"); return 0; }
            Physics.SyncTransforms();

            bool FloorAt(Vector3 xz, out float y)
            {
                y = 0f;
                var hits = Physics.RaycastAll(new Vector3(xz.x, area.max.y + 5f, xz.z), Vector3.down, area.size.y + 20f, ~0, QueryTriggerInteraction.Ignore);
                float best = float.NegativeInfinity;
                foreach (var h in hits)
                    if (floorCols.Contains(h.collider) && h.normal.y > 0.7f && h.point.y > best) best = h.point.y;
                if (float.IsNegativeInfinity(best)) return false;
                y = best; return true;
            }

            // Edge cells: floor here, but no floor (at about the same height) on some side.
            var avoid = new List<Vector3>();
            foreach (var sp in Object.FindObjectsByType<HollowTower.Run.EnemySpawnPoint>()) avoid.Add(sp.transform.position);
            foreach (var ex in Object.FindObjectsByType<HollowTower.Run.LevelExit>()) avoid.Add(ex.transform.position);
            var dirs = new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
            var candidates = new List<(Vector3 pos, Vector3 inward)>();
            for (float x = area.min.x + 0.5f; x <= area.max.x; x += Step)
                for (float z = area.min.z + 0.5f; z <= area.max.z; z += Step)
                {
                    var p = new Vector3(x, 0f, z);
                    if (!FloorAt(p, out float y)) continue;
                    Vector3 inward = Vector3.zero; bool edge = false;
                    foreach (var d in dirs)
                    {
                        if (FloorAt(p + d * 1.2f, out float y2) && Mathf.Abs(y2 - y) < 0.4f) inward += d;
                        else edge = true;
                    }
                    if (!edge || inward.sqrMagnitude < 0.01f) continue;
                    inward.Normalize();
                    Vector3 spot = p + inward * Inset;
                    if (!FloorAt(spot, out float ys) || Mathf.Abs(ys - y) > 0.4f) continue;
                    spot.y = ys;
                    bool near = false;
                    foreach (var a in avoid) if (Vector2.Distance(new Vector2(a.x, a.z), new Vector2(spot.x, spot.z)) < 2.5f) { near = true; break; }
                    if (!near) candidates.Add((spot, inward));
                }

            // Spread them out: keep one, skip everything within Spacing of it.
            var chosen = new List<(Vector3 pos, Vector3 inward)>();
            foreach (var c in candidates)
            {
                bool close = false;
                foreach (var k in chosen) if (Vector3.Distance(k.pos, c.pos) < Spacing) { close = true; break; }
                if (!close) chosen.Add(c);
            }

            var group = new GameObject(GroupName);
            Undo.RegisterCreatedObjectUndo(group, "Floor 4 torches");
            int i = 0;
            foreach (var c in chosen)
            {
                var t = (GameObject)PrefabUtility.InstantiatePrefab(pillar, group.transform);
                t.name = "Torch " + (i + 1);
                t.transform.position = c.pos;
                t.transform.rotation = Quaternion.LookRotation(c.inward);
                t.transform.localScale = Vector3.one * Scale;
                var fire = t.GetComponentInChildren<BrazierFire>();
                if (fire != null)
                {
                    bool green = i % 2 == 0;
                    fire.customColors = true;
                    fire.flameColor = green ? Green : Pink;
                    fire.flameTipColor = green ? GreenTip : PinkTip;
                    fire.lightIntensity = 3f;
                    fire.lightRange = 7f;
                }
                i++;
            }
            return i;
        }

        private static bool IsFloor(Transform t)
        {
            string n = t.name.ToLowerInvariant();
            for (var p = t; p != null; p = p.parent)
            {
                string pn = p.name.ToLowerInvariant();
                if (pn.Contains("floorbase") || pn.Contains("basefloor") || pn.Contains("borderwalls") || pn == "player") return false;
                if (pn.Contains("railing") || pn.Contains("buttress") || pn.Contains("column") || pn.Contains("colum") || pn.Contains("cornice") || pn.Contains("wall")) return false;
                if (pn.Contains("floor")) return true;
            }
            return n.Contains("floor");
        }
    }
}
