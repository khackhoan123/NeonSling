using UnityEditor;
using UnityEngine;

namespace NeonSling.Editor
{
    /// <summary>
    /// Ensures all PNG assets under Assets/_Project/Sprites/Skins and Assets/_Project/Sprites/Icons
    /// are imported cleanly as Sprite (2D and UI), Single mode, AlphaIsTransparency = true, no mipmaps,
    /// with consistent world-space Pixels-Per-Unit sizing.
    /// </summary>
    public sealed class NeonSlingSpritePostprocessor : AssetPostprocessor
    {
        private const string SkinsPrefix = "Assets/_Project/Sprites/Skins/";
        private const string IconsPrefix = "Assets/_Project/Sprites/Icons/";
        private const string BackgroundPrefix = "Assets/_Project/Sprites/Background/";
        private const string WorldPrefix = "Assets/_Project/Sprites/World/";

        private void OnPreprocessTexture()
        {
            if (string.IsNullOrEmpty(assetPath)) return;

            bool isSkin = assetPath.StartsWith(SkinsPrefix, System.StringComparison.OrdinalIgnoreCase);
            bool isIcon = assetPath.StartsWith(IconsPrefix, System.StringComparison.OrdinalIgnoreCase);
            bool isBackground = assetPath.StartsWith(BackgroundPrefix, System.StringComparison.OrdinalIgnoreCase);
            bool isWorld = assetPath.StartsWith(WorldPrefix, System.StringComparison.OrdinalIgnoreCase);
            if (!isSkin && !isIcon && !isBackground && !isWorld) return;

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spritePivot = new Vector2(0.5f, 0.5f);
            importer.SetTextureSettings(settings);

            if (isSkin)
            {
                bool isBall = assetPath.IndexOf("/ball_", System.StringComparison.OrdinalIgnoreCase) >= 0;
                // Ball sprite 512px -> PPU 512 => 1.0 world unit diameter (matches CircleCollider2D radius 0.48)
                // Sling sprite 512px -> PPU 210 => ~2.44 world units wide for bold arcade Cyber Sling-Cannon presence
                importer.spritePixelsPerUnit = isBall ? 512f : 210f;
            }
            else if (isBackground)
            {
                // Widescreen parallax backdrops (e.g. 1344x768 -> PPU 64 => 21x12 world units)
                importer.spritePixelsPerUnit = 64f;
            }
            else if (isWorld)
            {
                // World obstacles & buffs (512px max dim -> PPU 512 => ~1.0 world unit base)
                importer.spritePixelsPerUnit = 512f;
            }
            else
            {
                // UI icons & coin token (256px -> PPU 256 => 1.0 world unit for world Coin prefab, crisp in UI)
                importer.spritePixelsPerUnit = 256f;
            }
        }
    }
}
