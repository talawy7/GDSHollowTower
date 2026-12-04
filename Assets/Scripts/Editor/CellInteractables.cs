// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Hollow Tower > Debug > Set Up Altar Statue And Run Book (Cell)   (4 Dec)
//   - Tala's statue "AngelShrineHi" becomes the Soul Altar: walk up to it and press F to spend Soul Ink.
//   - Tala's book on the lectern (Rostrum_Preset_01, on the star rug by the stairs) gets RunBook:
//     press F at it to climb the tower (start a run).
//   - The old RunStart light (walk into it to start a run) is switched off, not deleted.
// Everything goes through Undo. Press Ctrl+S after.

using HollowTower.Environment;
using HollowTower.Run;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class CellInteractables
    {
        [MenuItem("Hollow Tower/Debug/Set Up Altar Statue And Run Book (Cell)")]
        public static void SetUp()
        {
            var scene = EditorSceneManager.GetActiveScene();
            Undo.SetCurrentGroupName("Altar statue and run book");
            int group = Undo.GetCurrentGroup();
            string report = "";

            // 1. the statue
            GameObject statue = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "AngelShrineHi") { statue = root; break; }
            if (statue == null)
                foreach (var root in scene.GetRootGameObjects())
                    if (root.name.StartsWith("AngelShrine") || root.name.StartsWith("StatueShrine")) { statue = root; break; }
            if (statue != null)
            {
                if (statue.GetComponent<SoulAltarShrine>() == null) Undo.AddComponent<SoulAltarShrine>(statue);
                report += $"'{statue.name}' is now the Soul Altar (F). ";
            }
            else report += "No statue found (name it AngelShrineHi). ";

            // 2. the old run start light
            foreach (var root in scene.GetRootGameObjects())
                if (root.name.StartsWith("RunStart") && root.activeSelf)
                {
                    Undo.RecordObject(root, "Hide run start");
                    root.SetActive(false);
                    report += $"'{root.name}' switched off. ";
                }

            // 3. Tala's book on the lectern (Rostrum_Preset_01). Removes the extra lectern Claude added by mistake.
            foreach (var root in scene.GetRootGameObjects())
                if (root.name == "RunBook") { Undo.DestroyObjectImmediate(root); report += "Extra RunBook removed. "; }
            GameObject lectern = null;
            foreach (var t in Object.FindObjectsByType<Transform>())
                if (t.gameObject.scene == scene && t.name.StartsWith("Rostrum_Preset")) { lectern = t.gameObject; break; }
            if (lectern != null)
            {
                if (lectern.GetComponent<RunBook>() == null) Undo.AddComponent<RunBook>(lectern);
                Selection.activeGameObject = lectern;
                report += $"'{lectern.name}' (your book) now starts the run with F. ";
            }
            else report += "Couldn't find Rostrum_Preset_01 (the book). ";

            Undo.CollapseUndoOperations(group);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Hollow Tower] " + report + "Press Ctrl+S to keep it.");
        }
    }
}
