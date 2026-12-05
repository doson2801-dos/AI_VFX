using UnityEditor;
using UnityEngine;

namespace SlotFive.Editor
{
    /// <summary>Import settings for the forest walk art (Resources/SlotFive/Forest, tools/slotfive_ui/forest_art.py):
    /// T_SF_ForestLoop is a repeating texture for the scrolling RawImage, everything else a single sprite. Also the gear tier art
    /// of Resources/SlotFive/Meta (Gear/ icons, stone / recipe icons, gold slot frame): single sprites, no mipmaps.</summary>
    public sealed class ForestArtImport : AssetPostprocessor
    {
        const string Dir = "Assets/SlotFive/Resources/SlotFive/Forest/";
        const string HudDir = "Assets/SlotFive/Resources/SlotFive/Hud/";   // status HUD v3 pills (tools/slotfive_ui/hud_bars.py)

        // gear tier art (Docs/UI/gear-tier-art, plan_2026-12-05_todo.md 5 + 6): 90 icons in Meta/Gear, stone / recipe icons, gold slot
        const string MetaDir = "Assets/SlotFive/Resources/SlotFive/Meta/";
        static readonly string[] MetaNew = { "T_SF_Icon_Stone", "T_SF_Icon_Recipe", "T_SF_Slot_R4_Gold" };

        static bool IsGearTierArt(string path)
        {
            if (path.StartsWith(MetaDir + "Gear/")) return true;
            if (!path.StartsWith(MetaDir)) return false;
            foreach (var n in MetaNew) if (path.Contains(n)) return true;
            return false;
        }

        void OnPreprocessTexture()
        {
            if (IsGearTierArt(assetPath))
            {
                var g = (TextureImporter)assetImporter;
                g.textureType = TextureImporterType.Sprite;
                g.spriteImportMode = SpriteImportMode.Single;
                g.mipmapEnabled = false;
                g.alphaIsTransparency = true;
                g.npotScale = TextureImporterNPOTScale.None;
                g.wrapMode = TextureWrapMode.Clamp;
                g.maxTextureSize = 256;
                return;
            }
            if (assetPath.StartsWith(HudDir))
            {
                var h = (TextureImporter)assetImporter;
                h.textureType = TextureImporterType.Sprite;
                h.spriteImportMode = SpriteImportMode.Single;
                h.mipmapEnabled = false;
                h.alphaIsTransparency = true;
                h.textureCompression = TextureImporterCompression.Uncompressed;
                h.npotScale = TextureImporterNPOTScale.None;
                // pills stretch: round ends kept as 9-slice borders (half the height)
                if (assetPath.Contains("T_SF_Hud_Track")) h.spriteBorder = new Vector4(12, 0, 12, 0);
                else if (assetPath.Contains("T_SF_Hud_Depth")) h.spriteBorder = new Vector4(10, 0, 10, 0);
                else if (!assetPath.Contains("T_SF_Hud_Ring") && !assetPath.Contains("T_SF_Hud_Glow")) h.spriteBorder = new Vector4(9, 0, 9, 0);
                return;
            }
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
