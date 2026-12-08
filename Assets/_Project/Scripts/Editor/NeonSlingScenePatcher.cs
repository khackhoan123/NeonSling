using NeonSling.Core;
using NeonSling.Runtime.Config;
using NeonSling.Runtime.Feedback;
using NeonSling.Runtime.Gameplay;
using NeonSling.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonSling.Editor
{
    /// <summary>
    /// Non-destructive in-place scene and asset patcher for Main.unity (Phase 1 -> Phase 2 -> Phase 3).
    /// - Configures TextureImporter settings (Sprite 2D and UI) for all Phase 3 PNG sprites.
    /// - Updates CosmeticSkinSO assets (4 Ball Skins + 4 Cyber Sling-Cannon Skins) and CosmeticCatalog.asset.
    /// - Builds & wires SlingLauncherController (42 deg incline, dual glowing LineRenderer energy bands, recoil)
    ///   in place of legacy stickman StrikerController without rebuilding Main.unity.
    /// - Wires crisp UI icons onto HUD, UpgradePanel buttons, and Coin prefab.
    /// </summary>
    public static class NeonSlingScenePatcher
    {
        private const string MainScenePath = "Assets/_Project/Scenes/Main.unity";
        private const string BalanceAssetPath = "Assets/_Project/Resources/SlingBalanceConfig.asset";
        private const string SkinsDir = "Assets/_Project/Config/Skins";
        private const string CatalogPath = "Assets/_Project/Resources/CosmeticCatalog.asset";
        private const string SpriteSkinsDir = "Assets/_Project/Sprites/Skins";
        private const string SpriteIconsDir = "Assets/_Project/Sprites/Icons";
        private const string CoinPrefabPath = "Assets/_Project/Prefabs/Coin.prefab";

        [InitializeOnLoadMethod]
        private static void RegisterAutoPatchCheck()
        {
            EditorApplication.delayCall += TryAutoPatchLoadedMainScene;
        }

        [MenuItem("Tools/NeonSling/Patch Main Scene References (Safe In-Place)")]
        public static void PatchMainSceneInPlaceMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[NeonSling] Exit Play Mode before patching scene references.");
                return;
            }

            EnsurePhase3SpritesImported();
            EnsureCosmeticAssets();
            PatchCoinPrefabSprite();

            Scene activeScene = SceneManager.GetActiveScene();
            bool openedTemporarily = false;
            Scene targetScene = activeScene;

            if (activeScene.path != MainScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return;
                }
                targetScene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
                openedTemporarily = true;
            }

            int changes = PatchSceneObjectsInPlace(targetScene, logResult: true);
            if (changes > 0 || openedTemporarily)
            {
                EditorSceneManager.SaveScene(targetScene);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Batch-mode safe entry point (no UI dialogs) for CI / command-line verification and patching.
        /// </summary>
        public static void RunBatchPatchMainScene()
        {
            EnsurePhase3SpritesImported();
            EnsureCosmeticAssets();
            PatchCoinPrefabSprite();
            NeonSlingBackgroundGenerator.EnsureBackgroundSprites(forceRegenerate: false);

            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            int changes = PatchSceneObjectsInPlace(scene, logResult: true);
            if (changes > 0)
            {
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[NeonSling] RunBatchPatchMainScene complete (sceneChanges={changes}).");
        }

        /// <summary>
        /// Batch-mode entry point for Phase 4.5 Visual & Background Polish:
        /// regenerates crisp 9-slice UI sprites, rebuilds UI prefabs, generates seamless cyberpunk
        /// stadium parallax sprites, and patches Main.unity safely in-place.
        /// </summary>
        public static void RunBatchPhase45RebuildAndPatch()
        {
            EnsurePhase3SpritesImported();
            EnsureCosmeticAssets();
            PatchCoinPrefabSprite();
            NeonSlingBackgroundGenerator.EnsureBackgroundSprites(forceRegenerate: true);
            NeonSlingPhase4UiBuilder.EnsureAllUiPrefabs(forceRebuild: true);

            Scene scene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Single);
            int changes = PatchSceneObjectsInPlace(scene, logResult: true);
            if (changes > 0)
            {
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[NeonSling] RunBatchPhase45RebuildAndPatch complete (sceneChanges={changes}).");
        }

        private static void TryAutoPatchLoadedMainScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            EnsurePhase3SpritesImported();
            EnsureCosmeticAssets();
            PatchCoinPrefabSprite();

            Scene activeScene = SceneManager.GetActiveScene();
            if (!activeScene.IsValid() || !activeScene.isLoaded || activeScene.path != MainScenePath)
            {
                return;
            }

            int changes = PatchSceneObjectsInPlace(activeScene, logResult: true);
            if (changes > 0 && !activeScene.isDirty)
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
            }
            if (changes > 0)
            {
                EditorSceneManager.SaveScene(activeScene);
            }
        }

        private static int PatchSceneObjectsInPlace(Scene scene, bool logResult)
        {
            if (!scene.IsValid() || !scene.isLoaded)
            {
                return 0;
            }

            int modifiedCount = 0;
            SlingBalanceSO balance = AssetDatabase.LoadAssetAtPath<SlingBalanceSO>(BalanceAssetPath);
            CameraFollowZoom cameraRig = Object.FindAnyObjectByType<CameraFollowZoom>();

            ParallaxStadiumBackground parallax = Object.FindAnyObjectByType<ParallaxStadiumBackground>();
            if (parallax != null && cameraRig != null)
            {
                var so = new SerializedObject(parallax);
                SerializedProperty camProp = so.FindProperty("_cameraTransform");
                if (camProp != null && camProp.objectReferenceValue != cameraRig.transform)
                {
                    Undo.RecordObject(parallax, "Bind Parallax to CameraRig");
                    camProp.objectReferenceValue = cameraRig.transform;
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(parallax);
                    modifiedCount++;
                }
            }

            if (balance != null)
            {
                modifiedCount += BindBalanceIfMissing(Object.FindAnyObjectByType<GameManager>(FindObjectsInactive.Include), balance);
                modifiedCount += BindBalanceIfMissing(Object.FindAnyObjectByType<WorldSpawner>(FindObjectsInactive.Include), balance);
                modifiedCount += BindBalanceIfMissing(Object.FindAnyObjectByType<HitStopController>(FindObjectsInactive.Include), balance);
            }

            modifiedCount += PatchPhase2(scene);
            modifiedCount += PatchPhase3CyberLauncherAndVisuals(scene, balance);
            modifiedCount += NeonSlingPhase4UiBuilder.PatchPhase4UiInScene(scene);
            modifiedCount += PatchPhase45BackgroundAndFraming(scene);

            if (modifiedCount > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                if (logResult)
                {
                    Debug.Log($"[NeonSling] Safely patched {modifiedCount} reference(s) in-place in {scene.path}.");
                }
            }

            return modifiedCount;
        }

        private static void EnsurePhase3SpritesImported()
        {
            string[] skinFiles =
            {
                "ball_neon_soccer.png",
                "ball_fireball.png",
                "ball_frost_orb.png",
                "ball_plasma_volt.png",
                "sling_cyber_neon.png",
                "sling_inferno.png",
                "sling_cryo.png",
                "sling_golden_apex.png"
            };

            for (int i = 0; i < skinFiles.Length; i++)
            {
                string path = SpriteSkinsDir + "/" + skinFiles[i];
                bool isBall = skinFiles[i].StartsWith("ball_", System.StringComparison.Ordinal);
                EnsureSpriteImporterSettings(path, isBall ? 512f : 210f);
            }

            string[] iconFiles =
            {
                "coin.png",
                "icon_power.png",
                "icon_bounce.png",
                "icon_boost.png",
                "icon_income.png",
                "icon_shop.png",
                "icon_ad_video.png",
                "icon_sound.png"
            };

            for (int i = 0; i < iconFiles.Length; i++)
            {
                string path = SpriteIconsDir + "/" + iconFiles[i];
                EnsureSpriteImporterSettings(path, 256f);
            }
        }

        private static void EnsureSpriteImporterSettings(string assetPath, float targetPpu)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);

            bool needsReimport =
                importer.textureType != TextureImporterType.Sprite ||
                importer.spriteImportMode != SpriteImportMode.Single ||
                !importer.alphaIsTransparency ||
                importer.mipmapEnabled ||
                importer.textureCompression != TextureImporterCompression.Uncompressed ||
                settings.spriteMeshType != SpriteMeshType.FullRect ||
                Mathf.Abs(importer.spritePixelsPerUnit - targetPpu) > 0.01f;

            if (!needsReimport) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit = targetPpu;

            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteAlignment = (int)SpriteAlignment.Center;
            settings.spritePivot = new Vector2(0.5f, 0.5f);
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static void PatchCoinPrefabSprite()
        {
            Sprite coinSprite = LoadSprite(SpriteIconsDir + "/coin.png");
            if (coinSprite == null) return;

            GameObject coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CoinPrefabPath);
            if (coinPrefab == null) return;

            SpriteRenderer sr = coinPrefab.GetComponent<SpriteRenderer>();
            if (sr != null && (sr.sprite != coinSprite || sr.color != Color.white))
            {
                sr.sprite = coinSprite;
                sr.color = Color.white;
                EditorUtility.SetDirty(coinPrefab);
            }
        }

        private static int PatchPhase2(Scene scene)
        {
            int changes = 0;
            CosmeticCatalogSO catalog = EnsureCosmeticAssets();

            GameManager gm = Object.FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
            if (gm == null) return 0;

            var gmSo = new SerializedObject(gm);
            SerializedProperty catalogProp = gmSo.FindProperty("_cosmeticCatalog");
            if (catalog != null && catalogProp != null && catalogProp.objectReferenceValue != catalog)
            {
                Undo.RecordObject(gm, "Bind Cosmetic Catalog");
                catalogProp.objectReferenceValue = catalog;
                gmSo.ApplyModifiedProperties();
                EditorUtility.SetDirty(gm);
                changes++;
            }

            return changes;
        }

        private static int PatchPhase3CyberLauncherAndVisuals(Scene scene, SlingBalanceSO balance)
        {
            int changes = 0;

            GameManager gm = Object.FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
            BallController ball = Object.FindAnyObjectByType<BallController>(FindObjectsInactive.Include);
            ParticleFeedback particleFeedback = Object.FindAnyObjectByType<ParticleFeedback>(FindObjectsInactive.Include);
            StrikerController legacyStriker = Object.FindAnyObjectByType<StrikerController>(FindObjectsInactive.Include);
            HudView hud = Object.FindAnyObjectByType<HudView>(FindObjectsInactive.Include);
            UpgradePanelView upgradePanel = Object.FindAnyObjectByType<UpgradePanelView>(FindObjectsInactive.Include);

            if (gm == null) return 0;

            float aimAngle = balance != null ? balance.LaunchAngleDegrees : 42f;
            Vector3 startPos = gm.StartPosition;

            // 1. Deactivate legacy stickman Striker cleanly in-place
            if (legacyStriker != null && legacyStriker.gameObject.activeSelf)
            {
                Undo.RecordObject(legacyStriker.gameObject, "Deactivate Legacy Stickman Striker");
                legacyStriker.gameObject.SetActive(false);
                EditorUtility.SetDirty(legacyStriker.gameObject);
                changes++;
            }

            // 2. Ensure Cyber Sling-Cannon (SlingLauncherController) exists and is wired
            SlingLauncherController launcher = Object.FindAnyObjectByType<SlingLauncherController>(FindObjectsInactive.Include);
            Sprite defaultSlingSprite = LoadSprite(SpriteSkinsDir + "/sling_cyber_neon.png");
            Sprite squareSprite = LoadSprite("Assets/_Project/Sprites/Square.png");

            if (launcher == null)
            {
                launcher = CreateCyberSlingLauncherInScene(startPos, aimAngle, defaultSlingSprite, squareSprite);
                changes++;
            }
            else
            {
                changes += EnsureCyberSlingLauncherVisuals(launcher, startPos, aimAngle, defaultSlingSprite);
            }

            // 3. Wire GameManager -> _launcher & _particleFeedback
            var gmSo = new SerializedObject(gm);
            SerializedProperty launcherProp = gmSo.FindProperty("_launcher");
            SerializedProperty pfProp = gmSo.FindProperty("_particleFeedback");
            bool gmChanged = false;

            if (launcherProp != null && launcherProp.objectReferenceValue != launcher)
            {
                launcherProp.objectReferenceValue = launcher;
                gmChanged = true;
            }
            if (pfProp != null && particleFeedback != null && pfProp.objectReferenceValue != particleFeedback)
            {
                pfProp.objectReferenceValue = particleFeedback;
                gmChanged = true;
            }
            if (gmChanged)
            {
                Undo.RecordObject(gm, "Bind SlingLauncherController & ParticleFeedback");
                gmSo.ApplyModifiedProperties();
                EditorUtility.SetDirty(gm);
                changes++;
            }

            // 4. Update Ball default SpriteRenderer to ball_neon_soccer.png
            Sprite defaultBallSprite = LoadSprite(SpriteSkinsDir + "/ball_neon_soccer.png");
            if (ball != null && defaultBallSprite != null)
            {
                SpriteRenderer ballSr = ball.GetComponent<SpriteRenderer>();
                if (ballSr != null && ballSr.sprite != defaultBallSprite)
                {
                    Undo.RecordObject(ballSr, "Set Cyber Neon Ball Sprite");
                    ballSr.sprite = defaultBallSprite;
                    ballSr.color = Color.white;
                    EditorUtility.SetDirty(ballSr);
                    changes++;
                }
            }

            // 5. Phase 4 UI Prefabs (HUDPanel, PowerMeterPanel, ResultUpgradePanel, ShopPanel, AdOverlayPanel)
            //    own all UI icons & 9-slice layouts; legacy Phase 3 icon injection is superseded.
            return changes;
        }

        private static SlingLauncherController CreateCyberSlingLauncherInScene(
            Vector3 ballStartPos,
            float aimAngleDegrees,
            Sprite defaultSlingSprite,
            Sprite squareSprite)
        {
            var rootGo = new GameObject("CyberSlingLauncher");
            Undo.RegisterCreatedObjectUndo(rootGo, "Create CyberSlingLauncher");

            // Position the cannon so its forward prong midpoint sits right around ballStartPos
            float rad = aimAngleDegrees * Mathf.Deg2Rad;
            Vector3 aimDir = new Vector3(Mathf.Cos(rad), Mathf.Sin(rad), 0f);
            Vector3 rootPos = ballStartPos - aimDir * 0.72f;
            rootGo.transform.position = rootPos;

            // Grounded futuristic turret base / pedestal anchored on the pitch (top of ground is y = -3.0)
            var pedestalGo = new GameObject("TurretPedestal");
            pedestalGo.transform.SetParent(rootGo.transform, false);
            float groundTopY = -2.98f;
            float pedestalHeight = Mathf.Max(0.32f, rootPos.y - groundTopY + 0.12f);
            pedestalGo.transform.localPosition = new Vector3(-0.08f, (groundTopY - rootPos.y) + pedestalHeight * 0.45f, 0f);
            pedestalGo.transform.localScale = new Vector3(0.72f, pedestalHeight, 1f);
            var pedestalSr = pedestalGo.AddComponent<SpriteRenderer>();
            pedestalSr.sprite = squareSprite;
            pedestalSr.color = new Color(0.11f, 0.24f, 0.34f, 1f);
            pedestalSr.sortingOrder = 3;

            var basePlateGo = new GameObject("TurretBasePlate");
            basePlateGo.transform.SetParent(rootGo.transform, false);
            basePlateGo.transform.localPosition = new Vector3(-0.06f, (groundTopY - rootPos.y) + 0.07f, 0f);
            basePlateGo.transform.localScale = new Vector3(1.28f, 0.15f, 1f);
            var plateSr = basePlateGo.AddComponent<SpriteRenderer>();
            plateSr.sprite = squareSprite;
            plateSr.color = new Color(0.16f, 0.88f, 0.95f, 0.9f);
            plateSr.sortingOrder = 4;

            // Rotating 42-degree BarrelPivot
            var barrelPivotGo = new GameObject("BarrelPivot");
            barrelPivotGo.transform.SetParent(rootGo.transform, false);
            barrelPivotGo.transform.localPosition = Vector3.zero;
            barrelPivotGo.transform.localRotation = Quaternion.Euler(0f, 0f, aimAngleDegrees);

            var bodyGo = new GameObject("CannonBody");
            bodyGo.transform.SetParent(barrelPivotGo.transform, false);
            bodyGo.transform.localPosition = Vector3.zero;
            bodyGo.transform.localScale = Vector3.one;
            var bodySr = bodyGo.AddComponent<SpriteRenderer>();
            bodySr.sprite = defaultSlingSprite;
            bodySr.color = Color.white;
            bodySr.sortingOrder = 7;

            // Prong emitter tips in local unrotated horizontal cannon space (right-facing Y-fork prongs)
            var upperTipGo = new GameObject("UpperProngTip");
            upperTipGo.transform.SetParent(barrelPivotGo.transform, false);
            upperTipGo.transform.localPosition = new Vector3(0.84f, 0.44f, 0f);

            var lowerTipGo = new GameObject("LowerProngTip");
            lowerTipGo.transform.SetParent(barrelPivotGo.transform, false);
            lowerTipGo.transform.localPosition = new Vector3(0.84f, -0.44f, 0f);

            var pocketAnchorGo = new GameObject("RestPocketAnchor");
            pocketAnchorGo.transform.SetParent(rootGo.transform, true);
            pocketAnchorGo.transform.position = ballStartPos;

            Material bandMat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
            LineRenderer upperBand = CreateEnergyBand(rootGo.transform, "UpperEnergyBand", bandMat, 5);
            LineRenderer lowerBand = CreateEnergyBand(rootGo.transform, "LowerEnergyBand", bandMat, 6);

            var controller = rootGo.AddComponent<SlingLauncherController>();
            var so = new SerializedObject(controller);
            so.FindProperty("_barrelPivot").objectReferenceValue = barrelPivotGo.transform;
            so.FindProperty("_bodyRenderer").objectReferenceValue = bodySr;
            so.FindProperty("_pedestalRenderer").objectReferenceValue = pedestalSr;
            so.FindProperty("_upperProngTip").objectReferenceValue = upperTipGo.transform;
            so.FindProperty("_lowerProngTip").objectReferenceValue = lowerTipGo.transform;
            so.FindProperty("_restPocketAnchor").objectReferenceValue = pocketAnchorGo.transform;
            so.FindProperty("_upperBand").objectReferenceValue = upperBand;
            so.FindProperty("_lowerBand").objectReferenceValue = lowerBand;
            so.FindProperty("_aimAngleDegrees").floatValue = aimAngleDegrees;
            so.ApplyModifiedProperties();

            controller.ResetLauncher(ballStartPos, aimAngleDegrees);
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static int EnsureCyberSlingLauncherVisuals(
            SlingLauncherController launcher,
            Vector3 ballStartPos,
            float aimAngleDegrees,
            Sprite defaultSlingSprite)
        {
            int changes = 0;
            var so = new SerializedObject(launcher);
            SerializedProperty bodyProp = so.FindProperty("_bodyRenderer");
            if (bodyProp != null && bodyProp.objectReferenceValue is SpriteRenderer sr && sr.sprite == null && defaultSlingSprite != null)
            {
                Undo.RecordObject(sr, "Assign Default Sling Cannon Sprite");
                sr.sprite = defaultSlingSprite;
                EditorUtility.SetDirty(sr);
                changes++;
            }

            SerializedProperty angleProp = so.FindProperty("_aimAngleDegrees");
            if (angleProp != null && Mathf.Abs(angleProp.floatValue - aimAngleDegrees) > 0.01f)
            {
                Undo.RecordObject(launcher, "Sync Sling Launcher Aim Angle");
                angleProp.floatValue = aimAngleDegrees;
                so.ApplyModifiedProperties();
                launcher.ResetLauncher(ballStartPos, aimAngleDegrees);
                EditorUtility.SetDirty(launcher);
                changes++;
            }

            return changes;
        }

        private static LineRenderer CreateEnergyBand(Transform parent, string name, Material mat, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            lr.numCapVertices = 4;
            lr.startWidth = 0.07f;
            lr.endWidth = 0.06f;
            lr.sortingOrder = sortingOrder;
            if (mat != null) lr.sharedMaterial = mat;
            Color cyan = new Color(0.18f, 0.95f, 0.88f, 0.92f);
            lr.startColor = cyan;
            lr.endColor = Color.white;
            return lr;
        }

        private static int PatchHudIcons(HudView hud)
        {
            int changes = 0;

            // 1. Coin Icon next to CoinsText
            Sprite coinIcon = LoadSprite(SpriteIconsDir + "/coin.png");
            if (coinIcon != null && hud.transform.Find("HudCoinIcon") == null)
            {
                var coinGo = new GameObject("HudCoinIcon", typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(coinGo, "Add HudCoinIcon");
                coinGo.transform.SetParent(hud.transform, false);
                var rt = (RectTransform)coinGo.transform;
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-435f, -65f);
                rt.sizeDelta = new Vector2(54f, 54f);
                var img = coinGo.GetComponent<Image>();
                img.sprite = coinIcon;
                img.preserveAspect = true;
                img.raycastTarget = false;
                changes++;
            }

            // 2. Sound Toggle Button at top-right below CoinsText
            Sprite soundIcon = LoadSprite(SpriteIconsDir + "/icon_sound.png");
            var hudSo = new SerializedObject(hud);
            SerializedProperty soundBtnProp = hudSo.FindProperty("_soundToggleButton");
            if (soundIcon != null && soundBtnProp != null && soundBtnProp.objectReferenceValue == null)
            {
                Transform existing = hud.transform.Find("SoundToggleBtn");
                GameObject btnGo;
                if (existing != null)
                {
                    btnGo = existing.gameObject;
                }
                else
                {
                    btnGo = new GameObject("SoundToggleBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                    Undo.RegisterCreatedObjectUndo(btnGo, "Add SoundToggleBtn");
                    btnGo.transform.SetParent(hud.transform, false);
                    var rt = (RectTransform)btnGo.transform;
                    rt.anchorMin = new Vector2(1f, 1f);
                    rt.anchorMax = new Vector2(1f, 1f);
                    rt.anchoredPosition = new Vector2(-72f, -145f);
                    rt.sizeDelta = new Vector2(84f, 84f);

                    var bgImg = btnGo.GetComponent<Image>();
                    bgImg.color = new Color(0.08f, 0.14f, 0.28f, 0.82f);

                    var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                    iconGo.transform.SetParent(btnGo.transform, false);
                    var iconRt = (RectTransform)iconGo.transform;
                    iconRt.anchorMin = new Vector2(0.14f, 0.14f);
                    iconRt.anchorMax = new Vector2(0.86f, 0.86f);
                    iconRt.offsetMin = Vector2.zero;
                    iconRt.offsetMax = Vector2.zero;
                    var iconImg = iconGo.GetComponent<Image>();
                    iconImg.sprite = soundIcon;
                    iconImg.preserveAspect = true;
                    iconImg.raycastTarget = false;
                }

                Button btn = btnGo.GetComponent<Button>();
                Transform iconChild = btnGo.transform.Find("Icon");
                Image targetIcon = iconChild != null ? iconChild.GetComponent<Image>() : btnGo.GetComponent<Image>();

                Undo.RecordObject(hud, "Bind HUD Sound Toggle");
                soundBtnProp.objectReferenceValue = btn;
                SerializedProperty soundImgProp = hudSo.FindProperty("_soundIconImage");
                if (soundImgProp != null) soundImgProp.objectReferenceValue = targetIcon;
                hudSo.ApplyModifiedProperties();
                EditorUtility.SetDirty(hud);
                changes++;
            }

            return changes;
        }

        private static int PatchUpgradePanelIcons(UpgradePanelView panel)
        {
            int changes = 0;
            var so = new SerializedObject(panel);

            changes += AttachButtonIconIfMissing(so.FindProperty("_powerButton")?.objectReferenceValue as Button, LoadSprite(SpriteIconsDir + "/icon_power.png"));
            changes += AttachButtonIconIfMissing(so.FindProperty("_bounceButton")?.objectReferenceValue as Button, LoadSprite(SpriteIconsDir + "/icon_bounce.png"));
            changes += AttachButtonIconIfMissing(so.FindProperty("_boostButton")?.objectReferenceValue as Button, LoadSprite(SpriteIconsDir + "/icon_boost.png"));
            changes += AttachButtonIconIfMissing(so.FindProperty("_incomeButton")?.objectReferenceValue as Button, LoadSprite(SpriteIconsDir + "/icon_income.png"));
            changes += AttachButtonIconIfMissing(so.FindProperty("_doubleCoinsButton")?.objectReferenceValue as Button, LoadSprite(SpriteIconsDir + "/icon_ad_video.png"));
            changes += AttachButtonIconIfMissing(so.FindProperty("_shopButton")?.objectReferenceValue as Button, LoadSprite(SpriteIconsDir + "/icon_shop.png"));

            return changes;
        }

        private static int AttachButtonIconIfMissing(Button btn, Sprite iconSprite)
        {
            if (btn == null || iconSprite == null) return 0;

            Transform existing = btn.transform.Find("BtnIcon");
            if (existing != null)
            {
                Image existingImg = existing.GetComponent<Image>();
                if (existingImg != null && existingImg.sprite != iconSprite)
                {
                    Undo.RecordObject(existingImg, "Update Button Icon Sprite");
                    existingImg.sprite = iconSprite;
                    EditorUtility.SetDirty(existingImg);
                    return 1;
                }
                return 0;
            }

            var iconGo = new GameObject("BtnIcon", typeof(RectTransform), typeof(Image));
            Undo.RegisterCreatedObjectUndo(iconGo, "Add Button Icon");
            iconGo.transform.SetParent(btn.transform, false);
            var rt = (RectTransform)iconGo.transform;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.anchoredPosition = new Vector2(64f, 0f);
            rt.sizeDelta = new Vector2(82f, 82f);

            var img = iconGo.GetComponent<Image>();
            img.sprite = iconSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return 1;
        }

        private static void MoveButton(Button btn, float y)
        {
            if (btn == null) return;
            var rt = (RectTransform)btn.transform;
            rt.anchoredPosition = new Vector2(0f, y);
        }

        private static Button CloneButton(Button source, string name, string label, float y, Color color)
        {
            GameObject go = Object.Instantiate(source.gameObject, source.transform.parent, false);
            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            go.name = name;
            ((RectTransform)go.transform).anchoredPosition = new Vector2(0f, y);
            go.GetComponent<Image>().color = color;
            go.GetComponentInChildren<TMP_Text>(true).text = label;
            return go.GetComponent<Button>();
        }

        private static CosmeticCatalogSO EnsureCosmeticAssets()
        {
            if (!AssetDatabase.IsValidFolder(SkinsDir))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Config", "Skins");
            }

            // Migrate legacy Phase 2 asset files in-place (preserving GUIDs!) if they still have Phase 2 names
            RenameSkinAssetPreservingGuid("ball_cyber_plasma", "ball_fireball");
            RenameSkinAssetPreservingGuid("ball_supernova", "ball_plasma_volt");
            RenameSkinAssetPreservingGuid("launcher_golden_boot", "launcher_inferno");
            RenameSkinAssetPreservingGuid("launcher_mecha_leg", "launcher_golden_apex");

            Sprite sBallNeon = LoadSprite(SpriteSkinsDir + "/ball_neon_soccer.png");
            Sprite sBallFire = LoadSprite(SpriteSkinsDir + "/ball_fireball.png");
            Sprite sBallFrost = LoadSprite(SpriteSkinsDir + "/ball_frost_orb.png");
            Sprite sBallPlasma = LoadSprite(SpriteSkinsDir + "/ball_plasma_volt.png");

            Sprite sSlingNeon = LoadSprite(SpriteSkinsDir + "/sling_cyber_neon.png");
            Sprite sSlingInferno = LoadSprite(SpriteSkinsDir + "/sling_inferno.png");
            Sprite sSlingCryo = LoadSprite(SpriteSkinsDir + "/sling_cryo.png");
            Sprite sSlingGolden = LoadSprite(SpriteSkinsDir + "/sling_golden_apex.png");

            var skins = new[]
            {
                // 4 Ball Skins (Neon Cyan / Fire Orange-Red / Frost White-Blue / Plasma Purple-Pink)
                CreateOrUpdateSkin(
                    assetFileName: "ball_default",
                    skinId: CosmeticCatalogSO.DefaultBallSkinId,
                    displayName: "Neon Cyber Soccer",
                    category: CosmeticCategory.Ball,
                    method: UnlockMethod.Default,
                    coinCost: 0,
                    requiredAds: 0,
                    sprite: sBallNeon,
                    primaryColor: Color.white,
                    accentColor: new Color(0.05f, 0.96f, 1f, 1f),
                    particleColor: new Color(0.10f, 0.95f, 1f, 1f),
                    bandColor: new Color(0.10f, 0.95f, 1f, 1f),
                    trailGradient: MakeThreeStopGradient(
                        new Color(0.55f, 1f, 1f),
                        new Color(0.0f, 0.88f, 1f),
                        new Color(0.05f, 0.42f, 0.95f))),

                CreateOrUpdateSkin(
                    assetFileName: "ball_fireball",
                    skinId: "ball_fireball",
                    displayName: "Blazing Fireball",
                    category: CosmeticCategory.Ball,
                    method: UnlockMethod.Coins,
                    coinCost: 150,
                    requiredAds: 0,
                    sprite: sBallFire,
                    primaryColor: Color.white,
                    accentColor: new Color(1f, 0.48f, 0.08f, 1f),
                    particleColor: new Color(1f, 0.45f, 0.10f, 1f),
                    bandColor: new Color(1f, 0.45f, 0.10f, 1f),
                    trailGradient: MakeThreeStopGradient(
                        new Color(1f, 0.92f, 0.25f),
                        new Color(1f, 0.45f, 0.08f),
                        new Color(0.92f, 0.12f, 0.06f))),

                CreateOrUpdateSkin(
                    assetFileName: "ball_frost_orb",
                    skinId: "ball_frost_orb",
                    displayName: "Cryo Frost Orb",
                    category: CosmeticCategory.Ball,
                    method: UnlockMethod.Coins,
                    coinCost: 260,
                    requiredAds: 0,
                    sprite: sBallFrost,
                    primaryColor: Color.white,
                    accentColor: new Color(0.58f, 0.92f, 1f, 1f),
                    particleColor: new Color(0.68f, 0.95f, 1f, 1f),
                    bandColor: new Color(0.58f, 0.92f, 1f, 1f),
                    trailGradient: MakeThreeStopGradient(
                        new Color(0.95f, 0.99f, 1f),
                        new Color(0.48f, 0.88f, 1f),
                        new Color(0.18f, 0.55f, 0.98f))),

                CreateOrUpdateSkin(
                    assetFileName: "ball_plasma_volt",
                    skinId: "ball_plasma_volt",
                    displayName: "Plasma Volt",
                    category: CosmeticCategory.Ball,
                    method: UnlockMethod.RewardedAd,
                    coinCost: 0,
                    requiredAds: 3,
                    sprite: sBallPlasma,
                    primaryColor: Color.white,
                    accentColor: new Color(0.95f, 0.22f, 1f, 1f),
                    particleColor: new Color(0.92f, 0.25f, 1f, 1f),
                    bandColor: new Color(0.92f, 0.25f, 1f, 1f),
                    trailGradient: MakeThreeStopGradient(
                        new Color(1f, 0.45f, 0.95f),
                        new Color(0.76f, 0.18f, 1f),
                        new Color(0.38f, 0.08f, 0.88f))),

                // 4 Cyber Sling-Cannon Launcher Skins
                CreateOrUpdateSkin(
                    assetFileName: "launcher_default",
                    skinId: CosmeticCatalogSO.DefaultLauncherSkinId,
                    displayName: "Cyber Neon Sling",
                    category: CosmeticCategory.Launcher,
                    method: UnlockMethod.Default,
                    coinCost: 0,
                    requiredAds: 0,
                    sprite: sSlingNeon,
                    primaryColor: Color.white,
                    accentColor: new Color(0.08f, 0.96f, 0.96f, 1f),
                    particleColor: new Color(0.12f, 0.95f, 1f, 1f),
                    bandColor: new Color(0.08f, 0.96f, 0.96f, 1f),
                    trailGradient: MakeThreeStopGradient(
                        new Color(0.55f, 1f, 1f),
                        new Color(0.05f, 0.92f, 0.96f),
                        new Color(0.05f, 0.45f, 0.92f))),

                CreateOrUpdateSkin(
                    assetFileName: "launcher_inferno",
                    skinId: "launcher_inferno",
                    displayName: "Inferno Cannon",
                    category: CosmeticCategory.Launcher,
                    method: UnlockMethod.Coins,
                    coinCost: 200,
                    requiredAds: 0,
                    sprite: sSlingInferno,
                    primaryColor: Color.white,
                    accentColor: new Color(1f, 0.42f, 0.10f, 1f),
                    particleColor: new Color(1f, 0.45f, 0.12f, 1f),
                    bandColor: new Color(1f, 0.42f, 0.08f, 1f),
                    trailGradient: MakeThreeStopGradient(
                        new Color(1f, 0.88f, 0.25f),
                        new Color(1f, 0.42f, 0.08f),
                        new Color(0.88f, 0.12f, 0.08f))),

                CreateOrUpdateSkin(
                    assetFileName: "launcher_cryo",
                    skinId: "launcher_cryo",
                    displayName: "Cryo Crystal Sling",
                    category: CosmeticCategory.Launcher,
                    method: UnlockMethod.Coins,
                    coinCost: 320,
                    requiredAds: 0,
                    sprite: sSlingCryo,
                    primaryColor: Color.white,
                    accentColor: new Color(0.55f, 0.92f, 1f, 1f),
                    particleColor: new Color(0.68f, 0.96f, 1f, 1f),
                    bandColor: new Color(0.58f, 0.94f, 1f, 1f),
                    trailGradient: MakeThreeStopGradient(
                        new Color(0.95f, 0.99f, 1f),
                        new Color(0.52f, 0.90f, 1f),
                        new Color(0.20f, 0.58f, 0.98f))),

                CreateOrUpdateSkin(
                    assetFileName: "launcher_golden_apex",
                    skinId: "launcher_golden_apex",
                    displayName: "Golden Apex Sling",
                    category: CosmeticCategory.Launcher,
                    method: UnlockMethod.RewardedAd,
                    coinCost: 0,
                    requiredAds: 3,
                    sprite: sSlingGolden,
                    primaryColor: Color.white,
                    accentColor: new Color(1f, 0.82f, 0.22f, 1f),
                    particleColor: new Color(1f, 0.85f, 0.25f, 1f),
                    bandColor: new Color(1f, 0.80f, 0.18f, 1f),
                    trailGradient: MakeThreeStopGradient(
                        new Color(1f, 0.96f, 0.65f),
                        new Color(1f, 0.80f, 0.18f),
                        new Color(0.92f, 0.52f, 0.08f)))
            };

            var catalog = AssetDatabase.LoadAssetAtPath<CosmeticCatalogSO>(CatalogPath);
            bool createdCatalog = false;
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CosmeticCatalogSO>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
                createdCatalog = true;
            }

            var catalogSo = new SerializedObject(catalog);
            SerializedProperty arr = catalogSo.FindProperty("_skins");
            bool catalogNeedsUpdate = createdCatalog || arr.arraySize != skins.Length;
            if (!catalogNeedsUpdate)
            {
                for (int i = 0; i < skins.Length; i++)
                {
                    if (arr.GetArrayElementAtIndex(i).objectReferenceValue != skins[i])
                    {
                        catalogNeedsUpdate = true;
                        break;
                    }
                }
            }

            if (catalogNeedsUpdate)
            {
                arr.arraySize = skins.Length;
                for (int i = 0; i < skins.Length; i++)
                {
                    arr.GetArrayElementAtIndex(i).objectReferenceValue = skins[i];
                }
                catalogSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }

            return catalog;
        }

        private static void RenameSkinAssetPreservingGuid(string oldBaseName, string newBaseName)
        {
            string oldPath = SkinsDir + "/" + oldBaseName + ".asset";
            string newPath = SkinsDir + "/" + newBaseName + ".asset";
            if (AssetDatabase.LoadAssetAtPath<CosmeticSkinSO>(oldPath) != null &&
                AssetDatabase.LoadAssetAtPath<CosmeticSkinSO>(newPath) == null)
            {
                AssetDatabase.RenameAsset(oldPath, newBaseName);
            }
        }

        private static CosmeticSkinSO CreateOrUpdateSkin(
            string assetFileName,
            string skinId,
            string displayName,
            CosmeticCategory category,
            UnlockMethod method,
            int coinCost,
            int requiredAds,
            Sprite sprite,
            Color primaryColor,
            Color accentColor,
            Color particleColor,
            Color bandColor,
            Gradient trailGradient)
        {
            string path = SkinsDir + "/" + assetFileName + ".asset";
            var skin = AssetDatabase.LoadAssetAtPath<CosmeticSkinSO>(path);
            bool isNew = false;
            if (skin == null)
            {
                skin = ScriptableObject.CreateInstance<CosmeticSkinSO>();
                isNew = true;
            }

            bool dirty = isNew ||
                         skin.SkinId != skinId ||
                         skin.DisplayName != displayName ||
                         skin.Category != category ||
                         skin.UnlockMethod != method ||
                         skin.CoinCost != coinCost ||
                         skin.RequiredAds != requiredAds ||
                         skin.PrimarySprite != sprite ||
                         skin.Icon != sprite ||
                         skin.PrimaryColor != primaryColor ||
                         skin.AccentColor != accentColor ||
                         skin.ParticleColor != particleColor ||
                         skin.EnergyBandColor != bandColor ||
                         skin.TrailGradient == null ||
                         skin.TrailGradient.colorKeys.Length < 3;

            if (dirty)
            {
                skin.SkinId = skinId;
                skin.DisplayName = displayName;
                skin.Category = category;
                skin.UnlockMethod = method;
                skin.CoinCost = coinCost;
                skin.RequiredAds = requiredAds;
                if (sprite != null)
                {
                    skin.PrimarySprite = sprite;
                    skin.Icon = sprite;
                }
                skin.PrimaryColor = primaryColor;
                skin.AccentColor = accentColor;
                skin.ParticleColor = particleColor;
                skin.EnergyBandColor = bandColor;
                skin.TrailGradient = trailGradient;

                if (isNew)
                {
                    AssetDatabase.CreateAsset(skin, path);
                }
                else
                {
                    EditorUtility.SetDirty(skin);
                }
            }

            return skin;
        }

        private static Gradient MakeThreeStopGradient(Color start, Color mid, Color end)
        {
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(start, 0f),
                    new GradientColorKey(mid, 0.45f),
                    new GradientColorKey(end, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.96f, 0f),
                    new GradientAlphaKey(0.75f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                });
            return g;
        }

        private static Sprite LoadSprite(string path)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static int PatchPhase45BackgroundAndFraming(Scene scene)
        {
            int changes = 0;

            // 1. Upgrade ParallaxStadium to seamless 2-layer Cyberpunk Night Stadium sprites
            NeonSlingBackgroundGenerator.BackgroundSpriteSet bgSprites = NeonSlingBackgroundGenerator.EnsureBackgroundSprites(forceRegenerate: false);
            ParallaxStadiumBackground parallax = Object.FindAnyObjectByType<ParallaxStadiumBackground>(FindObjectsInactive.Include);
            CameraFollowZoom cameraRig = Object.FindAnyObjectByType<CameraFollowZoom>(FindObjectsInactive.Include);

            if (parallax != null && bgSprites.Far != null && bgSprites.Mid != null)
            {
                bool alreadyUpgraded =
                    parallax.transform.Find("FarSkyline_0") != null &&
                    parallax.transform.Find("MidStadium_0") != null;

                if (!alreadyUpgraded)
                {
                    // Remove legacy procedural rectangle/circle children cleanly
                    for (int i = parallax.transform.childCount - 1; i >= 0; i--)
                    {
                        Object.DestroyImmediate(parallax.transform.GetChild(i).gameObject);
                    }

                    const float farTargetHeight = 26f;
                    float farScale = farTargetHeight / Mathf.Max(0.01f, bgSprites.Far.bounds.size.y);
                    float farSegmentWidth = bgSprites.Far.bounds.size.x * farScale;
                    Transform[] farSegments = CreateParallaxSpriteSegments(
                        parallax.transform, "FarSkyline", bgSprites.Far, farScale, farSegmentWidth, 9.5f, 8f, -20);

                    const float midTargetHeight = 17f;
                    float midScale = midTargetHeight / Mathf.Max(0.01f, bgSprites.Mid.bounds.size.y);
                    float midSegmentWidth = bgSprites.Mid.bounds.size.x * midScale;
                    Transform[] midSegments = CreateParallaxSpriteSegments(
                        parallax.transform, "MidStadium", bgSprites.Mid, midScale, midSegmentWidth, 5.3f, 5f, -10);

                    var pSo = new SerializedObject(parallax);
                    if (cameraRig != null)
                    {
                        SerializedProperty camProp = pSo.FindProperty("_cameraTransform");
                        if (camProp != null) camProp.objectReferenceValue = cameraRig.transform;
                    }

                    SerializedProperty layersProp = pSo.FindProperty("_layers");
                    layersProp.arraySize = 2;
                    WriteParallaxLayerProp(layersProp.GetArrayElementAtIndex(0), farSegments, farSegmentWidth, 0.14f, 0.78f, 9.5f, 8f);
                    WriteParallaxLayerProp(layersProp.GetArrayElementAtIndex(1), midSegments, midSegmentWidth, 0.38f, 0.15f, 5.3f, 5f);
                    pSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(parallax);
                    changes++;
                }
            }

            // 2. Harmonize Main Camera backdrop color (#060B18) & 9:16 Aiming Framing so Cyber Sling-Cannon is never clipped
            Camera mainCam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>(FindObjectsInactive.Include);
            Color deepNightSky = new Color(0.024f, 0.043f, 0.094f, 1f);
            if (mainCam != null)
            {
                if (ColorDiffers(mainCam.backgroundColor, deepNightSky))
                {
                    mainCam.backgroundColor = deepNightSky;
                    EditorUtility.SetDirty(mainCam);
                    changes++;
                }

                if (Mathf.Abs(mainCam.orthographicSize - 7.2f) > 0.01f)
                {
                    mainCam.orthographicSize = 7.2f;
                    EditorUtility.SetDirty(mainCam);
                    changes++;
                }
            }

            if (cameraRig != null)
            {
                var camSo = new SerializedObject(cameraRig);
                bool camDirty = false;
                camDirty |= SetVector3IfChanged(camSo, "_offset", new Vector3(2.8f, 2.2f, -10f));
                camDirty |= SetFloatIfChanged(camSo, "_aimingOffsetX", 1.25f);
                camDirty |= SetFloatIfChanged(camSo, "_flightLeadSpeed", 8f);
                camDirty |= SetFloatIfChanged(camSo, "_baseOrthoSize", 7.2f);
                if (camDirty)
                {
                    camSo.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(cameraRig);
                    changes++;
                }

                Vector3 idealAimPos = new Vector3(1.25f, 0.8f, -10f);
                if ((cameraRig.transform.position - idealAimPos).sqrMagnitude > 0.01f)
                {
                    cameraRig.transform.position = idealAimPos;
                    EditorUtility.SetDirty(cameraRig.transform);
                    changes++;
                }
            }

            // 3. Harmonize InfiniteGround pitch color & clean glowing neon cyan top border
            InfiniteGround ground = Object.FindAnyObjectByType<InfiniteGround>(FindObjectsInactive.Include);
            if (ground != null)
            {
                Sprite squareSprite = LoadSprite("Assets/_Project/Sprites/Square.png");
                Color pitchBody = new Color(0.039f, 0.075f, 0.149f, 1f);      // #0A1326
                Color neonCyanTrim = new Color(0.133f, 0.827f, 0.933f, 0.95f); // #22D3EE
                Color subtleStripe = new Color(0.078f, 0.145f, 0.275f, 0.55f);

                for (int i = 0; i < ground.transform.childCount; i++)
                {
                    Transform seg = ground.transform.GetChild(i);
                    SpriteRenderer segSr = seg.GetComponent<SpriteRenderer>();
                    if (segSr != null && ColorDiffers(segSr.color, pitchBody))
                    {
                        segSr.color = pitchBody;
                        EditorUtility.SetDirty(segSr);
                        changes++;
                    }

                    // Tone down legacy bright-green turf strips into sleek cyber pitch bands
                    for (int c = 0; c < seg.childCount; c++)
                    {
                        Transform child = seg.GetChild(c);
                        if (child.name == "NeonPitchTrim") continue;
                        SpriteRenderer childSr = child.GetComponent<SpriteRenderer>();
                        if (childSr != null && childSr.color.g > 0.45f && childSr.color.b < 0.45f)
                        {
                            childSr.color = subtleStripe;
                            EditorUtility.SetDirty(childSr);
                            changes++;
                        }
                    }

                    Transform trim = seg.Find("NeonPitchTrim");
                    if (trim == null && squareSprite != null)
                    {
                        var trimGo = new GameObject("NeonPitchTrim");
                        trimGo.transform.SetParent(seg, false);
                        trimGo.transform.localPosition = new Vector3(0f, 0.47f, 0f);
                        trimGo.transform.localScale = new Vector3(1f, 0.07f, 1f);
                        var trimSr = trimGo.AddComponent<SpriteRenderer>();
                        trimSr.sprite = squareSprite;
                        trimSr.color = neonCyanTrim;
                        trimSr.sortingOrder = 2;
                        changes++;
                    }
                    else if (trim != null)
                    {
                        SpriteRenderer trimSr = trim.GetComponent<SpriteRenderer>();
                        if (trimSr != null && trimSr.color != neonCyanTrim)
                        {
                            trimSr.color = neonCyanTrim;
                            EditorUtility.SetDirty(trimSr);
                            changes++;
                        }
                    }
                }
            }

            return changes;
        }

        private static Transform[] CreateParallaxSpriteSegments(
            Transform parent,
            string prefix,
            Sprite sprite,
            float uniformScale,
            float segmentWidth,
            float baseY,
            float zDepth,
            int sortingOrder)
        {
            var segments = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject($"{prefix}_{i}");
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3((i - 1) * segmentWidth, baseY, zDepth);
                go.transform.localScale = new Vector3(uniformScale, uniformScale, 1f);

                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = Color.white;
                sr.sortingOrder = sortingOrder;
                segments[i] = go.transform;
            }
            return segments;
        }

        private static void WriteParallaxLayerProp(
            SerializedProperty layerProp,
            Transform[] segments,
            float segmentWidth,
            float parallaxFactor,
            float verticalParallaxFactor,
            float baseY,
            float zDepth)
        {
            SerializedProperty segsProp = layerProp.FindPropertyRelative("Segments");
            segsProp.arraySize = segments.Length;
            for (int i = 0; i < segments.Length; i++)
            {
                segsProp.GetArrayElementAtIndex(i).objectReferenceValue = segments[i];
            }
            layerProp.FindPropertyRelative("SegmentWidth").floatValue = segmentWidth;
            layerProp.FindPropertyRelative("ParallaxFactor").floatValue = parallaxFactor;
            layerProp.FindPropertyRelative("VerticalParallaxFactor").floatValue = verticalParallaxFactor;
            layerProp.FindPropertyRelative("BaseY").floatValue = baseY;
            layerProp.FindPropertyRelative("ZDepth").floatValue = zDepth;
        }

        private static bool ColorDiffers(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) > 0.005f ||
                   Mathf.Abs(a.g - b.g) > 0.005f ||
                   Mathf.Abs(a.b - b.b) > 0.005f ||
                   Mathf.Abs(a.a - b.a) > 0.005f;
        }

        private static bool SetFloatIfChanged(SerializedObject so, string propName, float value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop == null || Mathf.Abs(prop.floatValue - value) <= 0.001f) return false;
            prop.floatValue = value;
            return true;
        }

        private static bool SetVector3IfChanged(SerializedObject so, string propName, Vector3 value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop == null || (prop.vector3Value - value).sqrMagnitude <= 0.0001f) return false;
            prop.vector3Value = value;
            return true;
        }

        private static int BindBalanceIfMissing(Component target, SlingBalanceSO balance)
        {
            if (target == null || balance == null)
            {
                return 0;
            }

            var so = new SerializedObject(target);
            SerializedProperty prop = so.FindProperty("_balance");
            if (prop == null || prop.objectReferenceValue == balance)
            {
                return 0;
            }

            Undo.RecordObject(target, "Bind Canonical SlingBalanceSO");
            prop.objectReferenceValue = balance;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(target);
            return 1;
        }
    }
}
