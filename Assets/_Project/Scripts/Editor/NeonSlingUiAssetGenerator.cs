using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace NeonSling.Editor
{
    /// <summary>
    /// Generates Phase 4 Mobile 9:16 UI assets:
    /// - TMP_FontAsset from any .ttf/.otf placed in Assets/_Project/Fonts/ (safe fallback to LiberationSans SDF).
    /// - Crisp anti-aliased 9-slice UI sprites (card, pill badge, 3D push-button, glow border, bar track/fill)
    ///   in Assets/_Project/Sprites/UI/ with exact TextureImporter.spriteBorder slices.
    /// </summary>
    public static class NeonSlingUiAssetGenerator
    {
        public const string FontsDir = "Assets/_Project/Fonts";
        public const string GeneratedFontAssetPath = FontsDir + "/NeonSling_SDF.asset";
        public const string FallbackFontAssetPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        public const string UiSpritesDir = "Assets/_Project/Sprites/UI";
        public const string CardRoundedPath = UiSpritesDir + "/ui_card_rounded.png";
        public const string PillBadgePath = UiSpritesDir + "/ui_pill_badge.png";
        public const string Button3DPath = UiSpritesDir + "/ui_button_3d.png";
        public const string GlowBorderPath = UiSpritesDir + "/ui_glow_border.png";
        public const string PillBorderPath = UiSpritesDir + "/ui_pill_border.png";
        public const string BarTrackPath = UiSpritesDir + "/ui_bar_track.png";
        public const string BarFillPath = UiSpritesDir + "/ui_bar_fill.png";

        public readonly struct UiSpriteSet
        {
            public readonly Sprite CardRounded;
            public readonly Sprite PillBadge;
            public readonly Sprite Button3D;
            public readonly Sprite GlowBorder;
            public readonly Sprite PillBorder;
            public readonly Sprite BarTrack;
            public readonly Sprite BarFill;

            public UiSpriteSet(
                Sprite cardRounded,
                Sprite pillBadge,
                Sprite button3D,
                Sprite glowBorder,
                Sprite pillBorder,
                Sprite barTrack,
                Sprite barFill)
            {
                CardRounded = cardRounded;
                PillBadge = pillBadge;
                Button3D = button3D;
                GlowBorder = glowBorder;
                PillBorder = pillBorder;
                BarTrack = barTrack;
                BarFill = barFill;
            }
        }

        [MenuItem("Tools/NeonSling/Generate Phase 4 UI Assets (Font & 9-Slice Sprites)")]
        public static void GenerateAllAssetsMenu()
        {
            EnsureDirectories();
            TMP_FontAsset font = EnsureTmpFontAsset();
            UiSpriteSet sprites = EnsureUiSprites(forceRegenerate: true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[NeonSling] Phase 4 UI Assets ready. Font={(font != null ? font.name : "null")}, Card={(sprites.CardRounded != null)}, Btn3D={(sprites.Button3D != null)}");
        }

        public static void EnsureDirectories()
        {
            EnsureAssetFolder("Assets/_Project", "Fonts");
            EnsureAssetFolder("Assets/_Project/Sprites", "UI");
            EnsureAssetFolder("Assets/_Project/Prefabs", "UI");
        }

        public static TMP_FontAsset EnsureTmpFontAsset()
        {
            EnsureAssetFolder("Assets/_Project", "Fonts");

            string sourceFontPath = FindFirstTrueTypeFontInFolder(FontsDir);
            if (!string.IsNullOrEmpty(sourceFontPath))
            {
                TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(GeneratedFontAssetPath);
                Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(sourceFontPath);

                if (existing != null && sourceFont != null && existing.sourceFontFile == sourceFont)
                {
                    return existing;
                }

                if (sourceFont != null)
                {
                    TMP_FontAsset created = TMP_FontAsset.CreateFontAsset(
                        sourceFont,
                        90,
                        9,
                        GlyphRenderMode.SDFAA,
                        1024,
                        1024,
                        AtlasPopulationMode.Dynamic);

                    if (created != null)
                    {
                        created.name = "NeonSling_SDF";
                        if (existing != null)
                        {
                            AssetDatabase.DeleteAsset(GeneratedFontAssetPath);
                        }

                        AssetDatabase.CreateAsset(created, GeneratedFontAssetPath);
                        if (created.atlasTexture != null)
                        {
                            created.atlasTexture.name = "NeonSling_SDF Atlas";
                            AssetDatabase.AddObjectToAsset(created.atlasTexture, created);
                        }
                        if (created.material != null)
                        {
                            created.material.name = "NeonSling_SDF Material";
                            AssetDatabase.AddObjectToAsset(created.material, created);
                        }

                        EditorUtility.SetDirty(created);
                        AssetDatabase.SaveAssets();
                        Debug.Log($"[NeonSling] Created TMP_FontAsset from {sourceFontPath} -> {GeneratedFontAssetPath}");
                        return created;
                    }
                }
            }

            // Safe fallback when no custom .ttf/.otf exists yet in Assets/_Project/Fonts/
            TMP_FontAsset fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackFontAssetPath);
            if (fallback != null) return fallback;
            return TMP_Settings.defaultFontAsset;
        }

        public static UiSpriteSet EnsureUiSprites(bool forceRegenerate = false)
        {
            EnsureAssetFolder("Assets/_Project/Sprites", "UI");

            Sprite card = EnsureSprite(CardRoundedPath, 128, 128, new Vector4(22, 22, 22, 22), DrawCardRounded, forceRegenerate);
            Sprite pill = EnsureSprite(PillBadgePath, 128, 64, new Vector4(32, 0, 32, 0), DrawPillBadge, forceRegenerate);
            Sprite btn3d = EnsureSprite(Button3DPath, 128, 128, new Vector4(26, 30, 26, 26), DrawButton3D, forceRegenerate);
            Sprite glow = EnsureSprite(GlowBorderPath, 128, 128, new Vector4(22, 22, 22, 22), DrawGlowBorder, forceRegenerate);
            Sprite pillBorder = EnsureSprite(PillBorderPath, 128, 64, new Vector4(32, 6, 32, 6), DrawPillBorder, forceRegenerate);
            Sprite track = EnsureSprite(BarTrackPath, 128, 64, new Vector4(14, 14, 14, 14), DrawBarTrack, forceRegenerate);
            Sprite fill = EnsureSprite(BarFillPath, 512, 64, new Vector4(12, 12, 12, 12), DrawBarFill, forceRegenerate);

            return new UiSpriteSet(card, pill, btn3d, glow, pillBorder, track, fill);
        }

        private static string FindFirstTrueTypeFontInFolder(string folderPath)
        {
            if (!Directory.Exists(folderPath)) return null;

            string[] ttfFiles = Directory.GetFiles(folderPath, "*.ttf", SearchOption.AllDirectories);
            if (ttfFiles.Length > 0)
            {
                return ttfFiles[0].Replace('\\', '/');
            }

            string[] otfFiles = Directory.GetFiles(folderPath, "*.otf", SearchOption.AllDirectories);
            if (otfFiles.Length > 0)
            {
                return otfFiles[0].Replace('\\', '/');
            }

            return null;
        }

        private static Sprite EnsureSprite(
            string assetPath,
            int width,
            int height,
            Vector4 border,
            Func<int, int, Color[]> pixelGenerator,
            bool forceRegenerate = false)
        {
            if (forceRegenerate || !File.Exists(assetPath))
            {
                var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
                tex.SetPixels(pixelGenerator(width, height));
                tex.Apply();
                byte[] png = tex.EncodeToPNG();
                UnityEngine.Object.DestroyImmediate(tex);

                string dir = Path.GetDirectoryName(assetPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.WriteAllBytes(assetPath, png);
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);

                bool needsReimport =
                    importer.textureType != TextureImporterType.Sprite ||
                    importer.spriteImportMode != SpriteImportMode.Single ||
                    !importer.alphaIsTransparency ||
                    importer.mipmapEnabled ||
                    importer.textureCompression != TextureImporterCompression.Uncompressed ||
                    settings.spriteMeshType != SpriteMeshType.FullRect ||
                    Mathf.Abs(importer.spritePixelsPerUnit - 100f) > 0.01f ||
                    (importer.spriteBorder - border).sqrMagnitude > 0.01f;

                if (needsReimport)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.spritePixelsPerUnit = 100f;
                    importer.spriteBorder = border;

                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    settings.spriteAlignment = (int)SpriteAlignment.Center;
                    settings.spritePivot = new Vector2(0.5f, 0.5f);
                    importer.SetTextureSettings(settings);
                    importer.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        // Signed distance to a rounded box centered at origin with half-extents b and corner radius r.
        private static float SdRoundedBox(Vector2 p, Vector2 b, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x) - b.x + r, Mathf.Abs(p.y) - b.y + r);
            float outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude;
            float inside = Mathf.Min(Mathf.Max(q.x, q.y), 0f);
            return outside + inside - r;
        }

        private static Color[] DrawCardRounded(int w, int h)
        {
            var pixels = new Color[w * h];
            Vector2 half = new Vector2(w * 0.5f - 2f, h * 0.5f - 2f);
            const float radius = 18f;

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f);
                    float d = SdRoundedBox(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0.001f)
                    {
                        pixels[y * w + x] = Color.clear;
                        continue;
                    }

                    // Subtle top-to-bottom lighting gradient + crisp 2px inner rim so dark cards pop
                    float shade = Mathf.Lerp(0.92f, 1.0f, v);
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(d + 1.6f) / 1.8f);
                    float brightness = Mathf.Min(1f, shade + rim * 0.14f);
                    pixels[y * w + x] = new Color(brightness, brightness, brightness, alpha);
                }
            }

            return pixels;
        }

        private static Color[] DrawPillBadge(int w, int h)
        {
            var pixels = new Color[w * h];
            Vector2 half = new Vector2(w * 0.5f - 2f, h * 0.5f - 2f);
            float radius = half.y;

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f);
                    float d = SdRoundedBox(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0.001f)
                    {
                        pixels[y * w + x] = Color.clear;
                        continue;
                    }

                    float gloss = v > 0.55f ? Mathf.Lerp(0f, 0.08f, (v - 0.55f) / 0.45f) : 0f;
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(d + 1.5f) / 1.6f);
                    float b = Mathf.Min(1f, 0.94f + gloss + rim * 0.12f);
                    pixels[y * w + x] = new Color(b, b, b, alpha);
                }
            }

            return pixels;
        }

        private static Color[] DrawButton3D(int w, int h)
        {
            var pixels = new Color[w * h];
            const float radius = 20f;
            const float bevelThickness = 12f;

            Vector2 baseHalf = new Vector2(w * 0.5f - 2f, h * 0.5f - 2f);
            Vector2 faceHalf = new Vector2(w * 0.5f - 2f, (h - bevelThickness) * 0.5f - 2f);
            float faceCenterY = h * 0.5f + bevelThickness * 0.5f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 pBase = new Vector2(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f);
                    float dBase = SdRoundedBox(pBase, baseHalf, radius);
                    float baseAlpha = Mathf.Clamp01(0.5f - dBase);
                    if (baseAlpha <= 0.001f)
                    {
                        pixels[y * w + x] = Color.clear;
                        continue;
                    }

                    Vector2 pFace = new Vector2(x + 0.5f - w * 0.5f, y + 0.5f - faceCenterY);
                    float dFace = SdRoundedBox(pFace, faceHalf, radius - 1f);
                    float faceMask = Mathf.Clamp01(0.5f - dFace);

                    // Darkened thick 3D bottom lip (0.58 shade) + crisp top face with subtle top highlight
                    float faceV = Mathf.Clamp01((y - bevelThickness) / Mathf.Max(1f, h - bevelThickness));
                    float topHighlight = faceV > 0.82f ? Mathf.Lerp(0f, 0.14f, (faceV - 0.82f) / 0.18f) : 0f;
                    float faceShade = Mathf.Min(1f, Mathf.Lerp(0.90f, 1.0f, faceV) + topHighlight);
                    float lipShade = 0.56f;

                    float finalShade = Mathf.Lerp(lipShade, faceShade, faceMask);
                    pixels[y * w + x] = new Color(finalShade, finalShade, finalShade, baseAlpha);
                }
            }

            return pixels;
        }

        private static Color[] DrawGlowBorder(int w, int h)
        {
            // Razor-sharp 2px rounded-rect outline matching DrawCardRounded (half = w/2 - 2, radius = 18).
            // Zero thick blur bleed so modal headers/buttons and cards stay crisp and never touch the border.
            var pixels = new Color[w * h];
            Vector2 half = new Vector2(w * 0.5f - 2f, h * 0.5f - 2f);
            const float radius = 18f;
            const float halfStroke = 1.0f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f);
                    float d = SdRoundedBox(p, half, radius);
                    float distFromEdge = Mathf.Abs(d);

                    // Crisp 2px anti-aliased stroke
                    float alpha = Mathf.Clamp01(halfStroke + 0.5f - distFromEdge);

                    pixels[y * w + x] = alpha > 0.002f
                        ? new Color(1f, 1f, 1f, alpha)
                        : Color.clear;
                }
            }

            return pixels;
        }

        private static Color[] DrawPillBorder(int w, int h)
        {
            // Crisp 2.5px capsule outline matching DrawPillBadge / DrawBarTrack (128x64, radius = half.y).
            var pixels = new Color[w * h];
            Vector2 half = new Vector2(w * 0.5f - 2.5f, h * 0.5f - 2.5f);
            float radius = half.y;
            const float halfStroke = 1.25f;

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f);
                    float d = SdRoundedBox(p, half, radius);
                    float distFromEdge = Mathf.Abs(d);
                    float alpha = Mathf.Clamp01((halfStroke + 0.75f - distFromEdge) / 1.15f);

                    pixels[y * w + x] = alpha > 0.002f
                        ? new Color(1f, 1f, 1f, alpha)
                        : Color.clear;
                }
            }

            return pixels;
        }

        private static Color[] DrawBarTrack(int w, int h)
        {
            // Clean rounded rectangle (radius = 10px) so wide bars stay straight with uniform corners
            var pixels = new Color[w * h];
            Vector2 half = new Vector2(w * 0.5f - 2f, h * 0.5f - 2f);
            const float radius = 10f;

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f);
                    float d = SdRoundedBox(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0.001f)
                    {
                        pixels[y * w + x] = Color.clear;
                        continue;
                    }

                    // Recessed inner shadow at top
                    float innerShadow = v > 0.72f ? Mathf.Lerp(1f, 0.75f, (v - 0.72f) / 0.28f) : 1f;
                    float rim = Mathf.Clamp01(1f - Mathf.Abs(d + 1.8f) / 2f);
                    float shade = Mathf.Clamp01(innerShadow * 0.88f + rim * 0.16f);
                    pixels[y * w + x] = new Color(shade, shade, shade, alpha);
                }
            }

            return pixels;
        }

        private static Color[] DrawBarFill(int w, int h)
        {
            // Clean rounded rectangle (radius = 8px on 512x64) so Filled horizontal bar never stretches into a pointy oval
            var pixels = new Color[w * h];
            Vector2 half = new Vector2(w * 0.5f - 1f, h * 0.5f - 1f);
            const float radius = 8f;

            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                for (int x = 0; x < w; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f);
                    float d = SdRoundedBox(p, half, radius);
                    float alpha = Mathf.Clamp01(0.5f - d);
                    if (alpha <= 0.001f)
                    {
                        pixels[y * w + x] = Color.clear;
                        continue;
                    }

                    // Arcade glossy capsule fill
                    float gloss = v > 0.55f ? 1.0f : Mathf.Lerp(0.84f, 0.96f, v / 0.55f);
                    pixels[y * w + x] = new Color(gloss, gloss, gloss, alpha);
                }
            }

            return pixels;
        }

        private static void EnsureAssetFolder(string parent, string folderName)
        {
            string full = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }
    }
}
