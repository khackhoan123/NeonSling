using System.IO;
using UnityEditor;
using UnityEngine;

namespace NeonSling.Editor
{
    /// <summary>
    /// Generates seamless horizontally tileable 2D Cyberpunk Night Stadium parallax background sprites
    /// (bg_cyber_stadium_far.png & bg_cyber_stadium_mid.png) in Assets/_Project/Sprites/Background/.
    /// </summary>
    public static class NeonSlingBackgroundGenerator
    {
        public const string BackgroundDir = "Assets/_Project/Sprites/Background";
        public const string FarLayerPath = BackgroundDir + "/bg_cyber_stadium_far.png";
        public const string MidLayerPath = BackgroundDir + "/bg_cyber_stadium_mid.png";

        private const int TexWidth = 1536;
        private const int TexHeight = 864;

        public readonly struct BackgroundSpriteSet
        {
            public readonly Sprite Far;
            public readonly Sprite Mid;

            public BackgroundSpriteSet(Sprite far, Sprite mid)
            {
                Far = far;
                Mid = mid;
            }
        }

        [MenuItem("Tools/NeonSling/Generate Phase 4.5 Cyberpunk Stadium Backgrounds")]
        public static void GenerateBackgroundsMenu()
        {
            EnsureBackgroundSprites(forceRegenerate: true);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[NeonSling] Generated seamless Cyberpunk Night Stadium parallax backgrounds.");
        }

        public static BackgroundSpriteSet EnsureBackgroundSprites(bool forceRegenerate = false)
        {
            EnsureFolder("Assets/_Project/Sprites", "Background");

            Sprite far = EnsureBackgroundSprite(FarLayerPath, GenerateFarSkylinePixels, forceRegenerate);
            Sprite mid = EnsureBackgroundSprite(MidLayerPath, GenerateMidStadiumPixels, forceRegenerate);
            return new BackgroundSpriteSet(far, mid);
        }

        private static Sprite EnsureBackgroundSprite(
            string assetPath,
            System.Func<int, int, Color[]> generator,
            bool forceRegenerate)
        {
            if (forceRegenerate || !File.Exists(assetPath))
            {
                Color[] pixels = generator(TexWidth, TexHeight);
                var tex = new Texture2D(TexWidth, TexHeight, TextureFormat.RGBA32, false);
                tex.SetPixels(pixels);
                tex.Apply();
                byte[] png = tex.EncodeToPNG();
                Object.DestroyImmediate(tex);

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
                    Mathf.Abs(importer.spritePixelsPerUnit - 64f) > 0.01f;

                if (needsReimport)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.wrapMode = TextureWrapMode.Clamp;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.spritePixelsPerUnit = 64f;

                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    settings.spriteAlignment = (int)SpriteAlignment.Center;
                    settings.spritePivot = new Vector2(0.5f, 0.5f);
                    importer.SetTextureSettings(settings);
                    importer.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static Color[] GenerateFarSkylinePixels(int w, int h)
        {
            var pixels = new Color[w * h];

            // Deep cyberpunk navy/indigo sky palette (#060B18 -> #0F172A -> horizon haze)
            Color skyTop = new Color(0.024f, 0.043f, 0.094f, 1f);      // #060B18
            Color skyMid = new Color(0.043f, 0.075f, 0.165f, 1f);      // #0B132A
            Color skyHorizon = new Color(0.067f, 0.114f, 0.235f, 1f);  // #111D3C
            Color cyanGlow = new Color(0.06f, 0.58f, 0.88f, 1f);
            Color violetGlow = new Color(0.36f, 0.16f, 0.72f, 1f);

            // 1. Base sky gradient + dual horizon atmospheric glow (periodic in x for seamless wrap)
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                Color baseSky = v > 0.42f
                    ? Color.Lerp(skyMid, skyTop, Mathf.SmoothStep(0f, 1f, (v - 0.42f) / 0.58f))
                    : Color.Lerp(skyHorizon, skyMid, Mathf.SmoothStep(0f, 1f, v / 0.42f));

                float horizonBand = Mathf.Exp(-Mathf.Pow((v - 0.24f) / 0.14f, 2f));
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float angle = u * Mathf.PI * 2f;
                    float waveCyan = 0.5f + 0.5f * Mathf.Sin(angle * 2f + 0.6f);
                    float waveViolet = 0.5f + 0.5f * Mathf.Cos(angle * 1f - 0.4f);

                    Color c = baseSky;
                    c += cyanGlow * (horizonBand * (0.07f + 0.06f * waveCyan));
                    c += violetGlow * (horizonBand * (0.04f + 0.05f * waveViolet));
                    c.a = 1f;
                    pixels[y * w + x] = c;
                }
            }

            // 2. Subtle starry upper night sky (deterministic pseudo-random)
            uint seed = 0x51A7F00Du;
            for (int i = 0; i < 190; i++)
            {
                float sx = NextFloat(ref seed) * w;
                float sy = Mathf.Lerp(h * 0.42f, h * 0.97f, NextFloat(ref seed));
                float r = Mathf.Lerp(0.8f, 2.0f, NextFloat(ref seed));
                float alpha = Mathf.Lerp(0.18f, 0.58f, NextFloat(ref seed)) * Mathf.Clamp01((sy / h - 0.40f) / 0.35f);
                Color starColor = (i % 5 == 0)
                    ? new Color(0.55f, 0.90f, 1f, alpha)
                    : new Color(0.82f, 0.88f, 1f, alpha);
                AddSoftDotWrapped(pixels, w, h, sx, sy, r, starColor);
            }

            // 3. Distant atmospheric skyline layer (softer, taller silhouettes)
            Color farBuildingCol = new Color(0.055f, 0.090f, 0.185f, 1f);
            Color farRimCol = new Color(0.14f, 0.46f, 0.78f, 0.32f);
            DrawSkylineBand(pixels, w, h, 36, 0x10293847u, 0.18f, 0.44f, farBuildingCol, farRimCol, drawWindows: false);

            // 4. Distant curved cyber-stadium dome silhouette spanning periodic centers
            Color domeCol = new Color(0.042f, 0.070f, 0.145f, 1f);
            Color domeRim = new Color(0.12f, 0.76f, 0.96f, 0.55f);
            DrawStadiumDomeArch(pixels, w, h, w * 0.28f, h * 0.14f, w * 0.20f, h * 0.15f, domeCol, domeRim);
            DrawStadiumDomeArch(pixels, w, h, w * 0.78f, h * 0.13f, w * 0.17f, h * 0.13f, domeCol, new Color(0.55f, 0.32f, 0.96f, 0.45f));

            // 5. Closer cyberpunk city skyline with neon accent rooflines & delicate window grids
            Color nearBuildingCol = new Color(0.032f, 0.055f, 0.118f, 1f);
            Color nearRimCol = new Color(0.16f, 0.82f, 0.98f, 0.48f);
            DrawSkylineBand(pixels, w, h, 28, 0x77A1C3E5u, 0.12f, 0.35f, nearBuildingCol, nearRimCol, drawWindows: true);

            // 6. Subtle bottom depth fog so foreground & mid-layer read cleanly
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1);
                if (v > 0.24f) break;
                float fog = Mathf.SmoothStep(1f, 0f, v / 0.24f) * 0.55f;
                Color fogCol = new Color(0.035f, 0.062f, 0.135f, 1f);
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    pixels[row + x] = Color.Lerp(pixels[row + x], fogCol, fog);
                    pixels[row + x].a = 1f;
                }
            }

            return pixels;
        }

        private static Color[] GenerateMidStadiumPixels(int w, int h)
        {
            var pixels = new Color[w * h];
            // Clear transparent upper sky so far layer shows through cleanly!
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.clear;
            }

            // 1. Soft volumetric diagonal stadium floodlight beams from 3 evenly spaced towers
            float[] towerCenters = { w * 0.1667f, w * 0.5000f, w * 0.8333f };
            float towerTopY = h * 0.62f;
            float standTopY = h * 0.26f;

            for (int i = 0; i < towerCenters.Length; i++)
            {
                float cx = towerCenters[i];
                Color beamCol = (i == 1)
                    ? new Color(0.28f, 0.62f, 1.0f, 0.13f)
                    : new Color(0.14f, 0.86f, 0.98f, 0.13f);

                DrawVolumetricBeamWrapped(pixels, w, h, cx - 26f, towerTopY - 8f, cx - 210f, h * 0.02f, 24f, 170f, beamCol);
                DrawVolumetricBeamWrapped(pixels, w, h, cx + 26f, towerTopY - 8f, cx + 210f, h * 0.02f, 24f, 170f, beamCol);
            }

            // 2. Sweeping architectural stadium roof truss arches connecting towers
            Color trussDark = new Color(0.045f, 0.075f, 0.145f, 0.94f);
            Color trussNeon = new Color(0.10f, 0.78f, 0.98f, 0.52f);
            for (int i = 0; i < towerCenters.Length; i++)
            {
                float x0 = towerCenters[i];
                float x1 = x0 + w / 3f;
                DrawArchTrussWrapped(pixels, w, h, x0, x1, standTopY + 12f, h * 0.40f, 10f, trussDark, trussNeon);
            }

            // 3. 3 Cyber floodlight towers with angled lattice struts & glowing LED light banks
            Color steelDark = new Color(0.040f, 0.068f, 0.132f, 0.98f);
            Color steelMid = new Color(0.072f, 0.118f, 0.215f, 0.98f);
            Color ledCyan = new Color(0.45f, 0.95f, 1.0f, 0.95f);
            Color ledHalo = new Color(0.12f, 0.75f, 1.0f, 0.30f);

            for (int i = 0; i < towerCenters.Length; i++)
            {
                float cx = towerCenters[i];
                float baseW = 30f;
                float topW = 14f;

                // Left & right tapered pylon legs
                DrawThickLineWrapped(pixels, w, h, cx - baseW, standTopY - 20f, cx - topW, towerTopY, 6f, steelDark);
                DrawThickLineWrapped(pixels, w, h, cx + baseW, standTopY - 20f, cx + topW, towerTopY, 6f, steelDark);
                DrawThickLineWrapped(pixels, w, h, cx, standTopY - 20f, cx, towerTopY, 3f, steelMid);

                // Lattice cross-bracing
                const int steps = 6;
                for (int s = 0; s < steps; s++)
                {
                    float t0 = s / (float)steps;
                    float t1 = (s + 1) / (float)steps;
                    float y0 = Mathf.Lerp(standTopY, towerTopY - 24f, t0);
                    float y1 = Mathf.Lerp(standTopY, towerTopY - 24f, t1);
                    float w0 = Mathf.Lerp(baseW, topW, t0);
                    float w1 = Mathf.Lerp(baseW, topW, t1);

                    DrawThickLineWrapped(pixels, w, h, cx - w0, y0, cx + w1, y1, 2.2f, steelMid);
                    DrawThickLineWrapped(pixels, w, h, cx + w0, y0, cx - w1, y1, 2.2f, steelMid);
                }

                // Floodlight head housing
                FillRectWrapped(pixels, w, h, cx - 54f, towerTopY - 22f, cx + 54f, towerTopY + 24f, steelDark);
                FillRectWrapped(pixels, w, h, cx - 50f, towerTopY + 18f, cx + 50f, towerTopY + 23f, trussNeon);

                // Glowing LED lamp cells + soft halo
                AddSoftDotWrapped(pixels, w, h, cx, towerTopY, 68f, ledHalo);
                for (int row = 0; row < 2; row++)
                {
                    float ly = towerTopY - 8f + row * 14f;
                    for (int col = -2; col <= 2; col++)
                    {
                        float lx = cx + col * 18f;
                        FillRectWrapped(pixels, w, h, lx - 6f, ly - 4f, lx + 6f, ly + 4f, ledCyan);
                    }
                }
            }

            // 4. Lower stadium grandstand tier deck + neon perimeter LED ribbon (0..26% height)
            Color standBottom = new Color(0.025f, 0.044f, 0.092f, 0.98f);
            Color standTop = new Color(0.055f, 0.092f, 0.175f, 0.96f);
            for (int y = 0; y <= (int)standTopY + 4; y++)
            {
                float v = y / standTopY;
                int row = y * w;
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    // Subtle architectural tier ridge wave (periodic)
                    float ridge = standTopY - 8f + 10f * Mathf.Sin(u * Mathf.PI * 6f);
                    float mask = Mathf.Clamp01((ridge - y) * 0.5f + 0.5f);
                    if (mask <= 0.001f) continue;

                    Color c = Color.Lerp(standBottom, standTop, Mathf.Clamp01(v));

                    // Horizontal stadium seating tier striations
                    if (y < standTopY - 24f && (y % 18 < 3))
                    {
                        c = Color.Lerp(c, new Color(0.11f, 0.22f, 0.38f, 1f), 0.35f);
                    }

                    // Crisp glowing cyan LED ribbon near the upper fascia of the stands
                    float ribbonDist = Mathf.Abs(y - (standTopY - 26f));
                    if (ribbonDist < 6f)
                    {
                        float glow = Mathf.Clamp01(1f - ribbonDist / 6f);
                        float core = Mathf.Clamp01(1f - ribbonDist / 2.2f);
                        Color ribbon = new Color(0.12f, 0.85f, 1.0f, 1f);
                        c = Color.Lerp(c, ribbon, core * 0.72f + glow * 0.22f);
                    }

                    // Crisp top rim highlight along the undulating fascia
                    float rimDist = Mathf.Abs(y - ridge);
                    if (rimDist < 2.2f)
                    {
                        c = Color.Lerp(c, new Color(0.24f, 0.62f, 0.96f, 1f), (1f - rimDist / 2.2f) * 0.45f);
                    }

                    c.a = mask * 0.98f;
                    pixels[row + x] = BlendOver(pixels[row + x], c);
                }
            }

            // Vertical structural bay columns along the grandstand
            int bays = 18;
            float bayW = w / (float)bays;
            for (int b = 0; b < bays; b++)
            {
                float bx = b * bayW + bayW * 0.5f;
                FillRectWrapped(pixels, w, h, bx - 4f, 0f, bx + 4f, standTopY - 12f, new Color(0.03f, 0.055f, 0.115f, 0.72f));
            }

            return pixels;
        }

        private static void DrawSkylineBand(
            Color[] pixels,
            int w,
            int h,
            int count,
            uint seed,
            float minHeightFrac,
            float maxHeightFrac,
            Color bodyColor,
            Color rimColor,
            bool drawWindows)
        {
            float slotW = w / (float)count;
            for (int i = 0; i < count; i++)
            {
                float bx0 = i * slotW + NextFloat(ref seed) * (slotW * 0.12f);
                float bw = slotW * Mathf.Lerp(0.78f, 1.18f, NextFloat(ref seed));
                float bh = h * Mathf.Lerp(minHeightFrac, maxHeightFrac, NextFloat(ref seed));

                // Occasional tall cyber-spire
                bool isSpire = (i % 7 == 2);
                if (isSpire)
                {
                    bh = Mathf.Min(h * (maxHeightFrac + 0.12f), bh * 1.32f);
                }

                FillRectWrapped(pixels, w, h, bx0, 0f, bx0 + bw, bh, bodyColor);

                // Stepped upper crown
                if (NextFloat(ref seed) > 0.45f)
                {
                    float inset = bw * 0.18f;
                    float crownH = Mathf.Lerp(14f, 38f, NextFloat(ref seed));
                    FillRectWrapped(pixels, w, h, bx0 + inset, bh, bx0 + bw - inset, bh + crownH, bodyColor);
                    FillRectWrapped(pixels, w, h, bx0 + inset, bh + crownH - 2.5f, bx0 + bw - inset, bh + crownH, rimColor);

                    if (isSpire)
                    {
                        float cx = bx0 + bw * 0.5f;
                        FillRectWrapped(pixels, w, h, cx - 1.5f, bh + crownH, cx + 1.5f, bh + crownH + 42f, rimColor);
                        AddSoftDotWrapped(pixels, w, h, cx, bh + crownH + 42f, 6f, new Color(0.95f, 0.25f, 0.55f, 0.75f));
                    }
                }
                else
                {
                    // Subtle neon roofline strip
                    FillRectWrapped(pixels, w, h, bx0 + 2f, bh - 2.5f, bx0 + bw - 2f, bh, rimColor);
                }

                // Subtle cyber window matrix
                if (drawWindows)
                {
                    Color winCol = (i % 4 == 0)
                        ? new Color(0.62f, 0.35f, 0.98f, 0.38f)
                        : new Color(0.18f, 0.86f, 0.98f, 0.36f);

                    int cols = Mathf.Max(2, Mathf.FloorToInt((bw - 12f) / 10f));
                    int rows = Mathf.Max(2, Mathf.FloorToInt((bh - 36f) / 14f));
                    for (int r = 0; r < rows; r++)
                    {
                        if (NextFloat(ref seed) < 0.45f) continue;
                        float wy = 24f + r * 14f;
                        for (int c = 0; c < cols; c++)
                        {
                            if (NextFloat(ref seed) < 0.62f) continue;
                            float wx = bx0 + 7f + c * 10f;
                            FillRectWrapped(pixels, w, h, wx, wy, wx + 4f, wy + 5f, winCol);
                        }
                    }
                }
            }
        }

        private static void DrawStadiumDomeArch(
            Color[] pixels, int w, int h,
            float cx, float baseY, float rx, float ry,
            Color fillCol, Color rimCol)
        {
            int yMin = Mathf.Max(0, Mathf.FloorToInt(baseY));
            int yMax = Mathf.Min(h - 1, Mathf.CeilToInt(baseY + ry + 6f));

            for (int y = yMin; y <= yMax; y++)
            {
                float dy = (y - baseY) / ry;
                if (dy < 0f || dy > 1.05f) continue;
                int row = y * w;

                int xStart = Mathf.FloorToInt(cx - rx - 4f);
                int xEnd = Mathf.CeilToInt(cx + rx + 4f);
                for (int xi = xStart; xi <= xEnd; xi++)
                {
                    float dx = (xi - cx) / rx;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    if (dist > 1.04f) continue;

                    int wx = WrapX(xi, w);
                    if (dist <= 1f)
                    {
                        float alpha = Mathf.Clamp01((1f - dist) * 28f);
                        Color c = fillCol;
                        c.a = alpha;
                        pixels[row + wx] = BlendOver(pixels[row + wx], c);
                    }

                    float rimDist = Mathf.Abs(dist - 0.985f);
                    if (rimDist < 0.03f)
                    {
                        Color r = rimCol;
                        r.a *= Mathf.Clamp01(1f - rimDist / 0.03f);
                        pixels[row + wx] = BlendOver(pixels[row + wx], r);
                    }
                }
            }
        }

        private static void DrawArchTrussWrapped(
            Color[] pixels, int w, int h,
            float x0, float x1, float baseY, float peakY, float thickness,
            Color bodyCol, Color rimCol)
        {
            float span = x1 - x0;
            int samples = Mathf.CeilToInt(span);
            for (int s = 0; s <= samples; s++)
            {
                float t = s / (float)samples;
                float x = x0 + t * span;
                float arch = Mathf.Sin(t * Mathf.PI);
                float y = Mathf.Lerp(baseY, peakY, arch);

                FillRectWrapped(pixels, w, h, x - 1f, y - thickness, x + 1f, y, bodyCol);
                FillRectWrapped(pixels, w, h, x - 1f, y - 2f, x + 1f, y + 1f, rimCol);

                // Occasional vertical truss hanger down to stand fascia
                if (s % 48 == 0 && arch > 0.15f)
                {
                    FillRectWrapped(pixels, w, h, x - 1.5f, baseY - 12f, x + 1.5f, y - thickness, new Color(bodyCol.r, bodyCol.g, bodyCol.b, 0.75f));
                }
            }
        }

        private static void DrawVolumetricBeamWrapped(
            Color[] pixels, int w, int h,
            float x0, float y0, float x1, float y1,
            float startHalfW, float endHalfW, Color color)
        {
            int yMin = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(y0, y1)));
            int yMax = Mathf.Min(h - 1, Mathf.CeilToInt(Mathf.Max(y0, y1)));
            float dyTotal = Mathf.Max(1f, y0 - y1);

            for (int y = yMin; y <= yMax; y++)
            {
                float t = Mathf.Clamp01((y0 - y) / dyTotal);
                float cx = Mathf.Lerp(x0, x1, t);
                float halfW = Mathf.Lerp(startHalfW, endHalfW, t);
                float verticalFade = Mathf.Pow(1f - t, 1.35f);

                int xStart = Mathf.FloorToInt(cx - halfW);
                int xEnd = Mathf.CeilToInt(cx + halfW);
                int row = y * w;

                for (int xi = xStart; xi <= xEnd; xi++)
                {
                    float u = Mathf.Abs(xi - cx) / Mathf.Max(1f, halfW);
                    if (u >= 1f) continue;
                    float radial = Mathf.Pow(1f - u, 1.8f);
                    float a = color.a * verticalFade * radial;
                    if (a <= 0.001f) continue;

                    int wx = WrapX(xi, w);
                    Color src = new Color(color.r, color.g, color.b, a);
                    pixels[row + wx] = AddBlend(pixels[row + wx], src);
                }
            }
        }

        private static void DrawThickLineWrapped(
            Color[] pixels, int w, int h,
            float x0, float y0, float x1, float y1,
            float radius, Color color)
        {
            int yMin = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(y0, y1) - radius - 1f));
            int yMax = Mathf.Min(h - 1, Mathf.CeilToInt(Mathf.Max(y0, y1) + radius + 1f));
            int xMin = Mathf.FloorToInt(Mathf.Min(x0, x1) - radius - 1f);
            int xMax = Mathf.CeilToInt(Mathf.Max(x0, x1) + radius + 1f);

            Vector2 a = new Vector2(x0, y0);
            Vector2 b = new Vector2(x1, y1);
            Vector2 ab = b - a;
            float lenSq = Mathf.Max(0.0001f, ab.sqrMagnitude);

            for (int y = yMin; y <= yMax; y++)
            {
                int row = y * w;
                for (int xi = xMin; xi <= xMax; xi++)
                {
                    Vector2 p = new Vector2(xi, y);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
                    float dist = Vector2.Distance(p, a + ab * t);
                    float cov = Mathf.Clamp01(radius + 0.5f - dist);
                    if (cov <= 0.001f) continue;

                    int wx = WrapX(xi, w);
                    Color src = color;
                    src.a *= cov;
                    pixels[row + wx] = BlendOver(pixels[row + wx], src);
                }
            }
        }

        private static void FillRectWrapped(
            Color[] pixels, int w, int h,
            float x0, float y0, float x1, float y1, Color color)
        {
            int ix0 = Mathf.FloorToInt(x0);
            int ix1 = Mathf.CeilToInt(x1);
            int iy0 = Mathf.Max(0, Mathf.FloorToInt(y0));
            int iy1 = Mathf.Min(h - 1, Mathf.CeilToInt(y1));

            for (int y = iy0; y <= iy1; y++)
            {
                int row = y * w;
                for (int xi = ix0; xi <= ix1; xi++)
                {
                    int wx = WrapX(xi, w);
                    pixels[row + wx] = BlendOver(pixels[row + wx], color);
                }
            }
        }

        private static void AddSoftDotWrapped(
            Color[] pixels, int w, int h,
            float cx, float cy, float radius, Color color)
        {
            int yMin = Mathf.Max(0, Mathf.FloorToInt(cy - radius));
            int yMax = Mathf.Min(h - 1, Mathf.CeilToInt(cy + radius));
            int xMin = Mathf.FloorToInt(cx - radius);
            int xMax = Mathf.CeilToInt(cx + radius);

            for (int y = yMin; y <= yMax; y++)
            {
                int row = y * w;
                float dy = y - cy;
                for (int xi = xMin; xi <= xMax; xi++)
                {
                    float dx = xi - cx;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / Mathf.Max(0.5f, radius);
                    if (d >= 1f) continue;

                    float falloff = Mathf.Pow(1f - d, 2.2f);
                    Color src = new Color(color.r, color.g, color.b, color.a * falloff);
                    int wx = WrapX(xi, w);
                    pixels[row + wx] = AddBlend(pixels[row + wx], src);
                }
            }
        }

        private static int WrapX(int x, int w)
        {
            int m = x % w;
            return m < 0 ? m + w : m;
        }

        private static Color BlendOver(Color dst, Color src)
        {
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 0.0001f) return Color.clear;
            float r = (src.r * src.a + dst.r * dst.a * (1f - src.a)) / outA;
            float g = (src.g * src.a + dst.g * dst.a * (1f - src.a)) / outA;
            float b = (src.b * src.a + dst.b * dst.a * (1f - src.a)) / outA;
            return new Color(r, g, b, outA);
        }

        private static Color AddBlend(Color dst, Color src)
        {
            float outA = Mathf.Clamp01(dst.a + src.a * (1f - dst.a));
            return new Color(
                Mathf.Clamp01(dst.r + src.r * src.a),
                Mathf.Clamp01(dst.g + src.g * src.a),
                Mathf.Clamp01(dst.b + src.b * src.a),
                outA);
        }

        private static float NextFloat(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state & 0x00FFFFFFu) / 16777215f;
        }

        private static void EnsureFolder(string parent, string folderName)
        {
            string full = parent + "/" + folderName;
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, folderName);
            }
        }
    }
}
