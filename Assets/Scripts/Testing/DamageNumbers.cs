// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
// Week 4: Claude made it follow the "Show damage numbers" setting.
// 18 Dec (Tala: "damage numbers"): rewritten look:
//   - the game font (EB Garamond from UITheme) with a dark outline, sized for the screen (same at any resolution)
//   - the colour of the element that hit (fire orange, ice blue, lightning purple-white); damage the witch takes
//     is red and smaller
//   - every number pops in (grows, then settles), floats up in a small arc and fades
//   - big hits (a quarter of the enemy's health or more) and killing blows are bigger, brighter and shake
//
// Floating damage numbers drawn with OnGUI. Creates itself the first time it's used.

using System.Collections.Generic;
using UnityEngine;

namespace HollowTower.Testing
{
    public class DamageNumbers : MonoBehaviour
    {
        private const float Lifetime = 0.9f;

        public enum Kind { Normal, Big, Player, Word }

        private struct Entry
        {
            public Vector3 world;
            public string text;
            public Color color;
            public float age, life, drift;
            public Kind kind;
        }

        private static DamageNumbers instance;
        private readonly List<Entry> entries = new List<Entry>();
        private GUIStyle style;

        private static DamageNumbers Instance
        {
            get
            {
                if (instance == null) instance = new GameObject("DamageNumbers").AddComponent<DamageNumbers>();
                return instance;
            }
        }

        public static void Show(Vector3 worldPos, float amount, Color color) => Show(worldPos, amount, color, Kind.Normal);

        /// <summary>A damage number. Kind.Big for big hits and killing blows, Kind.Player for damage the witch takes.</summary>
        public static void Show(Vector3 worldPos, float amount, Color color, Kind kind)
        {
            if (!HollowTower.Core.GameSettings.Current.showDamageNumbers) return;
            int n = Mathf.RoundToInt(amount);
            if (n <= 0) return;
            worldPos += new Vector3(Random.Range(-0.3f, 0.3f), 0f, Random.Range(-0.3f, 0.3f));
            Instance.entries.Add(new Entry
            {
                world = worldPos, text = n.ToString(), color = color, kind = kind,
                life = kind == Kind.Big ? Lifetime * 1.3f : Lifetime,
                drift = Random.Range(-1f, 1f),
            });
        }

        /// <summary>Floating word, e.g. "SHATTER!" for elemental reactions.</summary>
        public static void ShowText(Vector3 worldPos, string text, Color color)
        {
            Instance.entries.Add(new Entry
            {
                world = worldPos + Vector3.up * 0.8f, text = text, color = color, kind = Kind.Word,
                life = Lifetime * 1.6f, drift = 0f,
            });
        }

        private void Update()
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                var e = entries[i];
                e.age += Time.deltaTime;
                e.world += Vector3.up * Time.deltaTime * (e.kind == Kind.Word ? 1.2f : 1.6f);
                if (e.age >= e.life) entries.RemoveAt(i);
                else entries[i] = e;
            }
        }

        private void OnGUI()
        {
            if (HollowTower.Core.GameInput.MenuOpen) return; // don't draw over menus
            var cam = Camera.main;
            if (cam == null || entries.Count == 0) return;
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow };
                var theme = HollowTower.UI.UIFactory.Theme;
                if (theme != null && theme.font != null) { style.font = theme.font; style.fontStyle = FontStyle.Normal; }
            }
            float screen = Screen.height / 1080f;

            foreach (var e in entries)
            {
                Vector3 s = cam.WorldToScreenPoint(e.world);
                if (s.z < 0f) continue;
                float t = e.age / e.life;

                // pop: grow fast to 140 %, settle to 100 %, shrink a little at the end
                float pop = t < 0.12f ? Mathf.Lerp(0.5f, 1.4f, t / 0.12f)
                          : t < 0.3f ? Mathf.Lerp(1.4f, 1f, (t - 0.12f) / 0.18f)
                          : Mathf.Lerp(1f, 0.85f, (t - 0.3f) / 0.7f);
                float baseSize = e.kind == Kind.Big ? 40f : e.kind == Kind.Word ? 34f : e.kind == Kind.Player ? 24f : 28f;
                style.fontSize = Mathf.Max(8, Mathf.RoundToInt(baseSize * pop * screen));

                // small sideways arc, and a shake for big hits
                float x = s.x + e.drift * 40f * screen * Mathf.Sin(t * Mathf.PI * 0.5f);
                float y = Screen.height - s.y;
                if (e.kind == Kind.Big && t < 0.35f)
                {
                    x += Random.Range(-4f, 4f) * screen;
                    y += Random.Range(-3f, 3f) * screen;
                }

                float a = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
                var c = e.color;
                if (e.kind == Kind.Big) c = Color.Lerp(c, Color.white, 0.25f);
                var rect = new Rect(x - 200f, y - 40f, 400f, 80f);

                // dark outline (8 directions), then the number
                GUI.color = new Color(0.05f, 0.02f, 0.02f, a * 0.9f);
                float o = Mathf.Max(1f, 2f * screen);
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                        if (dx != 0 || dy != 0)
                            GUI.Label(new Rect(rect.x + dx * o, rect.y + dy * o, rect.width, rect.height), e.text, style);
                GUI.color = new Color(c.r, c.g, c.b, a);
                GUI.Label(rect, e.text, style);
            }
            GUI.color = Color.white;
        }
    }
}
