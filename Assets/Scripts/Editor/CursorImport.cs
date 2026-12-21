// AI-assisted: Claude (Anthropic) wrote the first version of this script.
// Team changes: (none yet)
//
// 21 Dec (Tala: "I want to add a mouse cursor"): every image in Assets/Resources/UI/Cursors is imported as a
// Cursor texture (readable, no mipmaps, no compression, clamped), which Cursor.SetCursor needs.

using UnityEditor;

namespace HollowTower.EditorTools
{
    public class CursorImport : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Resources/UI/Cursors/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.textureType = TextureImporterType.Cursor;
            ti.isReadable = true;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            ti.filterMode = UnityEngine.FilterMode.Bilinear;
        }
    }
}
