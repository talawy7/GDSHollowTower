// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 21 Dec (Tala: "make the VFX look more alive like Hades, I want the game to feel alive"). The effects she picked:
//   Enemy death burst  every killed enemy flashes, throws sparks and a ring, and 6 glowing souls fly into the
//                      witch (hooked to EnemyBase.OnAnyEnemyKilled, nothing to place).
//   Impact rings       ImpactRing(): a bright ring that grows on the floor (SpellFeel calls it for big hits).
//   Spell trails       AddTrail(): a glowing ribbon behind a spell in its element colour (SpellFeel.AddAura).
//   Summon circles     SummonCircle(): a turning rune circle on the floor before an enemy appears (WaveSpawner).
//   Bloom punch        Punch(): a short glow + colour-fringe pulse and a tiny camera zoom-in on kills and big
//                      hits (its own Volume on top of the floor's; TopDownCamera adds ZoomOffset).
// All textures are made in code. Numbers to tune are at the top.
// 21 Dec (Tala: "make the shooting and the monsters feel more alive", "each monster has a different soul colour"):
//   Shooting   Muzzle(): a flash, a cone of sparks and a ring at her hand on every shot (SpellFeel.Cast).
//              Every spell gets a soft pulsing glow on its head (HeadGlow) and wider, longer trails.
//              Normal hits get a small ring + glow pulse (SmallHit); big hits bigger rings and a slower echo ring.
//   Monsters   SoulColorOf(): each monster type has its own soul colour (bone white warrior, green archer,
//              purple mage, steel blue knight, gold king, lime goblin, pale cyan ghost, orange brute; any
//              other gets a colour from its name). The souls, the death flash/sparks/ring and a spark burst
//              every time the monster is hurt use it. 9 souls per kill.
//   21 Dec (Tala: "more VFX"), monsters:
//              enemy arrows / bolts get a glowing head + soul-colour trail and a small ring where they land
//              (EnemyProjectile); a soul-colour flash + ring when a monster starts an attack (EnemyBase
//              .OnAnyAttackStart); and a soft pulsing soul-colour glow on the floor under every monster (AddSoulGlow,
//              from WaveSpawner; it fades out when the monster dies).
// 21 Dec (Tala: "make the VFX you added today more alive, not cheap and simple"): the plain shapes were swapped
//   for the Hovl AAA Projectiles effects in HadesVfxLibrary (Resources/HadesVfx.asset), tinted: Flash 26 at her
//   hand, Hit 13 on normal hits and where enemy shots land, Hit 17 + one thin shock ring on big hits, Hit 7 when a
//   monster dies, (souls: see SoulWisp, the Hovl head was dropped), Flash 19 on a monster's attack warning, Hit 24 when
//   it comes out of its summon circle. The flat glow squares on spell heads are gone; the soul glow is softer.
//   Any empty library slot falls back to the simple version below.
// 21 Dec (Tala picked from the "more alive" list):
//   InkDissolve   a dead monster darkens, sinks and burns away into embers from its own body shape (soul colour),
//                 then its renderers hide (EnemyBase still removes it after 3 s).
//   PlayerJuice   on the witch (added by itself): Q-ready aura (embers swirling around her in her element colour
//                 while Q is charged), idle magic (after 1.5 s standing still a swirl of sparks circles her right
//                 hand), footstep dust while she walks and a bigger dust puff when a dodge ends.

using System.Collections.Generic;
using HollowTower.Enemies;
using HollowTower.Player;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HollowTower.Spells
{
    public static class HadesFeel
    {
        // ----- tuning -----
        public static readonly Color SoulColor = new Color(0.45f, 1f, 0.9f);   // the Soul Ink teal
        public const int SoulsPerKill = 3;
        public const float KillPunch = 0.4f, BigHitPunch = 0.55f, SmallHitPunch = 0.12f;
        public const float MaxZoom = 0.9f;                                  // metres the camera leans in at full punch
        public const float SummonTime = 0.8f;                               // seconds the circle shows before the enemy

        private static HadesVfxLibrary Lib => HadesVfxLibrary.Current;

        /// <summary>Plays a library effect tinted to 'c'. False if the slot is empty (then use the simple version).</summary>
        private static bool Play(GameObject prefab, Vector3 at, Quaternion rot, float scale, Color c)
        {
            if (prefab == null) return false;
            SpellVfx.Spawn(prefab, at, rot, scale, c);
            return true;
        }

        private static Quaternion Up => Quaternion.LookRotation(Vector3.up);
        private static Texture2D ringTex, runeTex, trailTex;
        private static Material ringMat, runeMat;
        private static readonly Dictionary<Color, Material> trailMats = new Dictionary<Color, Material>();

        // ---------- boot ----------
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            EnemyBase.OnAnyEnemyKilled -= OnKilled;
            EnemyBase.OnAnyEnemyKilled += OnKilled;
            var go = new GameObject("Hades Feel");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<PunchDriver>();
            HollowTower.Core.Health.OnAnyDamaged -= OnAnyDamaged;
            HollowTower.Core.Health.OnAnyDamaged += OnAnyDamaged;
            EnemyBase.OnAnyAttackStart -= OnAttackStart;
            EnemyBase.OnAnyAttackStart += OnAttackStart;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (sc, m) => AttachJuice();
            AttachJuice();
        }

        private static void AttachJuice()
        {
            var p = Object.FindAnyObjectByType<PlayerController>();
            if (p != null && p.GetComponent<PlayerJuice>() == null) p.gameObject.AddComponent<PlayerJuice>();
        }

        // ---------- monsters: attack warning, shots, soul glow ----------
        private static void OnAttackStart(EnemyBase e)
        {
            if (e == null) return;
            Color c = SoulColorOf(e);
            Vector3 chest = e.transform.position + Vector3.up * 1.3f;
            SpellFX.Flash(chest, c, 3.5f, 4f, 0.2f);
            if (Lib != null && Play(Lib.warning, chest + e.transform.forward * 0.4f, Quaternion.LookRotation(e.transform.forward), Lib.warningScale, c)) return;
            SpellFX.Sparks(chest, Color.Lerp(c, Color.white, 0.4f), 8, 2.5f, 0.08f, 0.3f, -0.2f, false);
            Vector3 g = SpellVisuals.GroundBelow(e.transform.position + Vector3.up * 0.5f) + Vector3.up * 0.06f;
            MakeRing(g, c, 1.2f, 0.3f, 0.8f);
        }

        /// <summary>Where an enemy shot lands: a small ring and a few sparks in the monster's soul colour.</summary>
        public static void EnemyShotLand(Vector3 at, Color c)
        {
            if (Lib != null && Play(Lib.smallHit, at, Up, Lib.smallHitScale * 0.8f, c)) return;
            Vector3 g = SpellVisuals.GroundBelow(at + Vector3.up * 0.3f) + Vector3.up * 0.06f;
            MakeRing(g, c, 0.8f, 0.22f, 0.8f);
            SpellFX.Sparks(at, Color.Lerp(c, Color.white, 0.4f), 6, 3f, 0.07f, 0.25f, 0.4f);
        }

        /// <summary>A soft glow on the floor under a monster, in its soul colour, that pulses and fades when it dies.</summary>
        public static void AddSoulGlow(EnemyBase e)
        {
            if (e == null) return;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.name = "Soul Glow";
            q.transform.SetParent(e.transform, false);
            q.transform.localPosition = Vector3.up * 0.06f;
            q.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = GlowMaterial();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            q.AddComponent<SoulGlow>().Init(SoulColorOf(e), e.GetComponent<HollowTower.Core.Health>());
        }

        private class SoulGlow : MonoBehaviour
        {
            private Color c; private HollowTower.Core.Health h; private Renderer r; private MaterialPropertyBlock mpb;
            private float seed, fade = 1f;
            public void Init(Color color, HollowTower.Core.Health health)
            {
                c = color; h = health; r = GetComponent<Renderer>(); mpb = new MaterialPropertyBlock(); seed = Random.value * 6f;
            }
            private void LateUpdate()
            {
                if (h != null && h.IsDead) fade = Mathf.MoveTowards(fade, 0f, Time.deltaTime * 2f);
                if (transform.parent != null) // stay on the floor under the monster (its pivot may be at its middle)
                    transform.position = SpellVisuals.GroundBelow(transform.parent.position + Vector3.up * 0.5f) + Vector3.up * 0.06f;
                transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                Vector3 ps = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
                float sc = 2.4f / Mathf.Max(0.01f, Mathf.Max(ps.x, ps.z));
                transform.localScale = Vector3.one * sc;
                float a = (0.18f + 0.07f * Mathf.Sin(Time.time * 2.5f + seed)) * fade;
                SetColor(r, mpb, new Color(c.r, c.g, c.b, a));
            }
        }

        // ---------- monster soul colours ----------
        public static Color SoulColorOf(EnemyBase e)
        {
            if (e == null) return SoulColor;
            string n = ((e.Data != null ? e.Data.name : "") + " " + e.name).ToLowerInvariant();
            if (n.Contains("archer")) return new Color(0.35f, 1f, 0.4f);
            if (n.Contains("mage")) return new Color(0.75f, 0.35f, 1f);
            if (n.Contains("king")) return new Color(1f, 0.8f, 0.25f);
            if (n.Contains("brute")) return new Color(1f, 0.5f, 0.15f);
            if (n.Contains("knight")) return new Color(0.4f, 0.65f, 1f);
            if (n.Contains("warrior") || n.Contains("skeleton")) return new Color(0.95f, 0.92f, 0.8f);
            if (n.Contains("goblin")) return new Color(0.7f, 1f, 0.2f);
            if (n.Contains("ghost")) return new Color(0.6f, 0.95f, 1f);
            float hue = (Mathf.Abs(n.GetHashCode()) % 1000) / 1000f;
            return Color.HSVToRGB(hue, 0.6f, 1f);
        }

        private static int lastHitFrame; private static int hitsThisFrame;
        private static void OnAnyDamaged(HollowTower.Core.Health h, float amount)
        {
            if (h == null || h.Team != HollowTower.Core.Team.Enemy) return;
            var e = h.GetComponent<EnemyBase>();
            if (e == null) return;
            if (Time.frameCount != lastHitFrame) { lastHitFrame = Time.frameCount; hitsThisFrame = 0; }
            if (++hitsThisFrame > 4) return; // many hits in one frame: keep it light
            Vector3 centre = SpellVisuals.CenterOf(h);
            Color c = SoulColorOf(e);
            SpellFX.Sparks(centre, Color.Lerp(c, Color.white, 0.3f), 10, 4.5f, 0.09f, 0.35f, 0.5f);
        }

        /// <summary>Small pop for a normal (not big) player hit.</summary>
        public static void SmallHit(Vector3 point, Color c)
        {
            if (Lib == null || !Play(Lib.smallHit, point, Up, Lib.smallHitScale, c))
            {
                Vector3 g = SpellVisuals.GroundBelow(point) + Vector3.up * 0.06f;
                MakeRing(g, c, 0.9f, 0.22f, 0.7f);
            }
            Punch(SmallHitPunch);
        }

        /// <summary>One thin, fast shock ring on the floor (under the big effects).</summary>
        private static void ShockRing(Vector3 point, Color c, float radius)
        {
            Vector3 g = SpellVisuals.GroundBelow(point) + Vector3.up * 0.06f;
            MakeRing(g, Color.Lerp(c, Color.white, 0.3f), radius, 0.3f, 0.55f);
        }

        // ---------- 1. death burst ----------
        private static void OnKilled(EnemyBase enemy, GameObject killer)
        {
            if (enemy == null) return;
            Vector3 centre = enemy.transform.position + Vector3.up * 1f;
            foreach (var r in enemy.GetComponentsInChildren<Renderer>())
                if (r is SkinnedMeshRenderer || r is MeshRenderer) { centre = r.bounds.center; break; }
            Color c = SoulColorOf(enemy);
            SpellFX.Flash(centre, Color.Lerp(c, Color.white, 0.4f), 7f, 8f, 0.3f);
            if (Lib == null || !Play(Lib.death, centre, Up, Lib.deathScale, c))
            {
                SpellFX.Sparks(centre, Color.Lerp(c, Color.white, 0.35f), 32, 7f, 0.14f, 0.6f, 0.6f);
                SpellFX.Sparks(centre, c, 18, 3f, 0.11f, 1f, -0.3f, false);
            }
            ShockRing(centre, c, 2.2f);
            if (enemy.GetComponent<InkDissolve>() == null) enemy.gameObject.AddComponent<InkDissolve>().Init(c);
            var player = Object.FindAnyObjectByType<PlayerController>();
            if (player != null)
                for (int i = 0; i < SoulsPerKill; i++) SoulWisp.Launch(centre, player.transform, i * 0.09f, c);
            Punch(KillPunch);
        }

        // ---------- 2. impact ring ----------
        public static void ImpactRing(Vector3 point, Color c, float radius)
        {
            if (Lib != null && Play(Lib.bigHit, point, Up, Lib.bigHitScale, c)) { ShockRing(point, c, radius * 1.4f); return; }
            Vector3 g = SpellVisuals.GroundBelow(point) + Vector3.up * 0.06f;
            MakeRing(g, c, radius * 1.3f, 0.38f, 1f);
            MakeRing(g, Color.Lerp(c, Color.white, 0.5f), radius * 0.8f, 0.28f, 0.8f); // a quicker inner ring
            MakeRing(g, c, radius * 1.9f, 0.7f, 0.45f);                                // a slower echo ring
        }

        private static void MakeRing(Vector3 at, Color c, float radius, float time, float alpha)
        {
            var q = Flat("Impact Ring", at, RingMaterial());
            q.AddComponent<RingGrow>().Init(c, radius, time, alpha);
        }

        // ---------- 3. trails ----------
        public static void AddTrail(GameObject spell, Color c, bool orb, bool playerSpell)
        {
            if (spell == null || spell.GetComponent<TrailRenderer>() != null) return;
            var tr = spell.AddComponent<TrailRenderer>();
            float w = orb ? 0.95f : playerSpell ? 0.5f : 0.26f;
            tr.time = orb ? 0.4f : 0.28f;
            tr.minVertexDistance = 0.08f;
            tr.widthCurve = new AnimationCurve(new Keyframe(0f, w), new Keyframe(0.35f, w * 0.7f), new Keyframe(1f, 0f));
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.Lerp(c, Color.white, 0.55f), 0f), new GradientColorKey(c, 0.3f), new GradientColorKey(c, 1f) },
                      new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0.6f, 0.4f), new GradientAlphaKey(0f, 1f) });
            tr.colorGradient = g;
            tr.sharedMaterial = TrailMaterial(c);
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            tr.alignment = LineAlignment.View;
            tr.textureMode = LineTextureMode.Stretch;
        }

        // ---------- 4. summon circle ----------
        /// <summary>A turning rune circle on the floor for 'seconds', then a flash (the enemy appears then).</summary>
        public static void SummonCircle(Vector3 groundPoint, Color c, float seconds)
        {
            var q = Flat("Summon Circle", groundPoint + Vector3.up * 0.07f, RuneMaterial());
            q.AddComponent<SummonGlow>().Init(c, 1.6f, seconds);
        }

        /// <summary>The pop when the enemy comes out of the circle.</summary>
        public static void SummonPop(Vector3 groundPoint, Color c)
        {
            Vector3 p = groundPoint + Vector3.up * 1f;
            SpellFX.Flash(p, c, 5f, 6f, 0.25f);
            if (Lib != null && Play(Lib.summon, groundPoint + Vector3.up * 0.4f, Up, Lib.summonScale, c)) { ShockRing(groundPoint + Vector3.up * 0.3f, c, 1.8f); return; }
            SpellFX.Sparks(p, Color.Lerp(c, Color.white, 0.3f), 22, 4f, 0.12f, 0.7f, -0.5f, false);
            ImpactRing(groundPoint + Vector3.up * 0.3f, c, 1.6f);
        }

        // ---------- shooting: cast burst and glowing spell heads ----------
        /// <summary>At her hand on every shot: a flash ring facing the shot and a cone of sparks.</summary>
        public static void Muzzle(Vector3 hand, Vector3 dir, Color c, bool eSpell)
        {
            dir.y = 0f; if (dir.sqrMagnitude < 0.001f) return; dir.Normalize();
            if (Lib != null && Play(Lib.muzzle, hand + dir * 0.3f, Quaternion.LookRotation(dir), Lib.muzzleScale * (eSpell ? 1.4f : 1f), c)) return;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.name = "Muzzle Ring";
            q.transform.SetPositionAndRotation(hand + dir * 0.45f, Quaternion.LookRotation(dir));
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = RingMaterial();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            q.AddComponent<RingGrow>().Init(Color.Lerp(c, Color.white, 0.4f), eSpell ? 0.9f : 0.55f, eSpell ? 0.22f : 0.16f, 0.9f);
            for (int i = 0; i < (eSpell ? 14 : 7); i++)
            {
                Vector3 d = (dir + Random.insideUnitSphere * 0.45f).normalized;
                SpellFX.Sparks(hand + d * Random.Range(0.3f, 0.9f), Color.Lerp(c, Color.white, 0.5f), 1, 5f, 0.07f, 0.22f);
            }
        }

        /// <summary>A soft glow on the spell's head that pulses (always faces the camera).</summary>
        public static void AddHeadGlow(GameObject spell, Color c, bool orb)
        {
            if (spell == null) return;
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.name = "Head Glow";
            q.transform.SetParent(spell.transform, false);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = GlowMaterial();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            q.AddComponent<HeadGlow>().Init(c, orb ? 2.4f : 1.1f);
        }

        private static Material glowMat; private static Texture2D glowTex;
        private static Material GlowMaterial()
        {
            if (glowMat != null) return glowMat;
            glowMat = new Material(SpellFX.Additive()) { name = "Hades Head Glow" };
            const int S = 64;
            glowTex = new Texture2D(S, S, TextureFormat.RGBA32, false) { name = "Hades Glow", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f;
                    float d = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Clamp01(Mathf.Exp(-d * d * 9f) + 0.35f * Mathf.Exp(-d * d * 2.5f)) * Mathf.Clamp01((1f - d) * 3f);
                    px[y * S + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            glowTex.SetPixels32(px); glowTex.Apply();
            SetTex(glowMat, glowTex);
            return glowMat;
        }

        private class HeadGlow : MonoBehaviour
        {
            private Color c; private float size, seed; private Renderer r; private MaterialPropertyBlock mpb;
            public void Init(Color color, float s) { c = color; size = s; seed = Random.value * 10f; r = GetComponent<Renderer>(); mpb = new MaterialPropertyBlock(); }
            private void LateUpdate()
            {
                var cam = Camera.main;
                if (cam != null) transform.rotation = cam.transform.rotation;
                float t = Time.time * 14f + seed;
                float pulse = 1f + 0.18f * Mathf.Sin(t) + 0.08f * Mathf.Sin(t * 2.7f);
                Vector3 ps = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
                float k = size * pulse / Mathf.Max(0.01f, Mathf.Max(ps.x, Mathf.Max(ps.y, ps.z)));
                transform.localScale = Vector3.one * k;
                SetColor(r, mpb, new Color(Mathf.Min(1f, c.r * 1.2f + 0.15f), Mathf.Min(1f, c.g * 1.2f + 0.15f), Mathf.Min(1f, c.b * 1.2f + 0.15f), 0.75f));
            }
        }

        // ---------- 5. bloom punch ----------
        private static float punch;
        public static float ZoomOffset => MaxZoom * punch * punch;
        public static void Punch(float amount) => punch = Mathf.Clamp01(Mathf.Max(punch, amount));

        private class PunchDriver : MonoBehaviour
        {
            private Volume vol;
            private void Awake()
            {
                vol = gameObject.AddComponent<Volume>();
                vol.isGlobal = true;
                vol.priority = 100f; // on top of the floor's own Volume
                vol.weight = 0f;
                var profile = ScriptableObject.CreateInstance<VolumeProfile>();
                var bloom = profile.Add<Bloom>(true);
                bloom.intensity.Override(2.6f);
                bloom.threshold.Override(0.8f);
                bloom.scatter.Override(0.7f);
                var ca = profile.Add<ChromaticAberration>(true);
                ca.intensity.Override(0.45f);
                vol.sharedProfile = profile;
            }
            private void Update()
            {
                punch = Mathf.MoveTowards(punch, 0f, Time.unscaledDeltaTime * 3.2f);
                vol.weight = punch;
            }
        }

        // ---------- shared bits ----------
        private static GameObject Flat(string name, Vector3 at, Material m)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.name = name;
            q.transform.SetPositionAndRotation(at, Quaternion.Euler(90f, Random.Range(0f, 360f), 0f));
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return q;
        }

        private static Material RingMaterial()
        {
            if (ringMat != null) return ringMat;
            ringMat = new Material(SpellFX.Additive()) { name = "Hades Ring" };
            SetTex(ringMat, RingTexture());
            return ringMat;
        }

        private static Material RuneMaterial()
        {
            if (runeMat != null) return runeMat;
            runeMat = new Material(SpellFX.Additive()) { name = "Hades Runes" };
            SetTex(runeMat, RuneTexture());
            return runeMat;
        }

        private static Material TrailMaterial(Color c)
        {
            if (trailMats.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(SpellFX.Additive()) { name = "Hades Trail" };
            SetTex(m, TrailTexture());
            trailMats[c] = m;
            return m;
        }

        private static void SetTex(Material m, Texture2D t)
        {
            m.mainTexture = t;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
        }

        internal static void SetColor(Renderer r, MaterialPropertyBlock mpb, Color c)
        {
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", c);
            mpb.SetColor("_Color", c);
            r.SetPropertyBlock(mpb);
        }

        /// <summary>Thin bright ring with a soft glow on both sides.</summary>
        private static Texture2D RingTexture()
        {
            if (ringTex != null) return ringTex;
            const int S = 128;
            ringTex = new Texture2D(S, S, TextureFormat.RGBA32, false) { name = "Hades Ring", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[S * S];
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float d = Mathf.Abs(r - 0.88f);
                    float a = Mathf.Exp(-d * d / 0.0012f) + 0.45f * Mathf.Exp(-d * d / 0.012f);
                    if (r > 1f) a = 0f;
                    px[y * S + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
                }
            ringTex.SetPixels32(px); ringTex.Apply();
            return ringTex;
        }

        /// <summary>A summoning circle: two rings, rune marks between them, and a star inside.</summary>
        private static Texture2D RuneTexture()
        {
            if (runeTex != null) return runeTex;
            const int S = 256;
            runeTex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "Hades Runes", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[S * S];
            var rng = new System.Random(7);
            var marks = new float[24];
            for (int i = 0; i < marks.Length; i++) marks[i] = (float)rng.NextDouble();
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S * 2f - 1f, v = (y + 0.5f) / S * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float ang = Mathf.Atan2(v, u); if (ang < 0f) ang += Mathf.PI * 2f;
                    float a = 0f;
                    a += Line(r, 0.93f, 0.012f) + Line(r, 0.86f, 0.008f) + Line(r, 0.58f, 0.009f);
                    // runes: short marks in the band between 0.62 and 0.82
                    float seg = ang / (Mathf.PI * 2f) * marks.Length;
                    int i = Mathf.FloorToInt(seg) % marks.Length;
                    float f = seg - Mathf.Floor(seg);
                    if (r > 0.64f && r < 0.82f)
                    {
                        float m = marks[i];
                        if (Mathf.Abs(f - 0.5f) < 0.05f) a += 0.9f;                                       // upright stroke
                        if (m > 0.4f && Mathf.Abs(r - (0.66f + m * 0.14f)) < 0.012f && Mathf.Abs(f - 0.5f) < 0.28f) a += 0.8f; // cross bar
                        if (m > 0.7f && Mathf.Abs(f - 0.5f - (r - 0.73f) * 2.5f) < 0.05f) a += 0.7f;      // slant
                    }
                    // a six-point star inside
                    for (int k = 0; k < 6; k++)
                    {
                        float a0 = k * Mathf.PI / 3f, a1 = a0 + Mathf.PI * 2f / 3f;
                        Vector2 p0 = new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * 0.56f, p1 = new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * 0.56f;
                        a += 0.9f * Mathf.Exp(-SegDist(new Vector2(u, v), p0, p1) * SegDist(new Vector2(u, v), p0, p1) / 0.00008f);
                    }
                    a += 0.18f * Mathf.Clamp01(1f - r / 0.93f); // soft fill
                    if (r > 0.97f) a = 0f;
                    px[y * S + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
                }
            runeTex.SetPixels32(px); runeTex.Apply();
            return runeTex;
        }

        private static float Line(float r, float at, float w) { float d = r - at; return Mathf.Exp(-d * d / (w * w)); }

        private static float SegDist(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - (a + ab * t)).magnitude;
        }

        /// <summary>Across the trail: bright in the middle, soft edges.</summary>
        private static Texture2D TrailTexture()
        {
            if (trailTex != null) return trailTex;
            const int W = 16, H = 32;
            trailTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "Hades Trail", wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            {
                float v = Mathf.Abs((y + 0.5f) / H * 2f - 1f);
                float a = Mathf.Pow(1f - v, 1.6f) + 0.6f * Mathf.Exp(-v * v / 0.02f);
                for (int x = 0; x < W; x++) px[y * W + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255));
            }
            trailTex.SetPixels32(px); trailTex.Apply();
            return trailTex;
        }

        // ---------- little components ----------
        private class RingGrow : MonoBehaviour
        {
            private Color c; private float radius, time, alpha, t;
            private Renderer r; private MaterialPropertyBlock mpb;
            public void Init(Color color, float rad, float seconds, float a)
            {
                c = color; radius = rad; time = seconds; alpha = a;
                r = GetComponent<Renderer>(); mpb = new MaterialPropertyBlock();
                Step();
            }
            private void Update() { t += Time.deltaTime; if (t >= time) { Destroy(gameObject); return; } Step(); }
            private void Step()
            {
                float k = t / time;
                float ease = 1f - (1f - k) * (1f - k) * (1f - k);
                transform.localScale = Vector3.one * Mathf.Lerp(0.2f, radius * 2f, ease);
                SetColor(r, mpb, new Color(c.r, c.g, c.b, alpha * (1f - k * k)));
            }
        }

        private class SummonGlow : MonoBehaviour
        {
            private Color c; private float size, show, t;
            private Renderer r; private MaterialPropertyBlock mpb; private Light light; private Transform follow;
            public void Init(Color color, float s, float seconds, Transform followThis = null)
            {
                c = color; size = s; show = seconds; follow = followThis;
                r = GetComponent<Renderer>(); mpb = new MaterialPropertyBlock();
                var lg = new GameObject("Light"); lg.transform.SetParent(transform, false);
                light = lg.AddComponent<Light>(); light.type = LightType.Point; light.color = c; light.range = 5f; light.shadows = LightShadows.None;
                lg.transform.position = transform.position + Vector3.up * 0.6f;
                Step();
            }
            private void Update() { t += Time.deltaTime; if (t >= show + 0.45f) { Destroy(gameObject); return; } Step(); }
            private void Step()
            {
                if (follow != null)
                {
                    Vector3 g = SpellVisuals.GroundBelow(follow.position + Vector3.up * 0.5f);
                    transform.position = g + Vector3.up * 0.08f;
                }
                transform.Rotate(0f, 0f, 70f * Time.deltaTime, Space.Self);
                float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.3f));
                float a;
                if (t < show) a = grow * (0.55f + 0.45f * Mathf.Clamp01(t / show)) * (0.9f + 0.1f * Mathf.Sin(t * 20f));
                else a = Mathf.Clamp01(1f - (t - show) / 0.45f);
                float sc = size * 2f * (t < show ? Mathf.Lerp(0.3f, 1f, grow) : 1f + (t - show) * 0.6f);
                transform.localScale = Vector3.one * sc;
                SetColor(r, mpb, new Color(c.r, c.g, c.b, a));
                if (light != null) light.intensity = a * 3f;
            }
        }

        // 21 Dec (Tala: the souls were "too big / messy" and "don't match the game"): a soul is now a small soft
        // flame wisp like the Soul Ink flame on the HUD: a glowing core that flickers, tiny embers peeling off
        // behind it and a thin fading trail, in the monster's soul colour. It rises gently, then glides into her.
        private class SoulWisp : MonoBehaviour
        {
            private Transform target; private Vector3 vel; private float t, wait, seed; private Color col;
            private Transform core; private Renderer coreR; private MaterialPropertyBlock mpb; private ParticleSystem embers;

            public static void Launch(Vector3 from, Transform to, float delay, Color soul)
            {
                var go = new GameObject("Soul");
                go.transform.position = from + Random.insideUnitSphere * 0.3f;
                var w = go.AddComponent<SoulWisp>();
                w.target = to; w.wait = delay; w.col = soul; w.seed = Random.value * 10f;
                Vector3 outDir = Random.insideUnitSphere * 0.6f; outDir.y = 1f;
                w.vel = outDir.normalized * Random.Range(2.2f, 3.2f);

                // soft glowing core (always faces the camera)
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.Destroy(q.GetComponent<Collider>());
                q.name = "Core";
                q.transform.SetParent(go.transform, false);
                w.core = q.transform;
                w.coreR = q.GetComponent<MeshRenderer>();
                w.coreR.sharedMaterial = GlowMaterial();
                w.coreR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                w.coreR.receiveShadows = false;
                w.mpb = new MaterialPropertyBlock();

                // tiny embers peeling off behind it
                var pg = new GameObject("Embers");
                pg.transform.SetParent(go.transform, false);
                w.embers = pg.AddComponent<ParticleSystem>();
                w.embers.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = w.embers.main;
                main.loop = true; main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
                main.startColor = new ParticleSystem.MinMaxGradient(soul, Color.Lerp(soul, Color.white, 0.6f));
                main.gravityModifier = -0.15f;
                main.maxParticles = 60;
                var em = w.embers.emission; em.rateOverTime = 45f;
                var sh = w.embers.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.05f;
                var sz = w.embers.sizeOverLifetime; sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
                var pr = pg.GetComponent<ParticleSystemRenderer>();
                pr.sharedMaterial = SpellFX.Additive();
                pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pr.receiveShadows = false;
                w.embers.Play();

                // thin fading trail
                AddTrail(go, soul, false, true);
                var tr = go.GetComponent<TrailRenderer>();
                if (tr != null)
                {
                    tr.time = 0.3f;
                    tr.widthCurve = new AnimationCurve(new Keyframe(0f, 0.12f), new Keyframe(1f, 0f));
                }
            }

            private void Update()
            {
                if (wait > 0f) { wait -= Time.deltaTime; return; }
                t += Time.deltaTime;
                if (target == null || t > 3f) { Finish(false); return; }

                // flicker like a small flame, always facing the camera
                var cam = Camera.main;
                if (cam != null && core != null) core.rotation = cam.transform.rotation;
                float f = 1f + 0.15f * Mathf.Sin(Time.time * 17f + seed) + 0.08f * Mathf.Sin(Time.time * 31f + seed * 2f);
                if (core != null) core.localScale = Vector3.one * 0.42f * f;
                if (coreR != null) SetColor(coreR, mpb, new Color(Mathf.Min(1f, col.r + 0.25f), Mathf.Min(1f, col.g + 0.25f), Mathf.Min(1f, col.b + 0.25f), 0.85f));

                // rise gently for a moment, then glide into her
                Vector3 goal = target.position + Vector3.up * 1.1f;
                Vector3 to = goal - transform.position;
                float k = Mathf.Clamp01((t - 0.25f) / 0.6f);
                Vector3 want = to.normalized * Mathf.Lerp(2f, 14f, k);
                vel = Vector3.Lerp(vel, want, Time.deltaTime * Mathf.Lerp(1.5f, 9f, k));
                transform.position += vel * Time.deltaTime;
                if (to.sqrMagnitude < 0.3f * 0.3f) Finish(true);
            }

            private void Finish(bool arrived)
            {
                if (arrived) SpellFX.Sparks(transform.position, Color.Lerp(col, Color.white, 0.4f), 6, 1.5f, 0.06f, 0.3f, -0.2f, false);
                if (embers != null)
                {
                    embers.transform.SetParent(null, true);
                    embers.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    Destroy(embers.gameObject, 0.6f);
                }
                Destroy(gameObject);
            }
        }


        // ---------- dead monsters burn away into ink ----------
        [DefaultExecutionOrder(1000)] // after EnemyAnimator, which tints the renderers every frame
        private class InkDissolve : MonoBehaviour
        {
            private const float Delay = 0.45f, Time_ = 1.3f;
            private Color c; private float t; private Renderer[] rends; private MaterialPropertyBlock mpb;
            private ParticleSystem burn; private Vector3 start; private bool hidden;

            public void Init(Color soul)
            {
                c = soul;
                rends = GetComponentsInChildren<Renderer>();
                mpb = new MaterialPropertyBlock();
                start = transform.position;
                Renderer shapeFrom = null;
                foreach (var r in rends) if (r is SkinnedMeshRenderer) { shapeFrom = r; break; }
                if (shapeFrom == null) foreach (var r in rends) if (r is MeshRenderer) { shapeFrom = r; break; }
                if (shapeFrom == null) return;

                var go = new GameObject("Ink Burn");
                go.transform.SetParent(transform, false);
                burn = go.AddComponent<ParticleSystem>();
                burn.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = burn.main;
                main.loop = true; main.playOnAwake = false;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f);
                main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.9f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.14f);
                main.startColor = new ParticleSystem.MinMaxGradient(c, Color.Lerp(c, Color.white, 0.5f));
                main.gravityModifier = -0.35f;
                main.maxParticles = 400;
                var em = burn.emission; em.rateOverTime = 0f;
                var sh = burn.shape;
                if (shapeFrom is SkinnedMeshRenderer smr) { sh.shapeType = ParticleSystemShapeType.SkinnedMeshRenderer; sh.skinnedMeshRenderer = smr; }
                else { sh.shapeType = ParticleSystemShapeType.MeshRenderer; sh.meshRenderer = (MeshRenderer)shapeFrom; }
                var noise = burn.noise; noise.enabled = true; noise.strength = 0.4f; noise.frequency = 1.2f;
                var sz = burn.sizeOverLifetime; sz.enabled = true;
                sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
                var col = burn.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var pr = go.GetComponent<ParticleSystemRenderer>();
                pr.sharedMaterial = SpellFX.Additive();
                pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                pr.receiveShadows = false;
                burn.Play();
            }

            private void LateUpdate()
            {
                t += Time.deltaTime;
                if (t < Delay) return;
                float k = Mathf.Clamp01((t - Delay) / Time_);
                if (burn != null)
                {
                    var em = burn.emission;
                    em.rateOverTime = k < 1f ? Mathf.Lerp(260f, 60f, k) : 0f;
                }
                if (!hidden)
                {
                    // darken towards ink, with a glow of the soul colour at the start
                    Color tint = Color.Lerp(Color.Lerp(Color.white, c, 0.5f), new Color(0.05f, 0.03f, 0.06f), Mathf.SmoothStep(0f, 1f, k));
                    foreach (var r in rends)
                    {
                        if (r == null || r is ParticleSystemRenderer || r is TrailRenderer) continue;
                        r.GetPropertyBlock(mpb);
                        mpb.SetColor("_BaseColor", tint);
                        mpb.SetColor("_Color", tint);
                        r.SetPropertyBlock(mpb);
                    }
                    transform.position = start + Vector3.down * (0.7f * k * k);
                    if (k >= 1f)
                    {
                        hidden = true;
                        foreach (var r in rends)
                            if (r != null && !(r is ParticleSystemRenderer)) r.enabled = false;
                    }
                }
            }
        }

        // ---------- on the witch: Q-ready aura, idle magic, dust ----------
        private class PlayerJuice : MonoBehaviour
        {
            private PlayerController pc; private SpellLoadout loadout; private ChainReactionAbility q;
            private ParticleSystem aura, twirl, dust;
            private Transform hand;
            private float still; private bool wasDodging; private float stepT; private Vector3 lastPos;

            private Color Element => loadout != null && loadout.Current != null ? loadout.Current.color : SoulColor;

            private void Start()
            {
                pc = GetComponent<PlayerController>();
                loadout = GetComponent<SpellLoadout>();
                q = GetComponent<ChainReactionAbility>();
                foreach (var tr in GetComponentsInChildren<Transform>())
                    if (tr.name.EndsWith("RightHand")) { hand = tr; break; }
                aura = Emitter("Q Ready Aura", transform, SpellFX.Additive(), 0.7f);
                var am = aura.main; am.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.4f); am.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
                am.simulationSpace = ParticleSystemSimulationSpace.Local; am.gravityModifier = -0.05f;
                var ash = aura.shape; ash.shapeType = ParticleSystemShapeType.Circle; ash.radius = 0.75f; ash.radiusThickness = 0.15f;
                ash.rotation = new Vector3(90f, 0f, 0f);
                aura.transform.localPosition = Vector3.up * 0.3f;
                var av = aura.velocityOverLifetime; av.enabled = true; av.orbitalY = 2.2f; av.y = 0.55f;
                twirl = Emitter("Idle Magic", hand != null ? hand : transform, SpellFX.Additive(), 0.35f);
                var tm = twirl.main; tm.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.8f); tm.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.06f);
                tm.simulationSpace = ParticleSystemSimulationSpace.Local;
                var tsh = twirl.shape; tsh.shapeType = ParticleSystemShapeType.Circle; tsh.radius = 0.14f; tsh.radiusThickness = 0.1f;
                var tv = twirl.velocityOverLifetime; tv.enabled = true; tv.orbitalZ = 7f; tv.orbitalY = 3f;
                if (hand == null) twirl.transform.localPosition = new Vector3(0.35f, 1.1f, 0.2f);
                dust = Emitter("Footstep Dust", null, DustMaterial(), 0.6f);
                var dm = dust.main; dm.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f); dm.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 0.7f);
                dm.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f); dm.gravityModifier = -0.02f;
                dm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.55f, 0.48f, 0.4f, 0.35f), new Color(0.4f, 0.35f, 0.3f, 0.25f));
                var dsh = dust.shape; dsh.shapeType = ParticleSystemShapeType.Hemisphere; dsh.radius = 0.25f; dsh.rotation = new Vector3(-90f, 0f, 0f);
                var dsz = dust.sizeOverLifetime; dsz.enabled = true; dsz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.6f));
                lastPos = transform.position;
            }

            /// <summary>A particle system that only emits when told (rate set every frame or Emit()).</summary>
            private static ParticleSystem Emitter(string name, Transform parent, Material m, float alphaMid)
            {
                var go = new GameObject(name);
                if (parent != null) go.transform.SetParent(parent, false);
                var ps = go.AddComponent<ParticleSystem>();
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main; main.loop = true; main.playOnAwake = false; main.maxParticles = 200;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                var em = ps.emission; em.rateOverTime = 0f;
                var col = ps.colorOverLifetime; col.enabled = true;
                var g = new Gradient();
                g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                          new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(alphaMid, 0.25f), new GradientAlphaKey(0f, 1f) });
                col.color = g;
                var r = go.GetComponent<ParticleSystemRenderer>();
                r.sharedMaterial = m;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                ps.Play();
                return ps;
            }

            private void Update()
            {
                if (pc == null) return;
                Color c = Element;
                float dt = Time.deltaTime;
                Vector3 p = transform.position;
                float speed = new Vector2(p.x - lastPos.x, p.z - lastPos.z).magnitude / Mathf.Max(dt, 0.0001f);
                lastPos = p;

                // Q ready aura
                var am = aura.main; am.startColor = new ParticleSystem.MinMaxGradient(c, Color.Lerp(c, Color.white, 0.5f));
                var ae = aura.emission; ae.rateOverTime = q != null && q.Ready ? 38f : 0f;

                // idle magic in her hand
                bool idle = speed < 0.2f && !pc.IsDodging && pc.ControlEnabled;
                still = idle ? still + dt : 0f;
                var tm = twirl.main; tm.startColor = new ParticleSystem.MinMaxGradient(c, Color.Lerp(c, Color.white, 0.6f));
                var te = twirl.emission; te.rateOverTime = still > 1.5f ? 32f : 0f;

                // footstep dust
                if (!pc.IsDodging && speed > 1f)
                {
                    stepT -= dt;
                    if (stepT <= 0f) { stepT = 0.32f; Puff(p, 2); }
                }
                // a bigger puff when a dodge ends
                if (wasDodging && !pc.IsDodging) Puff(p, 9);
                wasDodging = pc.IsDodging;
            }

            private void Puff(Vector3 at, int count)
            {
                Vector3 g = SpellVisuals.GroundBelow(at + Vector3.up * 0.5f) + Vector3.up * 0.05f;
                dust.transform.position = g;
                dust.Emit(count);
            }
        }

        private static Material dustMat;
        /// <summary>Soft, see-through (not glowing) material for dust.</summary>
        private static Material DustMaterial()
        {
            if (dustMat != null) return dustMat;
            dustMat = new Material(SpellFX.Additive()) { name = "Dust" };
            if (dustMat.HasProperty("_Blend"))
            {
                dustMat.SetFloat("_Blend", 0f); // alpha
                dustMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                dustMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                dustMat.DisableKeyword("_BLENDMODE_ADD");
                dustMat.EnableKeyword("_BLENDMODE_ALPHA");
            }
            dustMat.renderQueue = 3000;
            return dustMat;
        }
    }
}
