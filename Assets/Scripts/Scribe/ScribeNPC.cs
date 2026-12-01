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

using HollowTower.Core;
using HollowTower.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HollowTower.Scribe
{
    public class ScribeNPC : MonoBehaviour
    {
        public float talkDistance = 3f;
        public float lookDistance = 6f;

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
            prompt = HollowTower.UI.UIFactory.Label(promptCanvas.transform, "F   Talk to the Scribe", 30, HollowTower.UI.UIFactory.Theme.text);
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

            // She looks up from her book and turns to you when you come close.
            Quaternion target = dist < lookDistance && to.sqrMagnitude > 0.01f ? Quaternion.LookRotation(to) : restRotation;
            body.rotation = Quaternion.Slerp(body.rotation, target, 1f - Mathf.Exp(-4f * Time.deltaTime));
            if (bookLight != null) bookLight.intensity = Mathf.Lerp(bookLight.intensity, dist < lookDistance ? 3f : 1.5f, Time.deltaTime * 3f);

            bool near = dist < talkDistance;
            prompt.enabled = near && !GameInput.MenuOpen;
            if (near && !GameInput.MenuOpen && GameInput.Interact.WasPressedThisFrame())
                ScribeDialogue.Open();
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
