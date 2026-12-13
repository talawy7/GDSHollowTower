// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// EDITOR ONLY. Menu: Hollow Tower > Dress Tutorial (Kerem)
// 11 Dec (Kerem): dresses the tutorial graybox room (28 x 22) in the Floor 2 stone: stone floor blocks of the same
// size, the same walls on the north/east/west sides with columns at the ends, a railing on the open south side
// (the camera looks in from there), wall torches with warm gold light, and a deep
// foggy drop under the floor lit from below by a gold glow, laid out like Tala's Floor 3 depths.
// The graybox floor and walls only lose their look (renderers off): their colliders, the player, the dummies,
// the goblin spawns and the TutorialManager are not touched. Everything new goes under "Tutorial Dress (Kerem)",
// which is rebuilt on each run.

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class TutorialDressBuilder
    {
        private const string ScenePath = "Assets/LevelScenes/Run/Tutorial.unity";
        private const string Pack = "Assets/Multistory Dungeons 2/Prefabs/";
        private const string ArtFolder = "Assets/Art/Environment/Tutorial";
        private const string RootName = "Tutorial Dress (Kerem)";
        private const float W = 28f, D = 22f;      // the graybox room, x -14..14, z -11..11, floor top at y 0
        // 11 Dec v2 (Kerem: like the other floors): a darker grey fog, lit from below by a white-grey glow
        private static readonly Color FogColor = new Color(0.12f, 0.07f, 0.09f);  // 12 Dec v5: dusky rose (no other floor uses it)
        private static readonly Color Glow = new Color(1f, 0.5f, 0.62f);           // 12 Dec v5: dawn pink, light from the depths

        private static System.Random rnd;
        private static float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        [MenuItem("Hollow Tower/Dress Tutorial (Kerem)")]
        public static void Build()
        {
            if (EditorSceneManager.GetActiveScene().path != ScenePath)
            {
                Debug.LogWarning("[Hollow Tower] Open the Tutorial scene first.");
                return;
            }
            rnd = new System.Random(11);
            var old = GameObject.Find(RootName);
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(RootName).transform;

            HideGraybox();
            var mats = EnsureArt();
            BuildFloor(Group(root, "Floor Blocks"));
            BuildWalls(Group(root, "Walls"), Group(root, "Columns"), Group(root, "Railings"), Group(root, "Wall Torches"));
            // BuildProps(Group(root, "Props")); // 12 Dec (Kerem): no props, the room stays bare
            BuildSupports(Group(root, "Supports"));
            BuildDepths(Group(root, "Depths"), mats);
            SetMood();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[Hollow Tower] Tutorial dressed. Press Ctrl+S to keep it.");
        }

        // the graybox keeps its colliders (walls, floor, NavMesh) but is no longer drawn
        private static void HideGraybox()
        {
            foreach (var n in new[] { "Floor", "Wall_N", "Wall_S", "Wall_E", "Wall_W" })
            {
                var g = GameObject.Find(n);
                if (g == null) continue;
                var r = g.GetComponent<Renderer>();
                if (r != null) { Undo.RecordObject(r, "Hide graybox"); r.enabled = false; }
            }
        }

        // 7 x 6 stone blocks (4 x 3 x 4 m each), squeezed a little along z so they cover exactly 28 x 22
        private static void BuildFloor(Transform parent)
        {
            float sz = D / 6f / 4f;
            for (int i = 0; i < 7; i++)
                for (int k = 0; k < 6; k++)
                {
                    var p = new Vector3(-W / 2f + 2f + i * 4f, -3f, -D / 2f + (k + 0.5f) * (D / 6f));
                    var go = Put(parent, "Base/Base_01", p, (rnd.Next(2) * 180f));
                    if (go != null) go.transform.localScale = new Vector3(1f, 1f, sz);
                }
        }

        private static void BuildWalls(Transform walls, Transform columns, Transform rails, Transform torches)
        {
            // north wall: 7 pieces of 4 m along x
            for (int i = 0; i < 7; i++) Wall(walls, new Vector3(-W / 2f + 2f + i * 4f, 0f, D / 2f), new Vector2Int(0, 1), 1f);
            // east and west walls: 6 pieces along z, squeezed to 22 m
            float s = D / 6f / 4f;
            for (int k = 0; k < 6; k++)
            {
                float z = -D / 2f + (k + 0.5f) * (D / 6f);
                Wall(walls, new Vector3(W / 2f, 0f, z), new Vector2Int(1, 0), s);
                Wall(walls, new Vector3(-W / 2f, 0f, z), new Vector2Int(-1, 0), s);
            }
            // south: open, a railing (like the Floor 2 edges) with posts between the pieces
            for (int i = 0; i < 7; i++) Put(rails, "Railing And Decor/Railing_01", new Vector3(-W / 2f + 2f + i * 4f, 0f, -D / 2f + 0.2f), 0f);
            for (int i = 1; i < 7; i++) Put(rails, "Railing And Decor/Railing_Pillar_01", new Vector3(-W / 2f + i * 4f, 0f, -D / 2f + 0.17f), 0f);

            // columns where the walls turn or stop, like Floor 2 (12 Dec): 0.55 m in on a wall side (face flush with the
            // wall), 0.7 m in on the railing side (face flush with the edge), 13% bigger, 0.4 m lower
            foreach (var c in new[] { new Vector2(-1f, 1f), new Vector2(1f, 1f), new Vector2(-1f, -1f), new Vector2(1f, -1f) })
            {
                var p = new Vector3(c.x * (W / 2f - 0.55f), -0.4f, c.y * (D / 2f - (c.y > 0 ? 0.55f : 0.7f)));
                var col = Put(columns, "Columns/Column_01", p, 0f);
                if (col != null) col.transform.localScale = Vector3.one * 1.13f;
            }

            // wall torches (warm light, no shadows)
            foreach (var x in new[] { -8f, 0f, 8f }) Torch(torches, new Vector3(x, 0f, D / 2f), new Vector3(0f, 0f, 1f));
            foreach (var z in new[] { -3f, 5f })
            {
                Torch(torches, new Vector3(W / 2f, 0f, z), new Vector3(1f, 0f, 0f));
                Torch(torches, new Vector3(-W / 2f, 0f, z), new Vector3(-1f, 0f, 0f));
            }
        }

        // Wall_Preset_03: its body sits behind its pivot (local -z); turned so the body is inside the room
        private static void Wall(Transform parent, Vector3 mid, Vector2Int d, float lengthScale)
        {
            float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
            var w = Put(parent, "Walls And Arches/Wall_Preset_03", mid, yaw);
            if (w != null && lengthScale != 1f) w.transform.localScale = new Vector3(lengthScale, 1f, 1f);
        }

        private static readonly Color TorchPink = new Color(1f, 0.45f, 0.7f);

        // tints a prop's fire particles pink (keeps their brightness and fade)
        private static void PinkFlame(GameObject go)
        {
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.8f), new Color(1f, 0.3f, 0.6f));
                var col = ps.colorOverLifetime;
                if (col.enabled)
                {
                    var g = new Gradient();
                    g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.6f, 0.85f), 1f) },
                              new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
                    col.color = new ParticleSystem.MinMaxGradient(g);
                }
            }
        }

        private static void Torch(Transform parent, Vector3 edge, Vector3 n)
        {
            var t = Put(parent, "Props/Torch_01", edge - n * 0.86f + Vector3.up * 2.5f, 0f);
            if (t == null) return;
            t.transform.rotation = Quaternion.LookRotation(n);
            // 12 Dec v6 (Kerem): pink light, and the flame tinted pink to match
            foreach (var l in t.GetComponentsInChildren<Light>(true)) { l.shadows = LightShadows.None; l.color = TorchPink; }
            PinkFlame(t);
        }

        // 11 Dec v4: no carpet (Kerem took the round one out)

        // 12 Dec v5 (Kerem: make it nice, but not too busy): a few plain things along the walls only, so the middle
        // (dummies, lessons) and the goblin spawns stay clear. Each one is pushed back against its wall.
        private static void BuildProps(Transform parent)
        {
            // 12 Dec v6 (Kerem did not like benches/barrels): it is the Scribe's memory, so a scribe's hall:
            // two tall bookcases on the north wall, a reading lectern and a writing table on the sides, small shelves.
            Prop(parent, "Props/Furniture/Cupboard_Big_Preset_01", new Vector3(-5f, 0f, 9.5f), 90f, new Vector3(0f, 0f, 1f));
            Prop(parent, "Props/Furniture/Cupboard_Big_Preset_01", new Vector3(5f, 0f, 9.5f), 90f, new Vector3(0f, 0f, 1f));
            Prop(parent, "Props/Furniture/Rostrum_Preset_01", new Vector3(-12f, 0f, 1f), 0f, new Vector3(-1f, 0f, 0f));
            Prop(parent, "Props/Furniture/Shelf_Preset_01", new Vector3(-12.5f, 0f, -7f), 0f, new Vector3(-1f, 0f, 0f));
            Prop(parent, "Props/Furniture/Table_Preset_03", new Vector3(12f, 0f, 1f), 180f, new Vector3(1f, 0f, 0f));
            Prop(parent, "Props/Furniture/Shelf_Preset_03", new Vector3(12.5f, 0f, -7f), 180f, new Vector3(1f, 0f, 0f));
        }

        private static void Prop(Transform parent, string path, Vector3 pos, float yaw, Vector3 wall)
        {
            var go = Put(parent, path, pos, yaw);
            if (go == null) return;
            // only the models (a flame's particles would make the box far too big)
            var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>()) b.Encapsulate(mr.bounds);
            go.transform.position += Vector3.up * (0f - b.min.y); // stand it on the floor (some pivots sit in the middle)
            float inner = 0.9f; // the walls' inner face is about 0.85 m in from the edge
            if (wall.x > 0f) go.transform.position += Vector3.right * ((W / 2f - inner) - b.max.x);
            if (wall.x < 0f) go.transform.position += Vector3.right * ((-W / 2f + inner) - b.min.x);
            if (wall.z > 0f) go.transform.position += Vector3.forward * ((D / 2f - inner) - b.max.z);
            foreach (var l in go.GetComponentsInChildren<Light>(true)) { l.shadows = LightShadows.None; l.color = TorchPink; }
            PinkFlame(go); // the lectern's candle
        }

        // stone columns holding the floor up from the depths
        private static void BuildSupports(Transform parent)
        {
            foreach (var c in new[] { new Vector2(-10f, -7f), new Vector2(10f, -7f), new Vector2(-10f, 7f), new Vector2(10f, 7f), new Vector2(0f, 0f) })
            {
                var col = Put(parent, "Columns/Column_01", Vector3.zero, 0f, false);
                if (col == null) continue;
                // stretch it so it runs from the fog (-60 m) up to just under the floor blocks (-3.2 m)
                var b = BoundsOf(col);
                float k = 56.8f / Mathf.Max(0.1f, b.size.y);
                col.transform.localScale = new Vector3(2.4f, k, 2.4f);
                b = BoundsOf(col);
                col.transform.position = new Vector3(c.x, -3.2f - b.max.y, c.y);
            }
        }

        // a drop full of white-grey fog: stone spires rising from below, loose rocks, layers of haze
        private static void BuildDepths(Transform parent, Material[] mats)
        {
            var spires = Group(parent, "Stone Spires");
            int placed = 0, tries = 0;
            while (placed < 40 && tries++ < 3000)
            {
                var p = new Vector2(R(-70f, 70f), R(-60f, 75f));
                if (Mathf.Abs(p.x) < W / 2f + 6f && Mathf.Abs(p.y) < D / 2f + 6f) continue; // keep clear of the room
                bool south = p.y < -D / 2f;                                                    // behind the camera: low
                float top = south ? R(-30f, -12f) : R(-22f, 2f);
                Spire(spires, new Vector3(p.x, top, p.y), R(1.6f, 3.4f));
                placed++;
            }
            var rocks = Group(parent, "Floating Rocks");
            string[] pieces = { "Base/Base_Ruined_01", "Base/Base_Ruined_02", "Base/Base_Ruined_03", "Base/Base_Ruined_04", "Columns/Damaged_Column_01" };
            placed = 0; tries = 0;
            while (placed < 16 && tries++ < 2000)
            {
                var p = new Vector2(R(-40f, 40f), R(-35f, 45f));
                if (Mathf.Abs(p.x) < W / 2f + 4f && Mathf.Abs(p.y) < D / 2f + 4f) continue;
                var go = Put(rocks, pieces[rnd.Next(pieces.Length)], new Vector3(p.x, R(-22f, -8f), p.y), 0f, false);
                if (go == null) continue;
                go.transform.rotation = Quaternion.Euler(R(0f, 360f), R(0f, 360f), R(0f, 360f));
                go.transform.localScale = Vector3.one * R(0.5f, 1.1f);
                placed++;
            }
            // 11 Dec v4 / 12 Dec v5 (Kerem: like Tala's Floor 3 depths, in a colour no other floor has): dark haze, rose light glowing up from
            // just under the room's edges, fog banks hugging the sides and a deep fog far down.
            // (Her Floor 3 objects are only looked at, nothing of hers is used or changed.)
            var haze = Group(parent, "Dark Haze");
            foreach (float y in new[] { -14f, -30f, -50f }) Sheet(haze, "Dark Haze", mats[0], new Vector3(0f, y, 0f), 260f);

            var glow = Group(parent, "Rose Glow From Below");
            var spots = new System.Collections.Generic.List<Vector3>();
            foreach (var z in new[] { -9f, 0f, 9f }) { spots.Add(new Vector3(-W / 2f - 2f, -6f, z)); spots.Add(new Vector3(W / 2f + 2f, -6f, z)); }
            foreach (var x in new[] { -8f, 8f }) { spots.Add(new Vector3(x, -6f, -D / 2f - 2f)); spots.Add(new Vector3(x, -6f, D / 2f + 2f)); }
            foreach (var p in spots)
            {
                var l = new GameObject("Rose Light").AddComponent<Light>();
                l.transform.SetParent(glow, false);
                l.transform.position = p;
                l.type = LightType.Point; l.color = Glow; l.range = 20f; l.intensity = 4f; l.shadows = LightShadows.None;
                Sheet(glow, "Glow", mats[1], p + Vector3.down * 2f, R(10f, 14f));
            }

            var mist = Group(parent, "Fog");
            var bank = new Color(0.4f, 0.22f, 0.28f);
            Mist(mist, "Fog Bank (west)", mats[2], new Vector3(-W / 2f - 4f, -6f, 0f), new Vector3(14f, 6f, D + 30f), 9f, 20f, 0.16f, 8f, bank);
            Mist(mist, "Fog Bank (east)", mats[2], new Vector3(W / 2f + 4f, -6f, 0f), new Vector3(14f, 6f, D + 30f), 9f, 20f, 0.16f, 8f, bank);
            Mist(mist, "Fog Bank (north)", mats[2], new Vector3(0f, -6f, D / 2f + 4f), new Vector3(W + 30f, 6f, 14f), 9f, 20f, 0.16f, 8f, bank);
            Mist(mist, "Fog Bank (south)", mats[2], new Vector3(0f, -6f, -D / 2f - 4f), new Vector3(W + 30f, 6f, 14f), 9f, 20f, 0.16f, 8f, bank);
            Mist(mist, "Deep Fog", mats[2], new Vector3(0f, -21f, 0f), new Vector3(W + 90f, 10f, D + 130f), 14f, 30f, 0.35f, 14f, new Color(0.2f, 0.1f, 0.14f));
            var wisps = Mist(mist, "Rising Wisps", mats[2], new Vector3(0f, -9f, 0f), new Vector3(W + 8f, 1f, D + 8f), 2f, 4f, 0.22f, 6f, new Color(0.95f, 0.65f, 0.72f));
            var v = wisps.velocityOverLifetime; v.y = new ParticleSystem.MinMaxCurve(0.2f, 0.5f); // 12 Dec: stay under the floor
        }

        private static ParticleSystem Mist(Transform parent, string name, Material m, Vector3 pos, Vector3 box, float minSize, float maxSize,
                                           float alpha, float rate, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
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
            main.maxParticles = 400;
            var em = ps.emission; em.rateOverTime = rate;
            var shape = ps.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = box;
            var vel = ps.velocityOverLifetime; vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.02f, 0.05f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.1f, 0.1f);
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        // a tower of stone blocks, each a little narrower, sometimes leaning
        private static void Spire(Transform parent, Vector3 top, float width)
        {
            var sp = new GameObject("Spire").transform;
            sp.SetParent(parent, false);
            float y = top.y;
            float w = width;
            float lean = R(-3f, 3f);
            for (int i = 0; i < 12 && y > -70f; i++)
            {
                var b = Put(sp, "Base/Base_01", new Vector3(top.x, y - 3f * (w / 4f) * 1.6f, top.z), R(0f, 360f), false);
                if (b != null)
                {
                    b.transform.localScale = new Vector3(w / 4f, 1.6f * (w / 4f), w / 4f);
                    b.transform.rotation = Quaternion.Euler(lean, R(0f, 360f), 0f);
                }
                y -= 3f * 1.6f * (w / 4f);
                w = Mathf.Min(w * 1.12f, width * 2.2f);
            }
            if (rnd.Next(3) == 0) Put(sp, "Columns/Damaged_Column_01", top, R(0f, 360f), false);
        }

        private static void SetMood()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = FogColor;
            RenderSettings.fogDensity = 0.024f; // like Floor 3
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.4f, 0.33f, 0.36f);
            var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
            if (cam != null)
            {
                Undo.RecordObject(cam, "Background");
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = FogColor * 0.7f; // like Floor 3
                cam.farClipPlane = Mathf.Max(cam.farClipPlane, 200f);
            }
            foreach (var l in Object.FindObjectsByType<Light>())
            {
                if (l.type != LightType.Directional) continue;
                Undo.RecordObject(l, "Daylight");
                l.color = new Color(1f, 0.88f, 0.86f); // soft dawn light
                l.intensity = 0.8f;
            }
        }

        // own materials: haze (soft, see-through) and the deep fog floor, both grey
        private static Material[] EnsureArt()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Art/Environment")) AssetDatabase.CreateFolder("Assets/Art", "Environment");
            if (!AssetDatabase.IsValidFolder(ArtFolder)) AssetDatabase.CreateFolder("Assets/Art/Environment", "Tutorial");
            var soft = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Environment/Floor2/F2Soft.png");
            return new[]
            {
                Transparent(ArtFolder + "/TutHaze.mat", soft, new Color(0.07f, 0.04f, 0.05f, 0.75f)),                         // dark haze, like Floor 3
                Transparent(ArtFolder + "/TutGlow.mat", soft, new Color(1f, 0.42f, 0.58f, 0.55f), true),                     // rose glows (adds light)
                Transparent(ArtFolder + "/TutMist.mat", soft, Color.white),                                                   // mist: colour per particle
            };
        }

        private static Material Transparent(string path, Texture2D tex, Color color, bool additive = false)
        {
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            m.shader = shader;
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.SetOverrideTag("RenderType", "Transparent");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(m);
            return m;
        }

        // ------------------------------------------------------------------ helpers
        private static Transform Group(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static GameObject Put(Transform parent, string path, Vector3 pos, float yaw, bool keepColliders = true)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Pack + path + ".prefab");
            if (prefab == null) { Debug.LogWarning("[Hollow Tower] Missing " + path); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            if (!keepColliders)
            {
                foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            return go;
        }

        private static Bounds BoundsOf(GameObject go)
        {
            var b = new Bounds(go.transform.position, Vector3.zero);
            bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        private static Renderer Sheet(Transform parent, string name, Material m, Vector3 pos, float size)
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
            return r;
        }
    }
}
