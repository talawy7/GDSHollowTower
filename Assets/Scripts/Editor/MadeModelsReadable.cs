// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// Turns on "Read/Write" for the models Claude added on 3 Dec. RuntimeNavMeshBaker builds the
// NavMesh from their meshes when a level starts, and Unity only allows that in a built game if
// the mesh can be read ("Source mesh ... does not allow read access").
// Runs by itself after scripts compile; does nothing once the setting is on.

using UnityEditor;

namespace HollowTower.EditorTools
{
    [InitializeOnLoad]
    public static class MadeModelsReadable
    {
        private static readonly string[] Models =
        {
            "Assets/Art/Environment/AngelShrineHi/AngelShrineHi.fbx",
            "Assets/Art/Environment/AngelShrine/AngelShrine.fbx",
            "Assets/Art/Environment/StatueShrine/StatueShrine.fbx",
            "Assets/Art/Environment/CarvedPanel/CarvedPanel.fbx",
            "Assets/Art/Characters/Witch/Witch.fbx",
            "Assets/Art/Characters/Yennefer/Yennefer.fbx",
        };

        static MadeModelsReadable()
        {
            EditorApplication.delayCall += Fix;
        }

        private static void Fix()
        {
            foreach (var path in Models)
            {
                if (AssetImporter.GetAtPath(path) is ModelImporter imp && !imp.isReadable)
                {
                    imp.isReadable = true;
                    imp.SaveAndReimport();
                    UnityEngine.Debug.Log("[Hollow Tower] Read/Write turned on for " + path);
                }
            }
        }
    }
}
