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
// 13 Dec (Kerem, sound only): the book rising plays SFX_ExitBook_Rise, reading it SFX_ExitBook_Read (lines marked "// sound").

using HollowTower.Core;
using HollowTower.Environment;
using HollowTower.Player;
using HollowTower.Spells;
using UnityEngine;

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
            if (pc != null) player = pc.transform;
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
                    rise = 0f;
                    bookRoot.gameObject.SetActive(true);
                    HollowTower.Audio.Sound.Play("SFX_ExitBook_Rise", 0.9f, 0f, 0.5f); // sound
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
            if (UsesBook) HollowTower.Audio.Sound.Play("SFX_ExitBook_Read", 0.9f, 0f, 0.5f); // sound
            SpellFX.Flash(transform.position + Vector3.up * 1.5f, openColor, 6f, 8f, 0.5f);
            RunManager.Instance.CompleteFloor();
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = type == ExitType.StartRun ? Color.cyan : type == ExitType.Victory ? Color.yellow : Color.green;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
