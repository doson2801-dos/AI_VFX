using UnityEditor;
using UnityEngine;

namespace SlotFive.Editor
{
    /// <summary>Import settings for the forest walk art (Resources/SlotFive/Forest, tools/slotfive_ui/forest_art.py):
    /// T_SF_ForestLoop is a repeating texture for the scrolling RawImage, everything else a single sprite.</summary>
    public sealed class ForestArtImport : AssetPostprocessor
    {
        const string Dir = "Assets/SlotFive/Resources/SlotFive/Forest/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Dir)) return;
            var imp = (TextureImporter)assetImporter;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.maxTextureSize = 2048;
            if (assetPath.EndsWith("T_SF_ForestLoop.png"))
            {
                imp.textureType = TextureImporterType.Default;
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.filterMode = FilterMode.Bilinear;
            }
            else
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.wrapMode = TextureWrapMode.Clamp;
            }
        }
    }
}
