using UnityEditor;

namespace Tavern.EditorTools
{
    /// <summary>UI skin and icon textures: crisp, uncompressed, no mipmaps, clamped (needed for 9-slicing).</summary>
    public class UiImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/UI/")) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Default;
            t.mipmapEnabled = false;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.wrapMode = UnityEngine.TextureWrapMode.Clamp;
            t.filterMode = UnityEngine.FilterMode.Bilinear;
            t.alphaIsTransparency = true;
            t.npotScale = TextureImporterNPOTScale.None;
            t.isReadable = false;
        }
    }
}
