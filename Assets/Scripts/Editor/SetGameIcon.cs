// AI-assisted: Claude (Anthropic) wrote this script.
// Team changes: (none yet)
// 14 Dec (Tala: "this will be game icon"):
//   Hollow Tower > Set Game Icon
//   Sets Assets/Art/UI/Icon/GameIcon.png (the gold eight-point star, transparent background) up as an icon
//   (no compression, no mipmaps, alpha kept) and makes it the Default Icon in Project Settings > Player.
//   That is the icon of the built .exe, its window and the taskbar. No scene is changed.

using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace HollowTower.EditorTools
{
    public static class SetGameIcon
    {
        private const string IconPath = "Assets/Art/UI/Icon/GameIcon.png";

        [MenuItem("Hollow Tower/Set Game Icon")]
        public static void Run()
        {
            var importer = AssetImporter.GetAtPath(IconPath) as TextureImporter;
            if (importer == null) { Debug.Log("[Hollow Tower] Icon not found at " + IconPath); return; }

            importer.textureType = TextureImporterType.Default;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.isReadable = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { tex }, IconKind.Any);
            AssetDatabase.SaveAssets();
            Debug.Log("[Hollow Tower] Game icon set: " + IconPath);
        }
    }
}
