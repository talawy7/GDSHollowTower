// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// A small "F  Do something" line at the bottom of the screen, used by things you interact with in the
// Cell (the altar statue, the run book). Same look as the Scribe's "F  Talk to the Scribe".

using UnityEngine;
using UnityEngine.UI;

namespace HollowTower.Environment
{
    public class WorldPrompt
    {
        private readonly Text text;

        public WorldPrompt(Transform owner, string name, string line)
        {
            var canvas = HollowTower.UI.UIFactory.CreateCanvas(name, 15);
            canvas.transform.SetParent(owner, false);
            text = HollowTower.UI.UIFactory.Label(canvas.transform, line, 30, HollowTower.UI.UIFactory.Theme.text);
            text.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.9f);
            var rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0, 230);
            rt.sizeDelta = new Vector2(700, 50);
            text.enabled = false;
        }

        public bool Visible { set { if (text != null) text.enabled = value; } }

        /// <summary>Flat distance from a point to the closest edge of everything this object draws.</summary>
        public static float DistanceToBounds(Transform obj, Vector3 point, out bool hasBounds)
        {
            hasBounds = false;
            var b = new Bounds();
            foreach (var r in obj.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer || r.GetComponentInParent<Canvas>() != null) continue;
                if (!hasBounds) { b = r.bounds; hasBounds = true; } else b.Encapsulate(r.bounds);
            }
            // 4 Dec: the statue object can be just its collider (the model is a separate object), so colliders count too.
            foreach (var col in obj.GetComponentsInChildren<Collider>())
            {
                if (col.isTrigger) continue;
                if (!hasBounds) { b = col.bounds; hasBounds = true; } else b.Encapsulate(col.bounds);
            }
            if (!hasBounds) return Vector3.Distance(obj.position, point);
            Vector3 p = new Vector3(point.x, b.center.y, point.z);
            Vector3 c = b.ClosestPoint(p);
            c.y = p.y;
            return Vector3.Distance(c, p);
        }
    }
}
