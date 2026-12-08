using NeonSling.Core;
using NeonSling.Runtime.Gameplay;
using NeonSling.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonSling.Editor
{
    /// <summary>
    /// Builds Phase 4 Mobile 9:16 Hybrid-Casual UI Prefabs (HUDPanel, PowerMeterPanel,
    /// ResultUpgradePanel, ShopPanel, AdOverlayPanel) adhering to design-system/neon-sling/MASTER.md
    /// and patches Main.unity safely in-place without destroying non-UI scene work.
    /// </summary>
    public static class NeonSlingPhase4UiBuilder
    {
        public const string UiPrefabsDir = "Assets/_Project/Prefabs/UI";
        public const string HudPrefabPath = UiPrefabsDir + "/HUDPanel.prefab";
        public const string PowerMeterPrefabPath = UiPrefabsDir + "/PowerMeterPanel.prefab";
        public const string ResultUpgradePrefabPath = UiPrefabsDir + "/ResultUpgradePanel.prefab";
        public const string ShopPrefabPath = UiPrefabsDir + "/ShopPanel.prefab";
        public const string AdOverlayPrefabPath = UiPrefabsDir + "/AdOverlayPanel.prefab";

        private const string IconsDir = "Assets/_Project/Sprites/Icons";

        // MASTER.md Dark-Mode High-Contrast Tokens (>= 4.5:1)
        private static readonly Color BgDark = new Color(0.059f, 0.090f, 0.165f, 1f);         // #0F172A
        private static readonly Color BgDark92 = new Color(0.059f, 0.090f, 0.165f, 0.92f);
        private static readonly Color CardSurface = new Color(0.098f, 0.129f, 0.204f, 1f);    // #192134
        private static readonly Color ScrimColor = new Color(0.024f, 0.039f, 0.086f, 0.85f);
        private static readonly Color PrimaryRed = new Color(0.863f, 0.149f, 0.149f, 1f);     // #DC2626
        private static readonly Color SecondaryBlue = new Color(0.145f, 0.388f, 0.922f, 1f);  // #2563EB
        private static readonly Color AccentGreen = new Color(0.133f, 0.773f, 0.369f, 1f);    // #22C55E
        private static readonly Color GoldCoin = new Color(0.980f, 0.800f, 0.082f, 1f);       // #FACC15
        private static readonly Color TextPrimary = Color.white;                              // #FFFFFF
        private static readonly Color TextMuted = new Color(0.580f, 0.639f, 0.722f, 1f);      // #94A3B8
        private static readonly Color GlowBlue = new Color(0.145f, 0.588f, 0.980f, 0.75f);
        private static readonly Color GlowGold = new Color(0.980f, 0.800f, 0.082f, 0.88f);
        private static readonly Color SubtleBorder = new Color(1f, 1f, 1f, 0.10f);

        private readonly struct IconSet
        {
            public readonly Sprite Coin;
            public readonly Sprite Power;
            public readonly Sprite Bounce;
            public readonly Sprite Boost;
            public readonly Sprite Income;
            public readonly Sprite Shop;
            public readonly Sprite AdVideo;
            public readonly Sprite Sound;

            public IconSet(
                Sprite coin, Sprite power, Sprite bounce, Sprite boost,
                Sprite income, Sprite shop, Sprite adVideo, Sprite sound)
            {
                Coin = coin;
                Power = power;
                Bounce = bounce;
                Boost = boost;
                Income = income;
                Shop = shop;
                AdVideo = adVideo;
                Sound = sound;
            }
        }

        [MenuItem("Tools/NeonSling/Rebuild Phase 4 UI Prefabs & Patch Main Scene")]
        public static void RebuildPrefabsAndPatchMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[NeonSling] Exit Play Mode before rebuilding UI prefabs.");
                return;
            }

            EnsureAllUiPrefabs(forceRebuild: true);
            NeonSlingScenePatcher.PatchMainSceneInPlaceMenu();
        }

        public static void EnsureAllUiPrefabs(bool forceRebuild = false)
        {
            NeonSlingUiAssetGenerator.EnsureDirectories();
            TMP_FontAsset font = NeonSlingUiAssetGenerator.EnsureTmpFontAsset();
            NeonSlingUiAssetGenerator.UiSpriteSet ui = NeonSlingUiAssetGenerator.EnsureUiSprites(forceRegenerate: forceRebuild);
            IconSet icons = LoadIcons();

            if (forceRebuild || AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath) == null)
            {
                BuildHudPrefab(font, ui, icons);
            }

            if (forceRebuild || AssetDatabase.LoadAssetAtPath<GameObject>(PowerMeterPrefabPath) == null)
            {
                BuildPowerMeterPrefab(font, ui);
            }

            if (forceRebuild || AssetDatabase.LoadAssetAtPath<GameObject>(ResultUpgradePrefabPath) == null)
            {
                BuildResultUpgradePrefab(font, ui, icons);
            }

            if (forceRebuild || AssetDatabase.LoadAssetAtPath<GameObject>(ShopPrefabPath) == null)
            {
                BuildShopPrefab(font, ui, icons);
            }

            if (forceRebuild || AssetDatabase.LoadAssetAtPath<GameObject>(AdOverlayPrefabPath) == null)
            {
                BuildAdOverlayPrefab(font, ui, icons);
            }

            AssetDatabase.SaveAssets();
        }

        public static int PatchPhase4UiInScene(Scene scene)
        {
            bool needsPhase45UiUpgrade = NeedsPhase45UiUpgrade();
            EnsureAllUiPrefabs(forceRebuild: needsPhase45UiUpgrade);

            Canvas canvas = Object.FindAnyObjectByType<Canvas>(FindObjectsInactive.Include);
            GameManager gm = Object.FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
            if (canvas == null || gm == null) return 0;

            int changes = 0;

            // Ensure 9:16 Mobile CanvasScaler (1080x1920, Match 0.5)
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                if (scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize ||
                    (scaler.referenceResolution - new Vector2(1080f, 1920f)).sqrMagnitude > 1f ||
                    Mathf.Abs(scaler.matchWidthOrHeight - 0.5f) > 0.01f)
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1080f, 1920f);
                    scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                    scaler.matchWidthOrHeight = 0.5f;
                    EditorUtility.SetDirty(scaler);
                    changes++;
                }
            }

            HudView hud = EnsurePrefabInstanceOnCanvas<HudView>(canvas.transform, HudPrefabPath, "HUDPanel", ref changes);
            PowerMeterView power = EnsurePrefabInstanceOnCanvas<PowerMeterView>(canvas.transform, PowerMeterPrefabPath, "PowerMeterPanel", ref changes);
            UpgradePanelView upgrade = EnsurePrefabInstanceOnCanvas<UpgradePanelView>(canvas.transform, ResultUpgradePrefabPath, "ResultUpgradePanel", ref changes);
            ShopPanelView shop = EnsurePrefabInstanceOnCanvas<ShopPanelView>(canvas.transform, ShopPrefabPath, "ShopPanel", ref changes);
            AdSimulationOverlay adOverlay = EnsurePrefabInstanceOnCanvas<AdSimulationOverlay>(canvas.transform, AdOverlayPrefabPath, "AdOverlayPanel", ref changes);

            // Enforce clean z-order (HUD -> PowerMeter -> ResultUpgrade -> Shop -> AdOverlay)
            if (hud != null) hud.transform.SetSiblingIndex(0);
            if (power != null) power.transform.SetSiblingIndex(1);
            if (upgrade != null)
            {
                upgrade.transform.SetSiblingIndex(2);
                if (upgrade.gameObject.activeSelf)
                {
                    upgrade.gameObject.SetActive(false);
                    changes++;
                }
            }
            if (shop != null)
            {
                shop.transform.SetSiblingIndex(3);
                if (shop.gameObject.activeSelf)
                {
                    shop.gameObject.SetActive(false);
                    changes++;
                }
            }
            if (adOverlay != null)
            {
                adOverlay.transform.SetSiblingIndex(4);
            }

            // Wire all 5 UI views onto GameManager
            var gmSo = new SerializedObject(gm);
            bool gmDirty = false;
            gmDirty |= SetRef(gmSo, "_hud", hud);
            gmDirty |= SetRef(gmSo, "_powerMeter", power);
            gmDirty |= SetRef(gmSo, "_upgradePanel", upgrade);
            gmDirty |= SetRef(gmSo, "_shop", shop);
            gmDirty |= SetRef(gmSo, "_adOverlay", adOverlay);

            if (gmDirty)
            {
                gmSo.ApplyModifiedProperties();
                EditorUtility.SetDirty(gm);
                changes++;
            }

            return changes;
        }

        private static T EnsurePrefabInstanceOnCanvas<T>(
            Transform canvasTransform,
            string prefabPath,
            string instanceName,
            ref int changes) where T : Component
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null) return null;

            // Check if an instance of this exact prefab already exists on the canvas
            T[] existingAll = canvasTransform.GetComponentsInChildren<T>(true);
            T matched = null;

            for (int i = 0; i < existingAll.Length; i++)
            {
                GameObject go = existingAll[i].gameObject;
                GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(go);
                if (source == prefab)
                {
                    matched = existingAll[i];
                }
                else
                {
                    // Remove legacy non-prefab Phase 1-3 UI panel so there are no duplicate overlapping panels
                    Object.DestroyImmediate(go);
                    changes++;
                }
            }

            if (matched != null)
            {
                if (matched.gameObject.name != instanceName)
                {
                    matched.gameObject.name = instanceName;
                    changes++;
                }
                return matched;
            }

            // Clean up any leftover legacy objects with old names (e.g. old "Hud", "PowerMeter", "UpgradePanel", "ShopPanel")
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, canvasTransform);
            instance.name = instanceName;
            changes++;
            return instance.GetComponent<T>();
        }

        private static void BuildHudPrefab(TMP_FontAsset font, NeonSlingUiAssetGenerator.UiSpriteSet ui, IconSet icons)
        {
            GameObject root = new GameObject("HUDPanel", typeof(RectTransform));
            StretchFull((RectTransform)root.transform);

            RectTransform safe = CreateSafeAreaChild(root.transform, "SafeArea", applyTop: true, applyBottom: false);

            // Top Bar (height 124px, 24px top inset, 32px horizontal inset -> 8dp rhythm)
            RectTransform topBar = NewRect("TopBar", safe);
            topBar.anchorMin = new Vector2(0f, 1f);
            topBar.anchorMax = new Vector2(1f, 1f);
            topBar.pivot = new Vector2(0.5f, 1f);
            topBar.offsetMin = new Vector2(32f, -148f);
            topBar.offsetMax = new Vector2(-32f, -24f);

            // Left: Coins Pill
            RectTransform coinsPill = NewRect("CoinsPill", topBar);
            coinsPill.anchorMin = new Vector2(0f, 0.5f);
            coinsPill.anchorMax = new Vector2(0f, 0.5f);
            coinsPill.pivot = new Vector2(0f, 0.5f);
            coinsPill.anchoredPosition = Vector2.zero;
            coinsPill.sizeDelta = new Vector2(290f, 108f);
            float coinsPillPpu = 64f / 108f;
            AddSlicedImage(coinsPill.gameObject, ui.PillBadge, BgDark92, raycast: false, ppuMultiplier: coinsPillPpu);
            AddOverlayBorder(coinsPill, ui.PillBorder, new Color(GoldCoin.r, GoldCoin.g, GoldCoin.b, 0.72f), ppuMultiplier: coinsPillPpu);

            RectTransform coinIconRt = NewRect("CoinIcon", coinsPill);
            coinIconRt.anchorMin = new Vector2(0f, 0.5f);
            coinIconRt.anchorMax = new Vector2(0f, 0.5f);
            coinIconRt.pivot = new Vector2(0f, 0.5f);
            coinIconRt.anchoredPosition = new Vector2(20f, 0f);
            coinIconRt.sizeDelta = new Vector2(62f, 62f);
            AddIconImage(coinIconRt.gameObject, icons.Coin, Color.white);

            TMP_Text coinsText = CreateText(coinsPill, "CoinsText", font, "0", 44f, GoldCoin, TextAlignmentOptions.MidlineLeft);
            Stretch(coinsText.rectTransform, Vector2.zero, Vector2.one, new Vector2(94f, 0f), new Vector2(-24f, 0f));

            // Right: Mute Toggle Button (116x116 >= 48dp touch target)
            Button muteBtn = Create3DButton(topBar, "MuteButton", ui.Button3D, CardSurface, null, font, 0f, Color.white, out _, out _);
            RectTransform muteRt = (RectTransform)muteBtn.transform;
            muteRt.anchorMin = new Vector2(1f, 0.5f);
            muteRt.anchorMax = new Vector2(1f, 0.5f);
            muteRt.pivot = new Vector2(1f, 0.5f);
            muteRt.anchoredPosition = Vector2.zero;
            muteRt.sizeDelta = new Vector2(116f, 116f);

            RectTransform soundIconRt = NewRect("SoundIcon", muteRt);
            soundIconRt.anchorMin = new Vector2(0.5f, 0.5f);
            soundIconRt.anchorMax = new Vector2(0.5f, 0.5f);
            soundIconRt.anchoredPosition = new Vector2(0f, 4f);
            soundIconRt.sizeDelta = new Vector2(58f, 58f);
            Image soundIconImg = AddIconImage(soundIconRt.gameObject, icons.Sound, Color.white);

            RectTransform mutedSlash = NewRect("MutedSlash", muteRt);
            mutedSlash.anchorMin = new Vector2(0.5f, 0.5f);
            mutedSlash.anchorMax = new Vector2(0.5f, 0.5f);
            mutedSlash.anchoredPosition = new Vector2(0f, 4f);
            mutedSlash.sizeDelta = new Vector2(68f, 8f);
            mutedSlash.localRotation = Quaternion.Euler(0f, 0f, -45f);
            Image slashImg = mutedSlash.gameObject.AddComponent<Image>();
            slashImg.color = PrimaryRed;
            slashImg.raycastTarget = false;
            mutedSlash.gameObject.SetActive(false);

            // Right-adjacent: SKINS Button (only visible in AimingState, 224x116 >= 48dp)
            Button skinsBtn = Create3DButton(topBar, "SkinsButton", ui.Button3D, SecondaryBlue, "SKINS", font, 30f, TextPrimary, out _, out TMP_Text skinsLabel);
            RectTransform skinsRt = (RectTransform)skinsBtn.transform;
            skinsRt.anchorMin = new Vector2(1f, 0.5f);
            skinsRt.anchorMax = new Vector2(1f, 0.5f);
            skinsRt.pivot = new Vector2(1f, 0.5f);
            skinsRt.anchoredPosition = new Vector2(-132f, 0f);
            skinsRt.sizeDelta = new Vector2(228f, 116f);
            Stretch(skinsLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(74f, 8f), new Vector2(-12f, 0f));
            skinsLabel.alignment = TextAlignmentOptions.MidlineLeft;

            RectTransform shopIconRt = NewRect("ShopIcon", skinsRt);
            shopIconRt.anchorMin = new Vector2(0f, 0.5f);
            shopIconRt.anchorMax = new Vector2(0f, 0.5f);
            shopIconRt.pivot = new Vector2(0f, 0.5f);
            shopIconRt.anchoredPosition = new Vector2(18f, 4f);
            shopIconRt.sizeDelta = new Vector2(48f, 48f);
            AddIconImage(shopIconRt.gameObject, icons.Shop, Color.white);

            // Center Distance + Best Pill below Top Bar
            TMP_Text distanceText = CreateText(safe, "DistanceText", font, "0.0 m", 80f, TextPrimary, TextAlignmentOptions.Center);
            distanceText.rectTransform.anchorMin = new Vector2(0.5f, 1f);
            distanceText.rectTransform.anchorMax = new Vector2(0.5f, 1f);
            distanceText.rectTransform.pivot = new Vector2(0.5f, 1f);
            distanceText.rectTransform.anchoredPosition = new Vector2(0f, -168f);
            distanceText.rectTransform.sizeDelta = new Vector2(640f, 96f);

            RectTransform bestPill = NewRect("BestPill", safe);
            bestPill.anchorMin = new Vector2(0.5f, 1f);
            bestPill.anchorMax = new Vector2(0.5f, 1f);
            bestPill.pivot = new Vector2(0.5f, 1f);
            bestPill.anchoredPosition = new Vector2(0f, -270f);
            bestPill.sizeDelta = new Vector2(310f, 58f);
            float bestPillPpu = 64f / 58f;
            AddSlicedImage(bestPill.gameObject, ui.PillBadge, BgDark92, raycast: false, ppuMultiplier: bestPillPpu);
            AddOverlayBorder(bestPill, ui.PillBorder, new Color(1f, 1f, 1f, 0.22f), ppuMultiplier: bestPillPpu);

            TMP_Text bestText = CreateText(bestPill, "BestText", font, "BEST 0.0m", 28f, TextMuted, TextAlignmentOptions.Center);
            Stretch(bestText.rectTransform, Vector2.zero, Vector2.one, new Vector2(18f, 4f), new Vector2(-18f, -4f));

            // NEW RECORD! Glowing Mid-Flight Banner
            RectTransform newRecordRt = NewRect("NewRecordBanner", safe);
            newRecordRt.anchorMin = new Vector2(0.5f, 1f);
            newRecordRt.anchorMax = new Vector2(0.5f, 1f);
            newRecordRt.pivot = new Vector2(0.5f, 0.5f);
            newRecordRt.anchoredPosition = new Vector2(0f, -410f);
            newRecordRt.sizeDelta = new Vector2(560f, 112f);
            CanvasGroup newRecordCg = newRecordRt.gameObject.AddComponent<CanvasGroup>();
            newRecordCg.blocksRaycasts = false;
            float newRecPpu = 64f / 112f;
            AddSlicedImage(newRecordRt.gameObject, ui.PillBadge, BgDark, raycast: false, ppuMultiplier: newRecPpu);
            AddOverlayBorder(newRecordRt, ui.PillBorder, GlowGold, ppuMultiplier: newRecPpu);
            TMP_Text newRecordText = CreateText(newRecordRt, "NewRecordText", font, "NEW RECORD!", 50f, GoldCoin, TextAlignmentOptions.Center);
            StretchFull(newRecordText.rectTransform);
            newRecordRt.gameObject.SetActive(false);

            HudView hud = root.AddComponent<HudView>();
            var so = new SerializedObject(hud);
            so.FindProperty("_distanceText").objectReferenceValue = distanceText;
            so.FindProperty("_bestText").objectReferenceValue = bestText;
            so.FindProperty("_coinsText").objectReferenceValue = coinsText;
            so.FindProperty("_coinsPillRect").objectReferenceValue = coinsPill;
            so.FindProperty("_soundToggleButton").objectReferenceValue = muteBtn;
            so.FindProperty("_soundIconImage").objectReferenceValue = soundIconImg;
            so.FindProperty("_soundMutedIndicator").objectReferenceValue = mutedSlash.gameObject;
            so.FindProperty("_skinsButton").objectReferenceValue = skinsBtn;
            so.FindProperty("_newRecordRoot").objectReferenceValue = newRecordRt.gameObject;
            so.FindProperty("_newRecordRect").objectReferenceValue = newRecordRt;
            so.FindProperty("_newRecordCanvasGroup").objectReferenceValue = newRecordCg;
            so.FindProperty("_newRecordText").objectReferenceValue = newRecordText;
            so.ApplyModifiedPropertiesWithoutUndo();

            SavePrefabAndCleanup(root, HudPrefabPath);
        }

        private static void BuildPowerMeterPrefab(TMP_FontAsset font, NeonSlingUiAssetGenerator.UiSpriteSet ui)
        {
            GameObject root = new GameObject("PowerMeterPanel", typeof(RectTransform));
            StretchFull((RectTransform)root.transform);

            RectTransform safe = CreateSafeAreaChild(root.transform, "SafeArea", applyTop: false, applyBottom: true);

            // Thumb-friendly bottom zone container (8dp rhythm, non-blocking raycasts so tapping anywhere fires!)
            RectTransform container = NewRect("PowerMeterContainer", safe);
            container.anchorMin = new Vector2(0.5f, 0f);
            container.anchorMax = new Vector2(0.5f, 0f);
            container.pivot = new Vector2(0.5f, 0f);
            container.anchoredPosition = new Vector2(0f, 128f);
            container.sizeDelta = new Vector2(880f, 224f);

            // Pulsing "TAP TO FIRE!" arcade prompt
            TMP_Text prompt = CreateText(container, "TapToFirePrompt", font, "TAP TO FIRE!", 44f, TextPrimary, TextAlignmentOptions.Center);
            prompt.rectTransform.anchorMin = new Vector2(0f, 1f);
            prompt.rectTransform.anchorMax = new Vector2(1f, 1f);
            prompt.rectTransform.pivot = new Vector2(0.5f, 1f);
            prompt.rectTransform.anchoredPosition = Vector2.zero;
            prompt.rectTransform.sizeDelta = new Vector2(0f, 72f);

            // Modern rounded-rect power bar track (radius 10px, straight body, uniform corners)
            RectTransform track = NewRect("BarTrack", container);
            track.anchorMin = new Vector2(0f, 0f);
            track.anchorMax = new Vector2(1f, 0f);
            track.pivot = new Vector2(0.5f, 0f);
            track.anchoredPosition = new Vector2(0f, 32f);
            track.sizeDelta = new Vector2(0f, 76f);
            AddSlicedImage(track.gameObject, ui.BarTrack, BgDark92, raycast: false, ppuMultiplier: 1f);
            AddOverlayBorder(track, ui.GlowBorder, GlowBlue, ppuMultiplier: 1.8f);

            // Inner mask/fill area with 10px padding so fill & PERFECT zone sit flush inside the track
            RectTransform inner = NewRect("BarInner", track);
            Stretch(inner, Vector2.zero, Vector2.one, new Vector2(10f, 10f), new Vector2(-10f, -10f));

            RectTransform fillRt = NewRect("BarFill", inner);
            StretchFull(fillRt);
            Image fillImg = fillRt.gameObject.AddComponent<Image>();
            fillImg.sprite = ui.BarFill;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 0.5f;
            fillImg.color = new Color(0.145f, 0.588f, 0.98f, 1f);
            fillImg.raycastTarget = false;

            // Glowing PERFECT Zone (flush inside BarInner)
            RectTransform perfectRt = NewRect("PerfectZone", inner);
            perfectRt.anchorMin = new Vector2(0.85f, 0f);
            perfectRt.anchorMax = new Vector2(0.96f, 1f);
            perfectRt.offsetMin = new Vector2(0f, 1f);
            perfectRt.offsetMax = new Vector2(0f, -1f);
            Image perfectGlow = AddSlicedImage(perfectRt.gameObject, ui.GlowBorder, new Color(AccentGreen.r, AccentGreen.g, AccentGreen.b, 0.90f), raycast: false, ppuMultiplier: 2.25f);

            TMP_Text perfectTag = CreateText(perfectRt, "PerfectTag", font, "PERFECT", 20f, AccentGreen, TextAlignmentOptions.Center);
            perfectTag.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            perfectTag.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            perfectTag.rectTransform.pivot = new Vector2(0.5f, 1f);
            perfectTag.rectTransform.anchoredPosition = new Vector2(0f, -16f);
            perfectTag.rectTransform.sizeDelta = new Vector2(160f, 32f);

            // Power indicator needle
            RectTransform needleRt = NewRect("PowerNeedle", inner);
            needleRt.anchorMin = new Vector2(0.5f, 0.5f);
            needleRt.anchorMax = new Vector2(0.5f, 0.5f);
            needleRt.pivot = new Vector2(0.5f, 0.5f);
            needleRt.anchoredPosition = Vector2.zero;
            needleRt.sizeDelta = new Vector2(12f, 82f);
            AddSlicedImage(needleRt.gameObject, ui.CardRounded, TextPrimary, raycast: false, ppuMultiplier: 4f);

            PowerMeterView pmv = root.AddComponent<PowerMeterView>();
            var so = new SerializedObject(pmv);
            so.FindProperty("_root").objectReferenceValue = root;
            so.FindProperty("_fillImage").objectReferenceValue = fillImg;
            so.FindProperty("_perfectZoneRect").objectReferenceValue = perfectRt;
            so.FindProperty("_perfectGlowImage").objectReferenceValue = perfectGlow;
            so.FindProperty("_needleRect").objectReferenceValue = needleRt;
            so.FindProperty("_promptText").objectReferenceValue = prompt;
            so.ApplyModifiedPropertiesWithoutUndo();

            SavePrefabAndCleanup(root, PowerMeterPrefabPath);
        }

        private static void BuildResultUpgradePrefab(TMP_FontAsset font, NeonSlingUiAssetGenerator.UiSpriteSet ui, IconSet icons)
        {
            GameObject root = new GameObject("ResultUpgradePanel", typeof(RectTransform));
            StretchFull((RectTransform)root.transform);
            CanvasGroup scrimCg = root.AddComponent<CanvasGroup>();

            // Full-screen dark scrim separating modal from gameplay field
            Image scrim = root.AddComponent<Image>();
            scrim.color = ScrimColor;
            scrim.raycastTarget = true;

            RectTransform safe = CreateSafeAreaChild(root.transform, "SafeArea", applyTop: true, applyBottom: true);

            // Centered Pop-In Modal Card
            RectTransform card = NewRect("ModalCard", safe);
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = Vector2.zero;
            card.sizeDelta = new Vector2(960f, 1460f);
            AddSlicedImage(card.gameObject, ui.CardRounded, BgDark, raycast: true);
            AddOverlayBorder(card, ui.GlowBorder, GlowBlue);

            // 1. Summary Header (48px inner padding on all sides so nothing touches outer neon border)
            RectTransform header = NewRect("SummaryHeader", card);
            header.anchorMin = new Vector2(0f, 1f);
            header.anchorMax = new Vector2(1f, 1f);
            header.pivot = new Vector2(0.5f, 1f);
            header.offsetMin = new Vector2(48f, -360f);
            header.offsetMax = new Vector2(-48f, -48f);
            AddSlicedImage(header.gameObject, ui.CardRounded, CardSurface, raycast: false);

            TMP_Text headerCaption = CreateText(header, "Caption", font, "RUN COMPLETE", 28f, TextMuted, TextAlignmentOptions.Center);
            headerCaption.rectTransform.anchorMin = new Vector2(0f, 1f);
            headerCaption.rectTransform.anchorMax = new Vector2(1f, 1f);
            headerCaption.rectTransform.pivot = new Vector2(0.5f, 1f);
            headerCaption.rectTransform.anchoredPosition = new Vector2(0f, -18f);
            headerCaption.rectTransform.sizeDelta = new Vector2(0f, 40f);

            // NEW RECORD! Pill Badge (hidden unless isNewBest)
            RectTransform newRecBadge = NewRect("NewRecordBadge", header);
            newRecBadge.anchorMin = new Vector2(1f, 1f);
            newRecBadge.anchorMax = new Vector2(1f, 1f);
            newRecBadge.pivot = new Vector2(1f, 1f);
            newRecBadge.anchoredPosition = new Vector2(-20f, -16f);
            newRecBadge.sizeDelta = new Vector2(240f, 48f);
            AddSlicedImage(newRecBadge.gameObject, ui.PillBadge, GoldCoin, raycast: false, ppuMultiplier: 64f / 48f);
            TMP_Text newRecText = CreateText(newRecBadge, "Text", font, "NEW RECORD!", 22f, BgDark, TextAlignmentOptions.Center);
            StretchFull(newRecText.rectTransform);
            newRecBadge.gameObject.SetActive(false);

            TMP_Text distValue = CreateText(header, "DistanceValue", font, "0.0 m", 84f, TextPrimary, TextAlignmentOptions.Center);
            distValue.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            distValue.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            distValue.rectTransform.anchoredPosition = new Vector2(0f, 18f);
            distValue.rectTransform.sizeDelta = new Vector2(0f, 104f);

            // Bottom row of Summary Header: Best Distance (left) + Earned Coins Pill (right)
            TMP_Text bestValue = CreateText(header, "BestValue", font, "BEST 0.0m", 30f, TextMuted, TextAlignmentOptions.MidlineLeft);
            bestValue.rectTransform.anchorMin = new Vector2(0f, 0f);
            bestValue.rectTransform.anchorMax = new Vector2(0.55f, 0f);
            bestValue.rectTransform.pivot = new Vector2(0f, 0f);
            bestValue.rectTransform.offsetMin = new Vector2(28f, 22f);
            bestValue.rectTransform.offsetMax = new Vector2(0f, 88f);

            RectTransform earnedPill = NewRect("EarnedCoinsPill", header);
            earnedPill.anchorMin = new Vector2(1f, 0f);
            earnedPill.anchorMax = new Vector2(1f, 0f);
            earnedPill.pivot = new Vector2(1f, 0f);
            earnedPill.anchoredPosition = new Vector2(-24f, 20f);
            earnedPill.sizeDelta = new Vector2(260f, 72f);
            float earnedPillPpu = 64f / 72f;
            AddSlicedImage(earnedPill.gameObject, ui.PillBadge, BgDark, raycast: false, ppuMultiplier: earnedPillPpu);
            AddOverlayBorder(earnedPill, ui.PillBorder, new Color(GoldCoin.r, GoldCoin.g, GoldCoin.b, 0.72f), ppuMultiplier: earnedPillPpu);

            RectTransform earnedIcon = NewRect("CoinIcon", earnedPill);
            earnedIcon.anchorMin = new Vector2(0f, 0.5f);
            earnedIcon.anchorMax = new Vector2(0f, 0.5f);
            earnedIcon.pivot = new Vector2(0f, 0.5f);
            earnedIcon.anchoredPosition = new Vector2(20f, 0f);
            earnedIcon.sizeDelta = new Vector2(44f, 44f);
            AddIconImage(earnedIcon.gameObject, icons.Coin, Color.white);

            TMP_Text earnedCoinsText = CreateText(earnedPill, "EarnedCoinsText", font, "+0", 36f, GoldCoin, TextAlignmentOptions.MidlineLeft);
            Stretch(earnedCoinsText.rectTransform, Vector2.zero, Vector2.one, new Vector2(76f, 0f), new Vector2(-20f, 0f));

            // 2. WATCH AD (x2 COINS) 3D Button (height 120px >= 48dp, 48px side margins)
            Button adBtn = Create3DButton(card, "WatchAdDoubleButton", ui.Button3D, GoldCoin, "WATCH AD (x2 COINS)", font, 34f, BgDark, out Image adBg, out TMP_Text adLabel);
            RectTransform adRt = (RectTransform)adBtn.transform;
            adRt.anchorMin = new Vector2(0f, 1f);
            adRt.anchorMax = new Vector2(1f, 1f);
            adRt.pivot = new Vector2(0.5f, 1f);
            adRt.offsetMin = new Vector2(48f, -508f);
            adRt.offsetMax = new Vector2(-48f, -388f);
            Stretch(adLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(104f, 10f), new Vector2(-24f, 0f));
            adLabel.alignment = TextAlignmentOptions.MidlineLeft;

            RectTransform adIconRt = NewRect("AdIcon", adRt);
            adIconRt.anchorMin = new Vector2(0f, 0.5f);
            adIconRt.anchorMax = new Vector2(0f, 0.5f);
            adIconRt.pivot = new Vector2(0f, 0.5f);
            adIconRt.anchoredPosition = new Vector2(28f, 5f);
            adIconRt.sizeDelta = new Vector2(58f, 58f);
            AddIconImage(adIconRt.gameObject, icons.AdVideo, Color.white);

            // 3. 2x2 Upgrade Cards Grid (Power, Bounce, Boost, Income) — 48px side margins, 864px inner width
            RectTransform gridRt = NewRect("UpgradeGrid", card);
            gridRt.anchorMin = new Vector2(0f, 1f);
            gridRt.anchorMax = new Vector2(1f, 1f);
            gridRt.pivot = new Vector2(0.5f, 1f);
            gridRt.offsetMin = new Vector2(48f, -1220f);
            gridRt.offsetMax = new Vector2(-48f, -536f);

            GridLayoutGroup grid = gridRt.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(420f, 326f);
            grid.spacing = new Vector2(24f, 24f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperCenter;

            UpgradePanelView.UpgradeSlotBinding[] slots = new UpgradePanelView.UpgradeSlotBinding[4];
            slots[0] = CreateUpgradeCardSlot(gridRt, UpgradeType.Power, "POWER", icons.Power, font, ui, icons.Coin);
            slots[1] = CreateUpgradeCardSlot(gridRt, UpgradeType.Bounce, "BOUNCE", icons.Bounce, font, ui, icons.Coin);
            slots[2] = CreateUpgradeCardSlot(gridRt, UpgradeType.BoostForce, "BOOST", icons.Boost, font, ui, icons.Coin);
            slots[3] = CreateUpgradeCardSlot(gridRt, UpgradeType.Income, "INCOME", icons.Income, font, ui, icons.Coin);

            // 4. Primary CTA: PLAY AGAIN 3D Button (height 144px, 48px side & bottom margins)
            Button playBtn = Create3DButton(card, "PlayAgainButton", ui.Button3D, AccentGreen, "PLAY AGAIN", font, 46f, BgDark, out _, out TMP_Text playLabel);
            RectTransform playRt = (RectTransform)playBtn.transform;
            playRt.anchorMin = new Vector2(0f, 0f);
            playRt.anchorMax = new Vector2(1f, 0f);
            playRt.pivot = new Vector2(0.5f, 0f);
            playRt.offsetMin = new Vector2(48f, 48f);
            playRt.offsetMax = new Vector2(-48f, 192f);
            Stretch(playLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 10f), Vector2.zero);

            UpgradePanelView view = root.AddComponent<UpgradePanelView>();
            var so = new SerializedObject(view);
            so.FindProperty("_root").objectReferenceValue = root;
            so.FindProperty("_scrimCanvasGroup").objectReferenceValue = scrimCg;
            so.FindProperty("_cardTransform").objectReferenceValue = card;
            so.FindProperty("_distanceValueText").objectReferenceValue = distValue;
            so.FindProperty("_bestValueText").objectReferenceValue = bestValue;
            so.FindProperty("_newRecordBadge").objectReferenceValue = newRecBadge.gameObject;
            so.FindProperty("_earnedCoinsText").objectReferenceValue = earnedCoinsText;
            so.FindProperty("_doubleCoinsButton").objectReferenceValue = adBtn;
            so.FindProperty("_doubleCoinsLabel").objectReferenceValue = adLabel;
            so.FindProperty("_doubleCoinsBackground").objectReferenceValue = adBg;
            so.FindProperty("_playAgainButton").objectReferenceValue = playBtn;

            SerializedProperty slotsProp = so.FindProperty("_additionalSlots");
            slotsProp.arraySize = slots.Length;
            for (int i = 0; i < slots.Length; i++)
            {
                SerializedProperty el = slotsProp.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("Type").enumValueIndex = (int)slots[i].Type;
                el.FindPropertyRelative("FallbackTitle").stringValue = slots[i].FallbackTitle;
                el.FindPropertyRelative("Button").objectReferenceValue = slots[i].Button;
                el.FindPropertyRelative("TitleText").objectReferenceValue = slots[i].TitleText;
                el.FindPropertyRelative("LevelText").objectReferenceValue = slots[i].LevelText;
                el.FindPropertyRelative("DeltaText").objectReferenceValue = slots[i].DeltaText;
                el.FindPropertyRelative("CostText").objectReferenceValue = slots[i].CostText;
                el.FindPropertyRelative("IconImage").objectReferenceValue = slots[i].IconImage;
                el.FindPropertyRelative("CardBackground").objectReferenceValue = slots[i].CardBackground;
                el.FindPropertyRelative("GlowBorder").objectReferenceValue = slots[i].GlowBorder;
                el.FindPropertyRelative("CostBadgeBackground").objectReferenceValue = slots[i].CostBadgeBackground;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            SavePrefabAndCleanup(root, ResultUpgradePrefabPath);
        }

        private static UpgradePanelView.UpgradeSlotBinding CreateUpgradeCardSlot(
            RectTransform parent,
            UpgradeType type,
            string title,
            Sprite iconSprite,
            TMP_FontAsset font,
            NeonSlingUiAssetGenerator.UiSpriteSet ui,
            Sprite coinSprite)
        {
            RectTransform cardRt = NewRect("UpgradeCard_" + title, parent);
            Image cardBg = AddSlicedImage(cardRt.gameObject, ui.CardRounded, CardSurface, raycast: true);
            Button btn = cardRt.gameObject.AddComponent<Button>();
            btn.targetGraphic = cardBg;
            btn.transition = Selectable.Transition.None;
            cardRt.gameObject.AddComponent<TactileButtonFX>();

            Image glow = AddOverlayBorder(cardRt, ui.GlowBorder, GlowBlue);

            // Top-left Icon (76x76)
            RectTransform iconRt = NewRect("Icon", cardRt);
            iconRt.anchorMin = new Vector2(0f, 1f);
            iconRt.anchorMax = new Vector2(0f, 1f);
            iconRt.pivot = new Vector2(0f, 1f);
            iconRt.anchoredPosition = new Vector2(24f, -22f);
            iconRt.sizeDelta = new Vector2(76f, 76f);
            Image iconImg = AddIconImage(iconRt.gameObject, iconSprite, Color.white);

            // Top-right Level Pill
            RectTransform lvPill = NewRect("LevelPill", cardRt);
            lvPill.anchorMin = new Vector2(1f, 1f);
            lvPill.anchorMax = new Vector2(1f, 1f);
            lvPill.pivot = new Vector2(1f, 1f);
            lvPill.anchoredPosition = new Vector2(-22f, -24f);
            lvPill.sizeDelta = new Vector2(120f, 46f);
            AddSlicedImage(lvPill.gameObject, ui.PillBadge, BgDark, raycast: false, ppuMultiplier: 64f / 46f);
            TMP_Text levelText = CreateText(lvPill, "LevelText", font, "LV.1", 24f, TextMuted, TextAlignmentOptions.Center);
            StretchFull(levelText.rectTransform);

            // Middle: Title + Stat Delta
            TMP_Text titleText = CreateText(cardRt, "TitleText", font, title, 34f, TextPrimary, TextAlignmentOptions.MidlineLeft);
            titleText.rectTransform.anchorMin = new Vector2(0f, 1f);
            titleText.rectTransform.anchorMax = new Vector2(1f, 1f);
            titleText.rectTransform.pivot = new Vector2(0.5f, 1f);
            titleText.rectTransform.offsetMin = new Vector2(24f, -152f);
            titleText.rectTransform.offsetMax = new Vector2(-24f, -106f);

            TMP_Text deltaText = CreateText(cardRt, "DeltaText", font, "+2.6 SPD", 26f, AccentGreen, TextAlignmentOptions.MidlineLeft);
            deltaText.rectTransform.anchorMin = new Vector2(0f, 1f);
            deltaText.rectTransform.anchorMax = new Vector2(1f, 1f);
            deltaText.rectTransform.pivot = new Vector2(0.5f, 1f);
            deltaText.rectTransform.offsetMin = new Vector2(24f, -194f);
            deltaText.rectTransform.offsetMax = new Vector2(-24f, -154f);

            // Bottom: Cost 3D Footer Bar
            RectTransform costBar = NewRect("CostBar", cardRt);
            costBar.anchorMin = new Vector2(0f, 0f);
            costBar.anchorMax = new Vector2(1f, 0f);
            costBar.pivot = new Vector2(0.5f, 0f);
            costBar.offsetMin = new Vector2(20f, 20f);
            costBar.offsetMax = new Vector2(-20f, 108f);
            Image costBg = AddSlicedImage(costBar.gameObject, ui.Button3D, AccentGreen, raycast: false);

            RectTransform coinRt = NewRect("CoinIcon", costBar);
            coinRt.anchorMin = new Vector2(0f, 0.5f);
            coinRt.anchorMax = new Vector2(0f, 0.5f);
            coinRt.pivot = new Vector2(0f, 0.5f);
            coinRt.anchoredPosition = new Vector2(28f, 4f);
            coinRt.sizeDelta = new Vector2(44f, 44f);
            AddIconImage(coinRt.gameObject, coinSprite, Color.white);

            TMP_Text costText = CreateText(costBar, "CostText", font, "20", 34f, BgDark, TextAlignmentOptions.Center);
            Stretch(costText.rectTransform, Vector2.zero, Vector2.one, new Vector2(40f, 8f), new Vector2(-16f, 0f));

            return new UpgradePanelView.UpgradeSlotBinding
            {
                Type = type,
                FallbackTitle = title,
                Button = btn,
                TitleText = titleText,
                LevelText = levelText,
                DeltaText = deltaText,
                CostText = costText,
                IconImage = iconImg,
                CardBackground = cardBg,
                GlowBorder = glow,
                CostBadgeBackground = costBg
            };
        }

        private static void BuildShopPrefab(TMP_FontAsset font, NeonSlingUiAssetGenerator.UiSpriteSet ui, IconSet icons)
        {
            GameObject root = new GameObject("ShopPanel", typeof(RectTransform));
            StretchFull((RectTransform)root.transform);
            CanvasGroup scrimCg = root.AddComponent<CanvasGroup>();

            Image scrim = root.AddComponent<Image>();
            scrim.color = ScrimColor;
            scrim.raycastTarget = true;

            RectTransform safe = CreateSafeAreaChild(root.transform, "SafeArea", applyTop: true, applyBottom: true);

            RectTransform card = NewRect("ShopModalCard", safe);
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = Vector2.zero;
            card.sizeDelta = new Vector2(960f, 1500f);
            AddSlicedImage(card.gameObject, ui.CardRounded, BgDark, raycast: true);
            AddOverlayBorder(card, ui.GlowBorder, GlowBlue);

            // Header Row (48px outer padding on all sides)
            TMP_Text title = CreateText(card, "ShopTitle", font, "SKINS", 52f, TextPrimary, TextAlignmentOptions.MidlineLeft);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(0.45f, 1f);
            title.rectTransform.pivot = new Vector2(0f, 1f);
            title.rectTransform.offsetMin = new Vector2(48f, -152f);
            title.rectTransform.offsetMax = new Vector2(0f, -48f);

            // Coins Pill in Shop Header
            RectTransform coinsPill = NewRect("ShopCoinsPill", card);
            coinsPill.anchorMin = new Vector2(1f, 1f);
            coinsPill.anchorMax = new Vector2(1f, 1f);
            coinsPill.pivot = new Vector2(1f, 1f);
            coinsPill.anchoredPosition = new Vector2(-176f, -56f);
            coinsPill.sizeDelta = new Vector2(256f, 92f);
            float shopCoinsPpu = 64f / 92f;
            AddSlicedImage(coinsPill.gameObject, ui.PillBadge, CardSurface, raycast: false, ppuMultiplier: shopCoinsPpu);
            AddOverlayBorder(coinsPill, ui.PillBorder, new Color(GoldCoin.r, GoldCoin.g, GoldCoin.b, 0.72f), ppuMultiplier: shopCoinsPpu);

            RectTransform coinIconRt = NewRect("CoinIcon", coinsPill);
            coinIconRt.anchorMin = new Vector2(0f, 0.5f);
            coinIconRt.anchorMax = new Vector2(0f, 0.5f);
            coinIconRt.pivot = new Vector2(0f, 0.5f);
            coinIconRt.anchoredPosition = new Vector2(18f, 0f);
            coinIconRt.sizeDelta = new Vector2(52f, 52f);
            AddIconImage(coinIconRt.gameObject, icons.Coin, Color.white);

            TMP_Text coinsText = CreateText(coinsPill, "CoinsText", font, "0", 38f, GoldCoin, TextAlignmentOptions.MidlineLeft);
            Stretch(coinsText.rectTransform, Vector2.zero, Vector2.one, new Vector2(82f, 0f), new Vector2(-18f, 0f));

            // Close Button (108x108 >= 48dp, 48px top/right padding)
            Button closeBtn = Create3DButton(card, "CloseButton", ui.Button3D, PrimaryRed, "X", font, 44f, TextPrimary, out _, out TMP_Text closeLabel);
            RectTransform closeRt = (RectTransform)closeBtn.transform;
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-48f, -48f);
            closeRt.sizeDelta = new Vector2(108f, 108f);
            Stretch(closeLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 8f), Vector2.zero);

            // 2-Tab Bar ("BALLS" | "SLINGS")
            Button ballsTab = Create3DButton(card, "BallsTabButton", ui.Button3D, SecondaryBlue, "BALLS", font, 34f, TextPrimary, out Image ballsTabBg, out TMP_Text ballsTabLabel);
            RectTransform ballsRt = (RectTransform)ballsTab.transform;
            ballsRt.anchorMin = new Vector2(0f, 1f);
            ballsRt.anchorMax = new Vector2(0.5f, 1f);
            ballsRt.pivot = new Vector2(0.5f, 1f);
            ballsRt.offsetMin = new Vector2(48f, -288f);
            ballsRt.offsetMax = new Vector2(-12f, -180f);
            Stretch(ballsTabLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 8f), Vector2.zero);

            Button slingsTab = Create3DButton(card, "SlingsTabButton", ui.Button3D, CardSurface, "SLINGS", font, 34f, TextMuted, out Image slingsTabBg, out TMP_Text slingsTabLabel);
            RectTransform slingsRt = (RectTransform)slingsTab.transform;
            slingsRt.anchorMin = new Vector2(0.5f, 1f);
            slingsRt.anchorMax = new Vector2(1f, 1f);
            slingsRt.pivot = new Vector2(0.5f, 1f);
            slingsRt.offsetMin = new Vector2(12f, -288f);
            slingsRt.offsetMax = new Vector2(-48f, -180f);
            Stretch(slingsTabLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(0f, 8f), Vector2.zero);

            // 2x2 Grid of 4 Skin Cards (48px padding all around)
            RectTransform gridRt = NewRect("SkinsGrid", card);
            gridRt.anchorMin = new Vector2(0f, 0f);
            gridRt.anchorMax = new Vector2(1f, 1f);
            gridRt.offsetMin = new Vector2(48f, 48f);
            gridRt.offsetMax = new Vector2(-48f, -320f);

            GridLayoutGroup grid = gridRt.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(420f, 550f);
            grid.spacing = new Vector2(24f, 24f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperCenter;

            ShopPanelView.ShopCardSlot[] cardSlots = new ShopPanelView.ShopCardSlot[4];
            for (int i = 0; i < 4; i++)
            {
                cardSlots[i] = CreateShopCardSlot(gridRt, i, font, ui);
            }

            ShopPanelView view = root.AddComponent<ShopPanelView>();
            var so = new SerializedObject(view);
            so.FindProperty("_root").objectReferenceValue = root;
            so.FindProperty("_scrimCanvasGroup").objectReferenceValue = scrimCg;
            so.FindProperty("_cardTransform").objectReferenceValue = card;
            so.FindProperty("_coinsText").objectReferenceValue = coinsText;
            so.FindProperty("_ballsTabButton").objectReferenceValue = ballsTab;
            so.FindProperty("_ballsTabBg").objectReferenceValue = ballsTabBg;
            so.FindProperty("_ballsTabLabel").objectReferenceValue = ballsTabLabel;
            so.FindProperty("_slingsTabButton").objectReferenceValue = slingsTab;
            so.FindProperty("_slingsTabBg").objectReferenceValue = slingsTabBg;
            so.FindProperty("_slingsTabLabel").objectReferenceValue = slingsTabLabel;
            so.FindProperty("_closeButton").objectReferenceValue = closeBtn;
            so.FindProperty("_coinIconSprite").objectReferenceValue = icons.Coin;
            so.FindProperty("_adIconSprite").objectReferenceValue = icons.AdVideo;

            SerializedProperty slotsProp = so.FindProperty("_cardSlots");
            slotsProp.arraySize = cardSlots.Length;
            for (int i = 0; i < cardSlots.Length; i++)
            {
                SerializedProperty el = slotsProp.GetArrayElementAtIndex(i);
                el.FindPropertyRelative("Root").objectReferenceValue = cardSlots[i].Root;
                el.FindPropertyRelative("CardBackground").objectReferenceValue = cardSlots[i].CardBackground;
                el.FindPropertyRelative("EquippedGlow").objectReferenceValue = cardSlots[i].EquippedGlow;
                el.FindPropertyRelative("PreviewImage").objectReferenceValue = cardSlots[i].PreviewImage;
                el.FindPropertyRelative("NameText").objectReferenceValue = cardSlots[i].NameText;
                el.FindPropertyRelative("SubStatusText").objectReferenceValue = cardSlots[i].SubStatusText;
                el.FindPropertyRelative("ActionButton").objectReferenceValue = cardSlots[i].ActionButton;
                el.FindPropertyRelative("ActionBackground").objectReferenceValue = cardSlots[i].ActionBackground;
                el.FindPropertyRelative("ActionIcon").objectReferenceValue = cardSlots[i].ActionIcon;
                el.FindPropertyRelative("ActionLabel").objectReferenceValue = cardSlots[i].ActionLabel;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            SavePrefabAndCleanup(root, ShopPrefabPath);
        }

        private static ShopPanelView.ShopCardSlot CreateShopCardSlot(
            RectTransform parent,
            int index,
            TMP_FontAsset font,
            NeonSlingUiAssetGenerator.UiSpriteSet ui)
        {
            RectTransform cardRt = NewRect("SkinCard_" + index, parent);
            Image cardBg = AddSlicedImage(cardRt.gameObject, ui.CardRounded, CardSurface, raycast: false);
            Image glow = AddOverlayBorder(cardRt, ui.GlowBorder, SubtleBorder);

            // Preview Stage
            RectTransform stage = NewRect("PreviewStage", cardRt);
            stage.anchorMin = new Vector2(0f, 1f);
            stage.anchorMax = new Vector2(1f, 1f);
            stage.pivot = new Vector2(0.5f, 1f);
            stage.offsetMin = new Vector2(20f, -280f);
            stage.offsetMax = new Vector2(-20f, -20f);
            AddSlicedImage(stage.gameObject, ui.CardRounded, BgDark, raycast: false);

            RectTransform previewRt = NewRect("PreviewImage", stage);
            Stretch(previewRt, Vector2.zero, Vector2.one, new Vector2(28f, 24f), new Vector2(-28f, -24f));
            Image previewImg = previewRt.gameObject.AddComponent<Image>();
            previewImg.preserveAspect = true;
            previewImg.raycastTarget = false;

            // Name & Sub-status
            TMP_Text nameText = CreateText(cardRt, "NameText", font, "SKIN NAME", 30f, TextPrimary, TextAlignmentOptions.Center);
            nameText.rectTransform.anchorMin = new Vector2(0f, 1f);
            nameText.rectTransform.anchorMax = new Vector2(1f, 1f);
            nameText.rectTransform.pivot = new Vector2(0.5f, 1f);
            nameText.rectTransform.offsetMin = new Vector2(16f, -342f);
            nameText.rectTransform.offsetMax = new Vector2(-16f, -292f);

            TMP_Text subText = CreateText(cardRt, "SubStatusText", font, "OWNED", 22f, TextMuted, TextAlignmentOptions.Center);
            subText.rectTransform.anchorMin = new Vector2(0f, 1f);
            subText.rectTransform.anchorMax = new Vector2(1f, 1f);
            subText.rectTransform.pivot = new Vector2(0.5f, 1f);
            subText.rectTransform.offsetMin = new Vector2(16f, -384f);
            subText.rectTransform.offsetMax = new Vector2(-16f, -346f);

            // Action 3D Button (height 120px >= 48dp)
            Button actionBtn = Create3DButton(cardRt, "ActionButton", ui.Button3D, SecondaryBlue, "EQUIP", font, 28f, TextPrimary, out Image actionBg, out TMP_Text actionLabel);
            RectTransform actionRt = (RectTransform)actionBtn.transform;
            actionRt.anchorMin = new Vector2(0f, 0f);
            actionRt.anchorMax = new Vector2(1f, 0f);
            actionRt.pivot = new Vector2(0.5f, 0f);
            actionRt.offsetMin = new Vector2(20f, 20f);
            actionRt.offsetMax = new Vector2(-20f, 140f);
            Stretch(actionLabel.rectTransform, Vector2.zero, Vector2.one, new Vector2(16f, 8f), new Vector2(-16f, 0f));

            RectTransform actionIconRt = NewRect("ActionIcon", actionRt);
            actionIconRt.anchorMin = new Vector2(0f, 0.5f);
            actionIconRt.anchorMax = new Vector2(0f, 0.5f);
            actionIconRt.pivot = new Vector2(0f, 0.5f);
            actionIconRt.anchoredPosition = new Vector2(20f, 4f);
            actionIconRt.sizeDelta = new Vector2(42f, 42f);
            Image actionIcon = AddIconImage(actionIconRt.gameObject, null, Color.white);
            actionIconRt.gameObject.SetActive(false);

            return new ShopPanelView.ShopCardSlot
            {
                Root = cardRt.gameObject,
                CardBackground = cardBg,
                EquippedGlow = glow,
                PreviewImage = previewImg,
                NameText = nameText,
                SubStatusText = subText,
                ActionButton = actionBtn,
                ActionBackground = actionBg,
                ActionIcon = actionIcon,
                ActionLabel = actionLabel
            };
        }

        private static void BuildAdOverlayPrefab(TMP_FontAsset font, NeonSlingUiAssetGenerator.UiSpriteSet ui, IconSet icons)
        {
            GameObject root = new GameObject("AdOverlayPanel", typeof(RectTransform));
            StretchFull((RectTransform)root.transform);

            RectTransform overlayRoot = NewRect("OverlayRoot", (RectTransform)root.transform);
            StretchFull(overlayRoot);
            Image scrim = overlayRoot.gameObject.AddComponent<Image>();
            scrim.color = new Color(0.015f, 0.025f, 0.06f, 0.92f);
            scrim.raycastTarget = true;

            RectTransform card = NewRect("AdCard", overlayRoot);
            card.anchorMin = new Vector2(0.5f, 0.5f);
            card.anchorMax = new Vector2(0.5f, 0.5f);
            card.pivot = new Vector2(0.5f, 0.5f);
            card.anchoredPosition = Vector2.zero;
            card.sizeDelta = new Vector2(820f, 430f);
            AddSlicedImage(card.gameObject, ui.CardRounded, CardSurface, raycast: false);
            AddOverlayBorder(card, ui.GlowBorder, GlowGold);

            RectTransform iconRt = NewRect("AdIcon", card);
            iconRt.anchorMin = new Vector2(0.5f, 1f);
            iconRt.anchorMax = new Vector2(0.5f, 1f);
            iconRt.pivot = new Vector2(0.5f, 1f);
            iconRt.anchoredPosition = new Vector2(0f, -40f);
            iconRt.sizeDelta = new Vector2(96f, 96f);
            AddIconImage(iconRt.gameObject, icons.AdVideo, Color.white);

            TMP_Text title = CreateText(card, "Title", font, "WATCHING REWARDED AD...", 36f, TextPrimary, TextAlignmentOptions.Center);
            title.rectTransform.anchorMin = new Vector2(0f, 1f);
            title.rectTransform.anchorMax = new Vector2(1f, 1f);
            title.rectTransform.pivot = new Vector2(0.5f, 1f);
            title.rectTransform.anchoredPosition = new Vector2(0f, -156f);
            title.rectTransform.sizeDelta = new Vector2(-48f, 56f);

            // Progress Bar Track
            RectTransform track = NewRect("ProgressTrack", card);
            track.anchorMin = new Vector2(0f, 0f);
            track.anchorMax = new Vector2(1f, 0f);
            track.pivot = new Vector2(0.5f, 0f);
            track.offsetMin = new Vector2(48f, 112f);
            track.offsetMax = new Vector2(-48f, 168f);
            AddSlicedImage(track.gameObject, ui.BarTrack, BgDark, raycast: false, ppuMultiplier: 1f);

            RectTransform fillRt = NewRect("ProgressFill", track);
            Stretch(fillRt, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f));
            Image fillImg = fillRt.gameObject.AddComponent<Image>();
            fillImg.sprite = ui.BarFill;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.fillOrigin = (int)Image.OriginHorizontal.Left;
            fillImg.fillAmount = 0f;
            fillImg.color = GoldCoin;
            fillImg.raycastTarget = false;

            TMP_Text countdown = CreateText(card, "CountdownText", font, "1.2s", 34f, GoldCoin, TextAlignmentOptions.Center);
            countdown.rectTransform.anchorMin = new Vector2(0f, 0f);
            countdown.rectTransform.anchorMax = new Vector2(1f, 0f);
            countdown.rectTransform.pivot = new Vector2(0.5f, 0f);
            countdown.rectTransform.anchoredPosition = new Vector2(0f, 36f);
            countdown.rectTransform.sizeDelta = new Vector2(0f, 52f);

            overlayRoot.gameObject.SetActive(false);

            AdSimulationOverlay overlay = root.AddComponent<AdSimulationOverlay>();
            var so = new SerializedObject(overlay);
            so.FindProperty("_root").objectReferenceValue = overlayRoot.gameObject;
            so.FindProperty("_progressFill").objectReferenceValue = fillImg;
            so.FindProperty("_titleText").objectReferenceValue = title;
            so.FindProperty("_countdownText").objectReferenceValue = countdown;
            so.ApplyModifiedPropertiesWithoutUndo();

            SavePrefabAndCleanup(root, AdOverlayPrefabPath);
        }

        private static IconSet LoadIcons()
        {
            return new IconSet(
                AssetDatabase.LoadAssetAtPath<Sprite>(IconsDir + "/coin.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(IconsDir + "/icon_power.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(IconsDir + "/icon_bounce.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(IconsDir + "/icon_boost.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(IconsDir + "/icon_income.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(IconsDir + "/icon_shop.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(IconsDir + "/icon_ad_video.png"),
                AssetDatabase.LoadAssetAtPath<Sprite>(IconsDir + "/icon_sound.png"));
        }

        private static void SavePrefabAndCleanup(GameObject root, string prefabPath)
        {
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
        }

        private static RectTransform CreateSafeAreaChild(Transform parent, string name, bool applyTop, bool applyBottom)
        {
            RectTransform rt = NewRect(name, parent);
            StretchFull(rt);
            SafeAreaFitter fitter = rt.gameObject.AddComponent<SafeAreaFitter>();
            var so = new SerializedObject(fitter);
            so.FindProperty("_applyTop").boolValue = applyTop;
            so.FindProperty("_applyBottom").boolValue = applyBottom;
            so.FindProperty("_applyLeft").boolValue = true;
            so.FindProperty("_applyRight").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            return rt;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        private static Image AddSlicedImage(GameObject go, Sprite sprite, Color color, bool raycast, float ppuMultiplier = 1f)
        {
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = ppuMultiplier;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        private static Image AddOverlayBorder(RectTransform parent, Sprite borderSprite, Color color, float ppuMultiplier = 1f)
        {
            RectTransform rt = NewRect("GlowBorder", parent);
            StretchFull(rt);
            return AddSlicedImage(rt.gameObject, borderSprite, color, raycast: false, ppuMultiplier: ppuMultiplier);
        }

        private static Image AddIconImage(GameObject go, Sprite sprite, Color color)
        {
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static TMP_Text CreateText(
            Transform parent,
            string name,
            TMP_FontAsset font,
            string content,
            float fontSize,
            Color color,
            TextAlignmentOptions alignment)
        {
            RectTransform rt = NewRect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            tmp.enableAutoSizing = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            return tmp;
        }

        private static Button Create3DButton(
            Transform parent,
            string name,
            Sprite btn3dSprite,
            Color bgColor,
            string label,
            TMP_FontAsset font,
            float fontSize,
            Color textColor,
            out Image bgImage,
            out TMP_Text labelText)
        {
            RectTransform rt = NewRect(name, parent);
            bgImage = AddSlicedImage(rt.gameObject, btn3dSprite, bgColor, raycast: true);
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bgImage;
            btn.transition = Selectable.Transition.None;
            rt.gameObject.AddComponent<TactileButtonFX>();

            if (!string.IsNullOrEmpty(label))
            {
                labelText = CreateText(rt, "Label", font, label, fontSize, textColor, TextAlignmentOptions.Center);
                StretchFull(labelText.rectTransform);
            }
            else
            {
                labelText = null;
            }

            return btn;
        }

        private static bool NeedsPhase45UiUpgrade()
        {
            Sprite pillBorder = AssetDatabase.LoadAssetAtPath<Sprite>(NeonSlingUiAssetGenerator.PillBorderPath);
            if (pillBorder == null) return true;

            GameObject hudPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HudPrefabPath);
            if (hudPrefab == null) return true;

            Transform coinsBorder = hudPrefab.transform.Find("SafeArea/TopBar/CoinsPill/GlowBorder");
            if (coinsBorder == null) return true;

            Image img = coinsBorder.GetComponent<Image>();
            if (img == null || img.sprite != pillBorder) return true;

            Sprite glowBorder = AssetDatabase.LoadAssetAtPath<Sprite>(NeonSlingUiAssetGenerator.GlowBorderPath);
            GameObject powerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PowerMeterPrefabPath);
            if (powerPrefab == null || glowBorder == null) return true;

            Transform trackBorder = powerPrefab.transform.Find("SafeArea/PowerMeterContainer/BarTrack/GlowBorder");
            if (trackBorder == null) return true;

            Image trackBorderImg = trackBorder.GetComponent<Image>();
            return trackBorderImg == null || trackBorderImg.sprite != glowBorder;
        }

        private static bool SetRef(SerializedObject so, string propName, Object value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop == null || prop.objectReferenceValue == value) return false;
            prop.objectReferenceValue = value;
            return true;
        }
    }
}
