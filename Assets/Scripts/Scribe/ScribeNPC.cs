// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// The Scribe in the Cell. Creates itself at the "ScribeSpot" object of the scene.
//   - If ScribeSpot has no model under it, Resources/ScribeModel is used (29 Nov: Maya model),
//     otherwise a simple hooded placeholder with a glowing
//     book is made (put a real model under ScribeSpot later and it's used instead).
//   - She turns to look at you when you come close (GDD 6.5).
//   - Press F (Interact) nearby to talk: opens ScribeDialogue.
//   - 1 Dec: the first time you wake in the Cell she talks to you on her own (intro + lessons offer).
//   - 4 Dec: she walks around her room and the hall (walkAreas), pausing now and then. She stops and
//     turns to you when you come close. Uses the scene's NavMesh, or builds one around her walk areas.
//     5 Dec: her model is rigged now (Make Scribe (Animated)); the Animator's "Speed" plays the player's
//     walk/idle. The little sway is only used if her model has no Animator.
//     She walks through the middle of the room/hall (not along the walls) and sometimes stops to look at
//     the window or the bookshelves (objects named Window, Shelf, Cupboard or Book in her walk areas).
// 14 Dec (Tala): the prompt says "Talk to Morgana". After a win, talking to her opens her ending (ScribeDialogue.OpenEnding).

using HollowTower.Core;
using HollowTower.Player;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HollowTower.Scribe
{
    public class ScribeNPC : MonoBehaviour
    {
        public float talkDistance = 3f;
        public float lookDistance = 6f;

        [Header("Walking around (4 Dec)")]
        public bool wander = true;
        public float walkSpeed = 1.2f;
        [Tooltip("Seconds she stands still at each spot (min, max).")]
        public Vector2 pauseTime = new Vector2(3f, 8f);
        [Tooltip("Where she picks spots to walk to (x = left edge, y = bottom edge in world Z, width, depth). " +
                 "Default: her room and the long hall of Tala's Cell (4 Dec layout).")]
        public Rect[] walkAreas = { new Rect(-42.5f, -90.5f, 21.5f, 21.5f), new Rect(-18f, -118f, 17f, 82f) };

        private NavMeshAgent agent;
        private Transform visual;
        private float nextMoveTime;
        private float walkPhase;
        private Animator anim;
        private Vector3 visualPos;
        private readonly System.Collections.Generic.List<(Vector3 stand, Vector3 look)> spots = new System.Collections.Generic.List<(Vector3, Vector3)>();
        private Vector3? finalTarget;
        private Vector3? lookAtWhenThere;
        private Quaternion visualRot;

        private Transform player;
        private Transform body;
        private Light bookLight;
        private Text prompt;
        private Canvas promptCanvas;
        private Quaternion restRotation;
        private bool introChecked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Spawn();
        }

        private static void OnSceneLoaded(Scene s, LoadSceneMode m) => Spawn();

        private static void Spawn()
        {
            if (FindAnyObjectByType<ScribeNPC>() != null) return;
            Transform spot = null;
            foreach (var t in FindObjectsByType<Transform>())
                if (t.name.StartsWith("ScribeSpot")) { spot = t; break; }
            if (spot == null) return;
            spot.gameObject.AddComponent<ScribeNPC>();
        }

        private void Start()
        {
            var p = FindAnyObjectByType<PlayerController>();
            player = p != null ? p.transform : null;

            bool hasModel = GetComponentInChildren<Renderer>() != null;
            if (!hasModel)
            {
                // Her model (Hollow Tower > Make Scribe Model puts it in Resources/ScribeModel).
                var prefab = Resources.Load<GameObject>("ScribeModel");
                if (prefab != null)
                {
                    var m = Instantiate(prefab, transform);
                    m.name = "ScribeModel";
                    m.transform.localPosition = Vector3.zero;
                    m.transform.localRotation = Quaternion.identity;
                    hasModel = true;
                }
            }
            body = hasModel ? transform : BuildPlaceholder();
            restRotation = body.rotation;
            if (GetComponent<Collider>() == null)
            {
                var col = gameObject.AddComponent<CapsuleCollider>();
                col.center = new Vector3(0, 1f, 0);
                col.height = 2f;
                col.radius = 0.5f;
            }
            BuildPrompt();
            visual = transform.childCount > 0 ? transform.GetChild(0) : null;
            if (visual != null) { visualPos = visual.localPosition; visualRot = visual.localRotation; }
            anim = GetComponentInChildren<Animator>();
            if (anim != null && anim.runtimeAnimatorController == null) anim = null;
            SetUpWalking();
        }

        // ---------- walking around ----------

        private void SetUpWalking()
        {
            if (!wander || walkAreas == null || walkAreas.Length == 0) return;
            if (!NavMesh.SamplePosition(transform.position, out var hit, 2f, NavMesh.AllAreas))
            {
                BuildWalkNavMesh();
                if (!NavMesh.SamplePosition(transform.position, out hit, 2f, NavMesh.AllAreas))
                {
                    Debug.LogWarning("[Hollow Tower] The Scribe can't walk here (no floor found for a NavMesh); she stays put.");
                    wander = false;
                    return;
                }
            }
            agent = gameObject.AddComponent<NavMeshAgent>();
            agent.radius = 0.4f;
            agent.height = 1.9f;
            agent.speed = walkSpeed;
            agent.acceleration = 3f;
            agent.angularSpeed = 200f;
            agent.stoppingDistance = 0.3f;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;
            agent.Warp(hit.position);
            nextMoveTime = Time.time + Random.Range(pauseTime.x, pauseTime.y);
            FindSpots();
        }

        /// <summary>No NavMesh in the scene: build one from the floor colliders around her walk areas.</summary>
        private void BuildWalkNavMesh()
        {
            var area = walkAreas[0];
            foreach (var r in walkAreas)
            {
                area.xMin = Mathf.Min(area.xMin, r.xMin); area.yMin = Mathf.Min(area.yMin, r.yMin);
                area.xMax = Mathf.Max(area.xMax, r.xMax); area.yMax = Mathf.Max(area.yMax, r.yMax);
            }
            var go = new GameObject("Scribe Walk NavMesh");
            go.transform.position = new Vector3(area.center.x, transform.position.y + 2f, area.center.y);
            var surface = go.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Volume;
            surface.center = Vector3.zero;
            surface.size = new Vector3(area.width + 6f, 10f, area.height + 6f);
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.layerMask = ~(1 << 2); // not the player (Ignore Raycast)
            var own = GetComponent<Collider>();
            if (own != null) own.enabled = false; // don't cut a hole where she stands
            surface.BuildNavMesh();
            if (own != null) own.enabled = true;
        }

        /// <summary>Places she likes to stop at: in front of windows and bookshelves inside her walk areas.</summary>
        private void FindSpots()
        {
            spots.Clear();
            foreach (var t in FindObjectsByType<Transform>())
            {
                string n = t.name;
                if (!(n.Contains("Window") || n.Contains("Shelf") || n.Contains("Cupboard") || n.StartsWith("Book"))) continue;
                if (t.parent != null && (t.parent.name.Contains("Window") || t.parent.name.Contains("Shelf") || t.parent.name.Contains("Cupboard"))) continue;
                Vector3 p = t.position;
                int area = AreaOf(p, 1.5f);
                if (area < 0) continue;
                Vector3 centre = AreaCentre(area, p);
                Vector3 dir = centre - p; dir.y = 0f;
                if (dir.sqrMagnitude < 0.01f) continue;
                Vector3 stand = new Vector3(p.x, transform.position.y, p.z) + dir.normalized * 1.6f;
                if (!NavMesh.SamplePosition(stand, out var hit, 1.2f, NavMesh.AllAreas)) continue;
                spots.Add((hit.position, new Vector3(p.x, hit.position.y, p.z)));
            }
        }

        private int AreaOf(Vector3 p, float margin)
        {
            for (int i = 0; i < walkAreas.Length; i++)
            {
                var r = walkAreas[i];
                if (p.x > r.xMin - margin && p.x < r.xMax + margin && p.z > r.yMin - margin && p.z < r.yMax + margin) return i;
            }
            return -1;
        }

        /// <summary>The middle of an area; for long areas (the hall) the middle line at the given point.</summary>
        private Vector3 AreaCentre(int i, Vector3 near)
        {
            var r = walkAreas[i];
            float y = transform.position.y;
            if (r.height > r.width * 2f) return new Vector3(r.center.x, y, Mathf.Clamp(near.z, r.yMin + 2f, r.yMax - 2f));
            if (r.width > r.height * 2f) return new Vector3(Mathf.Clamp(near.x, r.xMin + 2f, r.xMax - 2f), y, r.center.y);
            return new Vector3(r.center.x, y, r.center.y);
        }

        private bool GoTo(Vector3 p)
        {
            if (!NavMesh.SamplePosition(p, out var hit, 1.5f, NavMesh.AllAreas)) return false;
            var path = new NavMeshPath();
            if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) return false;
            agent.SetPath(path);
            return true;
        }

        private void PickNextSpot()
        {
            lookAtWhenThere = null;
            for (int tries = 0; tries < 12; tries++)
            {
                Vector3 target;
                Vector3? look = null;
                if (spots.Count > 0 && Random.value < 0.5f)
                {
                    var s = spots[Random.Range(0, spots.Count)];
                    target = s.stand; look = s.look;
                }
                else
                {
                    // somewhere in the middle part of an area, not by the walls
                    var r = walkAreas[Random.Range(0, walkAreas.Length)];
                    float mx = r.width * 0.25f, mz = r.height * 0.25f;
                    if (r.height > r.width * 2f) mz = 2f;
                    target = new Vector3(Random.Range(r.xMin + mx, r.xMax - mx), transform.position.y, Random.Range(r.yMin + mz, r.yMax - mz));
                }
                // walk through the middle: first to the centre line of the area she is going to
                int ta = AreaOf(target, 1.5f);
                Vector3 mid = ta >= 0 ? AreaCentre(ta, (transform.position + target) * 0.5f) : target;
                bool viaMiddle = (mid - transform.position).sqrMagnitude > 4f && (mid - target).sqrMagnitude > 4f;
                if (viaMiddle ? GoTo(mid) : GoTo(target))
                {
                    finalTarget = viaMiddle ? target : (Vector3?)null;
                    lookAtWhenThere = look;
                    return;
                }
            }
        }

        /// <summary>Returns true while she is walking (then she faces where she goes).</summary>
        private bool UpdateWalking(bool playerClose)
        {
            if (agent == null || !agent.isOnNavMesh) return false;
            bool hold = playerClose || GameInput.MenuOpen;
            agent.isStopped = hold;
            agent.updateRotation = !hold;
            bool moving = !hold && agent.velocity.sqrMagnitude > 0.04f;
            if (!hold && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.05f)
            {
                if (finalTarget.HasValue)
                {
                    // reached the middle point: carry on to the real spot without stopping
                    var t = finalTarget.Value; finalTarget = null;
                    if (GoTo(t)) return moving;
                }
                if (nextMoveTime < 0f)
                {
                    bool looking = lookAtWhenThere.HasValue;
                    nextMoveTime = Time.time + Random.Range(pauseTime.x, pauseTime.y) * (looking ? 1.6f : 1f);
                    if (looking)
                    {
                        Vector3 d = lookAtWhenThere.Value - transform.position; d.y = 0f;
                        if (d.sqrMagnitude > 0.01f) restRotation = Quaternion.LookRotation(d);
                        lookAtWhenThere = null;
                    }
                }
                else if (Time.time >= nextMoveTime) { nextMoveTime = -1f; PickNextSpot(); }
            }
            if (hold && nextMoveTime >= 0f) nextMoveTime = Mathf.Max(nextMoveTime, Time.time + 1.5f); // linger after a chat

            if (anim != null)
                anim.SetFloat("Speed", moving ? agent.velocity.magnitude : 0f, 0.15f, Time.deltaTime);
            // No Animator: a small bob and sway so she doesn't glide.
            else if (visual != null)
            {
                walkPhase = moving ? walkPhase + Time.deltaTime * walkSpeed * 5.5f : Mathf.MoveTowards(walkPhase, Mathf.Round(walkPhase / Mathf.PI) * Mathf.PI, Time.deltaTime * 4f);
                visual.localPosition = visualPos + new Vector3(0f, Mathf.Abs(Mathf.Sin(walkPhase)) * 0.04f, 0f);
                visual.localRotation = visualRot * Quaternion.Euler(0f, 0f, Mathf.Sin(walkPhase) * 2f);
            }
            if (moving) restRotation = transform.rotation;
            return moving;
        }

        /// <summary>Hooded figure + floating glowing book, until there's a real model.</summary>
        private Transform BuildPlaceholder()
        {
            var root = new GameObject("ScribePlaceholder").transform;
            root.SetParent(transform, false);

            var robe = Mat(new Color(0.18f, 0.08f, 0.2f), Color.black);
            var glow = Mat(new Color(0.3f, 0.9f, 0.8f), new Color(0.2f, 1.2f, 1.0f));

            var bodyGo = Prim(PrimitiveType.Capsule, root, new Vector3(0, 0.9f, 0), new Vector3(0.8f, 0.9f, 0.8f), robe);
            var hood = Prim(PrimitiveType.Sphere, root, new Vector3(0, 1.85f, 0.02f), new Vector3(0.55f, 0.6f, 0.6f), robe);
            var face = Prim(PrimitiveType.Sphere, root, new Vector3(0, 1.82f, 0.2f), new Vector3(0.32f, 0.32f, 0.2f), Mat(new Color(0.05f, 0.03f, 0.06f), Color.black));
            var book = Prim(PrimitiveType.Cube, root, new Vector3(0, 1.15f, 0.55f), new Vector3(0.55f, 0.06f, 0.4f), glow);
            book.transform.localRotation = Quaternion.Euler(-25f, 0, 0);
            book.AddComponent<Bob>();

            var lightGo = new GameObject("BookLight");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0, 1.4f, 0.6f);
            bookLight = lightGo.AddComponent<Light>();
            bookLight.type = LightType.Point;
            bookLight.color = new Color(0.3f, 0.95f, 0.85f);
            bookLight.range = 4f;
            bookLight.intensity = 2f;
            return root;
        }

        private static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static Material Mat(Color color, Color emission)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(shader != null ? shader : Shader.Find("Standard")) { color = color };
            if (emission != Color.black)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission);
            }
            return m;
        }

        private void BuildPrompt()
        {
            promptCanvas = HollowTower.UI.UIFactory.CreateCanvas("ScribePrompt", 15);
            promptCanvas.transform.SetParent(transform, false);
            prompt = HollowTower.UI.UIFactory.Label(promptCanvas.transform, "F   Talk to Morgana", 30, HollowTower.UI.UIFactory.Theme.text);
            prompt.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.9f);
            var rt = prompt.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0, 230);
            rt.sizeDelta = new Vector2(600, 50);
            prompt.enabled = false;
        }

        private void Update()
        {
            if (player == null)
            {
                var p = FindAnyObjectByType<PlayerController>();
                if (p == null) return;
                player = p.transform;
            }

            // First time in the Cell: she speaks first and tells you where you are.
            if (!introChecked && Time.timeSinceLevelLoad > 1.2f && !HollowTower.UI.LoadingScreen.Busy && !GameInput.MenuOpen)
            {
                introChecked = true;
                bool inRun = HollowTower.Run.RunManager.Exists && HollowTower.Run.RunManager.Instance.InRun;
                if (!SaveSystem.Data.introDone && !inRun) ScribeDialogue.OpenIntro();
            }

            Vector3 to = player.position - transform.position;
            to.y = 0f;
            float dist = to.magnitude;

            bool walking = UpdateWalking(dist < lookDistance * 0.6f);

            // She looks up from her book and turns to you when you come close.
            if (!walking)
            {
            Quaternion target = dist < lookDistance && to.sqrMagnitude > 0.01f ? Quaternion.LookRotation(to) : restRotation;
            body.rotation = Quaternion.Slerp(body.rotation, target, 1f - Mathf.Exp(-4f * Time.deltaTime));
            }
            if (bookLight != null) bookLight.intensity = Mathf.Lerp(bookLight.intensity, dist < lookDistance ? 3f : 1.5f, Time.deltaTime * 3f);

            bool near = dist < talkDistance;
            prompt.enabled = near && !GameInput.MenuOpen;
            if (near && !GameInput.MenuOpen && GameInput.Interact.WasPressedThisFrame())
            {
                if (SaveSystem.Data.endingPending) ScribeDialogue.OpenEnding();
                else ScribeDialogue.Open();
            }
        }

        /// <summary>Gentle floating for the book.</summary>
        private class Bob : MonoBehaviour
        {
            private Vector3 start;
            private void Start() => start = transform.localPosition;
            private void Update() => transform.localPosition = start + Vector3.up * Mathf.Sin(Time.time * 1.5f) * 0.05f;
        }
    }
}
