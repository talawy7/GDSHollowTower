// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// The way out of a scene. Walk onto it when it's open.
//   StartRun:  in the Cell, always open, starts a new run
//   NextFloor: on a floor, opens when all waves are cleared
//   Victory:   in the Boss scene, opens when the boss is dead -> win
// Shows nothing while closed (9 Dec, Tala: the red disc looked like a bug) and a bright pillar of light when open.
// Replace the look with your own model later; keep this component on it.
// 10 Dec (Tala): NextFloor shows the book instead of the blue pillar: the lectern with the book (Resources/ExitBook,
//   made by Hollow Tower > Make Exit Book from the Cell's Rostrum_Preset_01) rises from the floor when the floor is
//   cleared. Walk up and press F to climb higher. No ExitBook prefab -> the old pillar, so nothing breaks.
// 14 Dec (Tala: "there is no exit book in the new scene"): Floor 1 and Floor 4 still had their exit at the old
//   default spot, outside the new levels. Now, when the floor is cleared, the book checks it stands on walkable
//   ground you can reach; if not, it moves itself to the reachable spot farthest from where you started (enemy
//   spawn points and the NavMesh are used to find it) and rises there. Scenes are not changed.
// 14 Dec (Tala: "we can't see the book"): the lectern inside Resources/ExitBook kept its position from the Cell
//   (about 165 m away and 11 m down), so only the prompt and the glow were at the exit. The book now moves itself
//   so the lectern stands exactly on the exit point (CenterBookOnExit). The prefab is not changed.
// 13 Dec (Kerem, sound only): the book rising plays SFX_ExitBook_Rise, reading it SFX_ExitBook_Read (lines marked "// sound").

using HollowTower.Core;
using HollowTower.Environment;
using HollowTower.Player;
using HollowTower.Spells;
using UnityEngine;
using UnityEngine.AI;

namespace HollowTower.Run
{
    public enum ExitType { StartRun, NextFloor, Victory }

    public class LevelExit : MonoBehaviour
    {
        [SerializeField] private ExitType type = ExitType.NextFloor;
        [Tooltip("Walk this close to use it.")]
        [SerializeField] private float radius = 2.2f;
        [SerializeField] private Color openColor = new Color(0.4f, 0.9f, 1f);

        private static readonly Color ClosedColor = new Color(0.35f, 0.05f, 0.05f);

        private Transform player;
        private Vector3 playerStart;
        private bool hasPlayerStart;
        private bool used;
        private Renderer disc;
        private GameObject beam;
        private Light glow;

        // 10 Dec: the book (NextFloor only)
        private Transform bookRoot;
        private WorldPrompt prompt;
        private float rise = -1f;          // 0..1 while it comes up, -1 before it opens
        private const float RiseTime = 1.4f, SinkDepth = 2.2f;
        private bool UsesBook => bookRoot != null;

        public ExitType Type => type;
        public bool IsOpen { get; private set; }

        private void Awake()
        {
            // 10 Dec: a cleared floor shows the book, not the light pillar.
            if (type == ExitType.NextFloor)
            {
                var prefab = Resources.Load<GameObject>("ExitBook");
                if (prefab != null)
                {
                    bookRoot = Instantiate(prefab, transform).transform;
                    bookRoot.name = "ExitBook";
                    bookRoot.localPosition = Vector3.zero;
                    CenterBookOnExit(); // 14 Dec
                    bookRoot.localPosition = Vector3.down * SinkDepth;
                    bookRoot.localRotation = Quaternion.identity;
                    foreach (var c in bookRoot.GetComponentsInChildren<Collider>()) c.enabled = false; // nothing to bump into while it rises
                    bookRoot.gameObject.SetActive(false);
                    radius = Mathf.Max(radius, 2.5f);

                    var lg = new GameObject("BookGlow");
                    lg.transform.SetParent(transform, false);
                    lg.transform.localPosition = new Vector3(0f, 2.6f, 0f);
                    glow = lg.AddComponent<Light>();
                    glow.type = LightType.Point;
                    glow.range = 6f;
                    glow.intensity = 0f;
                    glow.shadows = LightShadows.None;
                    glow.color = openColor;
                    glow.enabled = false;
                    IsOpen = false;
                    return;
                }
            }

            var d = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            d.name = "ExitDisc";
            Destroy(d.GetComponent<Collider>());
            d.transform.SetParent(transform, false);
            d.transform.localPosition = new Vector3(0f, 0.03f, 0f);
            d.transform.localScale = new Vector3(radius * 2f, 0.02f, radius * 2f);
            disc = d.GetComponent<Renderer>();

            beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "ExitBeam";
            Destroy(beam.GetComponent<Collider>());
            beam.transform.SetParent(transform, false);
            beam.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            beam.transform.localScale = new Vector3(radius * 0.6f, 1.5f, radius * 0.6f);
            beam.GetComponent<Renderer>().sharedMaterial = SpellVisuals.GlowMaterial(openColor);
            beam.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            glow = gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.range = 6f;
            glow.intensity = 4f;
            glow.color = openColor;

            SetOpen(type == ExitType.StartRun);
        }

        private void Start()
        {
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc != null) { player = pc.transform; playerStart = player.position; hasPlayerStart = true; }
            if (UsesBook) { prompt = new WorldPrompt(transform, "ExitBookPrompt", "F   Read the Book  -  Climb Higher"); prompt.Visible = false; }
        }

        public void Open() => SetOpen(true);

        private void SetOpen(bool open)
        {
            if (UsesBook)
            {
                IsOpen = open;
                if (open && rise < 0f)
                {
                    MoveToReachableSpot(); // 14 Dec
                    rise = 0f;
                    bookRoot.gameObject.SetActive(true);
                    HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_ExitBook_Rise", 0.9f, 0f, 0.5f); // sound
                    glow.enabled = true;
                }
                return;
            }
            IsOpen = open;
            disc.sharedMaterial = SpellVisuals.UnlitMaterial(open ? openColor : ClosedColor);
            disc.enabled = open; // 9 Dec: no red spot while closed; it appears when the floor is cleared
            beam.SetActive(open);
            glow.enabled = open;
        }

        private void Update()
        {
            if (UsesBook) { UpdateBook(); return; }
            if (!IsOpen || used || player == null) return;
            Vector3 d = player.position - transform.position;
            d.y = 0f;
            if (d.magnitude > radius) return;

            used = true;
            switch (type)
            {
                case ExitType.StartRun:  RunManager.Instance.StartRun(); break;
                case ExitType.NextFloor: RunManager.Instance.CompleteFloor(); break;
                case ExitType.Victory:   RunManager.Instance.WinRun(); break;
            }
        }

        // 10 Dec: the book rises out of the floor, glows, and waits for F.
        private void UpdateBook()
        {
            if (rise < 0f) return;
            if (rise < 1f)
            {
                rise = Mathf.Min(1f, rise + Time.deltaTime / RiseTime);
                float k = 1f - (1f - rise) * (1f - rise) * (1f - rise); // ease out
                bookRoot.localPosition = Vector3.down * (SinkDepth * (1f - k));
                if (Random.value < 0.5f)
                    SpellFX.Sparks(transform.position + Vector3.up * 0.2f + Random.insideUnitSphere * 0.8f, openColor, 3, 2f, 0.06f, 0.8f, -1f);
                glow.intensity = 6f * k;
                if (rise >= 1f)
                {
                    foreach (var c in bookRoot.GetComponentsInChildren<Collider>()) c.enabled = true;
                    SpellFX.Flash(transform.position + Vector3.up * 1.5f, openColor, 4f, 6f, 0.4f);
                }
                return;
            }

            if (player == null)
            {
                var pc = FindAnyObjectByType<PlayerController>();
                if (pc == null) return;
                player = pc.transform;
            }
            Vector3 d = player.position - transform.position; d.y = 0f;
            bool near = d.magnitude < radius;
            glow.intensity = Mathf.Lerp(glow.intensity, near ? 6f : 3f + Mathf.Sin(Time.time * 2f) * 0.8f, Time.deltaTime * 4f);
            if (prompt != null) prompt.Visible = near && !used && !GameInput.MenuOpen;
            if (!near || used || !IsOpen || GameInput.MenuOpen || !GameInput.Interact.WasPressedThisFrame()) return;
            used = true;
            if (prompt != null) prompt.Visible = false;
            if (UsesBook) HollowTower.Audio.Sound.PlayAt(transform.position, "SFX_ExitBook_Read", 0.9f, 0f, 0.5f); // sound
            SpellFX.Flash(transform.position + Vector3.up * 1.5f, openColor, 6f, 8f, 0.5f);
            RunManager.Instance.CompleteFloor();
        }

        /// <summary>14 Dec: moves the lectern (the book's children) so it stands on this exit: centred on it,
        /// with its base on the exit's height. Call while bookRoot sits at local (0, 0, 0) and is active.</summary>
        private void CenterBookOnExit()
        {
            var rs = bookRoot.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            Vector3 p = transform.position;
            Vector3 delta = new Vector3(p.x - b.center.x, p.y - b.min.y, p.z - b.center.z);
            if (delta.sqrMagnitude < 0.0025f) return;
            foreach (Transform child in bookRoot) child.position += delta;
        }

        // ---------- 14 Dec: make sure the book can be reached ----------

        /// <summary>Keeps the book where it is if you can walk to it; otherwise moves it to the reachable
        /// spot farthest from where you started (enemy spawn points first, then the NavMesh around them).</summary>
        private void MoveToReachableSpot()
        {
            if (player == null) { var pc = FindAnyObjectByType<PlayerController>(); if (pc != null) player = pc.transform; }
            if (player == null) return;
            Vector3 from = player.position;
            if (!hasPlayerStart) { playerStart = from; hasPlayerStart = true; }
            if (!NavMesh.SamplePosition(from, out var me, 3f, NavMesh.AllAreas)) return; // no NavMesh: leave it alone
            if (Reachable(me.position, transform.position, out _)) return;

            Vector3 best = Vector3.zero; float bestScore = -1f;
            foreach (var sp in FindObjectsByType<EnemySpawnPoint>())
            {
                if (!Reachable(me.position, sp.transform.position, out var spot)) continue;
                if (Mathf.Abs(spot.y - me.position.y) > 1.2f) continue;           // stay on the main floor (no high ledges)
                if (NavMesh.FindClosestEdge(spot, out var edge, NavMesh.AllAreas) && edge.distance < 1.2f)
                    spot += (spot - edge.position).normalized * (1.2f - edge.distance); // a little room for the lectern
                float score = Vector3.Distance(spot, playerStart);
                if (score > bestScore) { bestScore = score; best = spot; }
            }
            if (bestScore < 0f) return;
            transform.position = best;
            Vector3 face = playerStart - best; face.y = 0f;
            if (face.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(face.normalized, Vector3.up);
        }

        private static bool Reachable(Vector3 from, Vector3 target, out Vector3 spot)
        {
            spot = target;
            if (!NavMesh.SamplePosition(target, out var hit, 2.5f, NavMesh.AllAreas)) return false;
            spot = hit.position;
            var path = new NavMeshPath();
            return NavMesh.CalculatePath(from, hit.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = type == ExitType.StartRun ? Color.cyan : type == ExitType.Victory ? Color.yellow : Color.green;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
