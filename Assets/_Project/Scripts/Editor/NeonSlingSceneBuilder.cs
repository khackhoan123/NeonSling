using System.Collections.Generic;
using System.IO;
using NeonSling.Runtime.Config;
using NeonSling.Runtime.Feedback;
using NeonSling.Runtime.Gameplay;
using NeonSling.Runtime.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NeonSling.Editor
{
    public static class NeonSlingSceneBuilder
    {
        private const string RootDir = "Assets/_Project";
        private const string ConfigDir = RootDir + "/Config";
        private const string ResourcesDir = RootDir + "/Resources";
        private const string SpritesDir = RootDir + "/Sprites";
        private const string PrefabsDir = RootDir + "/Prefabs";
        private const string ScenesDir = RootDir + "/Scenes";
        private const string MainScenePath = ScenesDir + "/Main.unity";
        private const string BalanceAssetPath = ResourcesDir + "/SlingBalanceConfig.asset";

        private const string LockedMenuPath = "Tools/NeonSling/Danger Zone (Locked)/[LEGACY] Rebuild Complete Scene From Scratch";

        // Locked whenever Main.unity already exists so nobody can accidentally wipe Phase 4 UI Prefabs or scene edits.
        [MenuItem(LockedMenuPath, true, 999)]
        private static bool ValidateBuildCompleteScene()
        {
            return !File.Exists(MainScenePath);
        }

        [MenuItem(LockedMenuPath, false, 999)]
        public static void BuildCompleteScene()
        {
            if (File.Exists(MainScenePath))
            {
                Debug.LogWarning(
                    "[NeonSling] BuildCompleteScene is LOCKED because Main.unity already exists. " +
                    "Use 'Tools/NeonSling/Patch Main Scene References (Safe In-Place)' or " +
                    "'Tools/NeonSling/Rebuild Phase 4 UI Prefabs & Patch Main Scene' instead.");

                if (!Application.isBatchMode)
                {
                    EditorUtility.DisplayDialog(
                        "NeonSling Scene Builder Locked",
                        "Main.unity already exists and contains Phase 4 UI Prefabs.\n\n" +
                        "To prevent accidental data loss, full scene rebuild is locked.\n" +
                        "Use 'Tools/NeonSling/Patch Main Scene References (Safe In-Place)' instead.",
                        "OK");
                }
                return;
            }

            EnsureDirectories();

            TMP_FontAsset fontAsset = ResolveFontAsset();
            Sprite circleSprite = CreateOrLoadSprite("Circle.png", 128, DrawCircle);
            Sprite soccerSprite = CreateOrLoadSprite("SoccerBall.png", 128, DrawSoccerBall);
            Sprite squareSprite = CreateOrLoadSprite("Square.png", 64, DrawSquare);
            Sprite ringSprite = CreateOrLoadSprite("Ring.png", 128, DrawRing);
            Sprite flagSprite = CreateOrLoadSprite("Flag.png", 128, DrawFlag);

            SlingBalanceSO balance = CreateOrLoadBalanceConfig();
            PhysicsMaterial2D ballMat = CreateOrLoadPhysicsMaterial();
            VolumeProfile volumeProfile = CreateOrLoadVolumeProfile();

            GameObject coinPrefab = CreateCoinPrefab(circleSprite);
            GameObject boostPrefab = CreateBoostRingPrefab(ringSprite);
            GameObject springPrefab = CreateSpringPadPrefab(squareSprite);
            GameObject dummyPrefab = CreateDummyDefenderPrefab(circleSprite, squareSprite);
            GameObject mudPrefab = CreateMudZonePrefab(squareSprite);
            GameObject keeperPrefab = CreateFlyingKeeperPrefab(circleSprite, squareSprite);
            GameObject markerPrefab = CreateDistanceMarkerPrefab(squareSprite, fontAsset);
            GameObject bestFlagPrefab = CreateBestFlagPrefab(flagSprite, fontAsset);
            FloatingText floatingTextPrefab = CreateFloatingTextPrefab(fontAsset);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            balance = AssetDatabase.LoadAssetAtPath<SlingBalanceSO>(BalanceAssetPath);
            ballMat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(ConfigDir + "/BallPhysicsMaterial.physicsMaterial2D");
            volumeProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ConfigDir + "/NeonVolumeProfile.asset");
            GameObject floatingTextGo = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabsDir + "/FloatingText.prefab");
            floatingTextPrefab = floatingTextGo != null ? floatingTextGo.GetComponent<FloatingText>() : null;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material spriteDefaultMat = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");

            // 1. Global Volume (URP Bloom)
            var volumeGo = new GameObject("Global Volume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = volumeProfile;

            // 2. CameraRig + Main Camera
            var cameraRigGo = new GameObject("CameraRig");
            cameraRigGo.transform.position = new Vector3(3.2f, 2.2f, -10f);
            var cameraFollow = cameraRigGo.AddComponent<CameraFollowZoom>();

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.SetParent(cameraRigGo.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6.8f;
            cam.backgroundColor = new Color(0.035f, 0.055f, 0.115f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            var urpCamData = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<CameraShake>();

            // 3. Parallax Night Stadium Backdrop (follows smooth CameraRig, not shaken Main Camera)
            BuildParallaxStadium(cameraRigGo.transform, squareSprite, circleSprite);

            // 4. Stylized Striker Character
            StrikerController striker = BuildStriker(circleSprite, squareSprite, fontAsset);

            // 5. Soccer Ball
            var ballGo = new GameObject("Ball");
            ballGo.transform.position = new Vector3(0f, -2.55f, 0f);
            ballGo.transform.localScale = new Vector3(0.82f, 0.82f, 1f);
            var ballSr = ballGo.AddComponent<SpriteRenderer>();
            ballSr.sprite = soccerSprite;
            ballSr.color = Color.white;
            ballSr.sortingOrder = 6;

            var ballRb = ballGo.AddComponent<Rigidbody2D>();
            ballRb.bodyType = RigidbodyType2D.Kinematic;
            ballRb.gravityScale = balance != null ? balance.BallGravityScale : 3.0f;
            ballRb.linearDamping = 0.04f;
            ballRb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var ballCol = ballGo.AddComponent<CircleCollider2D>();
            ballCol.radius = 0.48f;
            ballCol.sharedMaterial = ballMat;

            var trail = ballGo.AddComponent<TrailRenderer>();
            trail.time = 0.42f;
            trail.startWidth = 0.55f;
            trail.endWidth = 0.04f;
            trail.material = spriteDefaultMat;
            trail.sortingOrder = 5;
            var trailGradient = new Gradient();
            trailGradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.2f, 1f, 0.9f), 0f),
                    new GradientColorKey(new Color(1f, 0.45f, 0.1f), 0.5f),
                    new GradientColorKey(new Color(1f, 0.18f, 0.78f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.95f, 0f),
                    new GradientAlphaKey(0f, 1f)
                });
            trail.colorGradient = trailGradient;

            var ballController = ballGo.AddComponent<BallController>();
            SetSerializedFields(ballController, so =>
            {
                so.FindProperty("_rb").objectReferenceValue = ballRb;
                so.FindProperty("_circleCollider").objectReferenceValue = ballCol;
                so.FindProperty("_trail").objectReferenceValue = trail;
                so.FindProperty("_basePhysicsMaterial").objectReferenceValue = ballMat;
            });

            SetSerializedFields(cameraFollow, so =>
            {
                so.FindProperty("_target").objectReferenceValue = ballGo.transform;
                so.FindProperty("_ball").objectReferenceValue = ballController;
                so.FindProperty("_camera").objectReferenceValue = cam;
            });

            // 6. Infinite Stadium Turf Ground
            var groundGo = new GameObject("InfiniteGround");
            var groundComp = groundGo.AddComponent<InfiniteGround>();
            var segments = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                var seg = new GameObject($"GroundSegment_{i}");
                seg.transform.SetParent(groundGo.transform, false);
                seg.transform.position = new Vector3((i - 1) * 40f, -3.5f, 0f);
                seg.transform.localScale = new Vector3(40f, 1f, 1f);

                var segSr = seg.AddComponent<SpriteRenderer>();
                segSr.sprite = squareSprite;
                segSr.color = new Color(0.05f, 0.18f, 0.14f, 1f);
                var segCol = seg.AddComponent<BoxCollider2D>();
                segCol.size = Vector2.one;

                // Alternating stadium grass stripes
                for (int s = 0; s < 5; s++)
                {
                    var stripe = new GameObject($"GrassStripe_{s}");
                    stripe.transform.SetParent(seg.transform, false);
                    stripe.transform.localPosition = new Vector3(-0.4f + s * 0.2f, 0f, 0f);
                    stripe.transform.localScale = new Vector3(0.1f, 0.92f, 1f);
                    var stripeSr = stripe.AddComponent<SpriteRenderer>();
                    stripeSr.sprite = squareSprite;
                    stripeSr.color = new Color(0.08f, 0.26f, 0.20f, 1f);
                    stripeSr.sortingOrder = 1;
                }

                var neonLine = new GameObject("NeonPitchLine");
                neonLine.transform.SetParent(seg.transform, false);
                neonLine.transform.localPosition = new Vector3(0f, 0.47f, 0f);
                neonLine.transform.localScale = new Vector3(1f, 0.08f, 1f);
                var lineSr = neonLine.AddComponent<SpriteRenderer>();
                lineSr.sprite = squareSprite;
                lineSr.color = new Color(0.18f, 0.95f, 0.88f, 1f);
                lineSr.sortingOrder = 2;

                segments[i] = seg.transform;
            }

            SetSerializedFields(groundComp, so =>
            {
                SerializedProperty arr = so.FindProperty("_segments");
                arr.arraySize = segments.Length;
                for (int i = 0; i < segments.Length; i++)
                {
                    arr.GetArrayElementAtIndex(i).objectReferenceValue = segments[i];
                }
            });

            // 7. WorldSpawner
            var spawnerGo = new GameObject("WorldSpawner");
            var spawner = spawnerGo.AddComponent<WorldSpawner>();
            SetSerializedFields(spawner, so =>
            {
                so.FindProperty("_balance").objectReferenceValue = balance;
                so.FindProperty("_coinPrefab").objectReferenceValue = coinPrefab;
                so.FindProperty("_boostRingPrefab").objectReferenceValue = boostPrefab;
                so.FindProperty("_springPadPrefab").objectReferenceValue = springPrefab;
                so.FindProperty("_dummyPrefab").objectReferenceValue = dummyPrefab;
                so.FindProperty("_mudZonePrefab").objectReferenceValue = mudPrefab;
                so.FindProperty("_flyingKeeperPrefab").objectReferenceValue = keeperPrefab;
                so.FindProperty("_distanceMarkerPrefab").objectReferenceValue = markerPrefab;
                so.FindProperty("_bestFlagPrefab").objectReferenceValue = bestFlagPrefab;
            });

            // 8. Feedback Systems (Particles, HitStop, Shockwave, FloatingText, SFX)
            var particleGo = new GameObject("SparkParticles");
            var ps = particleGo.AddComponent<ParticleSystem>();
            particleGo.GetComponent<ParticleSystemRenderer>().material = spriteDefaultMat;
            var main = ps.main;
            main.playOnAwake = false;
            main.startLifetime = 0.42f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.22f);
            main.gravityModifier = 0.8f;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.15f;

            var particleFeedback = particleGo.AddComponent<ParticleFeedback>();
            SetSerializedFields(particleFeedback, so =>
            {
                so.FindProperty("_sparkParticles").objectReferenceValue = ps;
            });

            var hitStopGo = new GameObject("HitStopController");
            hitStopGo.AddComponent<HitStopController>();

            var shockwaveGo = new GameObject("ShockwaveEffect");
            var shockSr = shockwaveGo.AddComponent<SpriteRenderer>();
            shockSr.sprite = ringSprite;
            shockSr.sortingOrder = 7;
            var shockwave = shockwaveGo.AddComponent<ShockwaveEffect>();
            SetSerializedFields(shockwave, so =>
            {
                so.FindProperty("_ringRenderer").objectReferenceValue = shockSr;
            });

            var ftSpawnerGo = new GameObject("FloatingTextSpawner");
            var ftSpawner = ftSpawnerGo.AddComponent<FloatingTextSpawner>();
            SetSerializedFields(ftSpawner, so =>
            {
                so.FindProperty("_floatingTextPrefab").objectReferenceValue = floatingTextPrefab;
            });

            var sfxGo = new GameObject("ProceduralSfxPlayer");
            var audioSource = sfxGo.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            var sfxPlayer = sfxGo.AddComponent<ProceduralSfxPlayer>();
            SetSerializedFields(sfxPlayer, so =>
            {
                so.FindProperty("_audioSource").objectReferenceValue = audioSource;
            });

            // 9. InputReader + Canvas 9:16 + EventSystem + GameManager
            var inputGo = new GameObject("InputReader");
            var inputReader = inputGo.AddComponent<InputReader>();

            var canvasGo = new GameObject("Canvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            HudView hudView = BuildHud(canvasGo.transform, fontAsset);
            PowerMeterView powerMeterView = BuildPowerMeter(canvasGo.transform, squareSprite, fontAsset);
            UpgradePanelView upgradePanelView = BuildUpgradePanel(canvasGo.transform, squareSprite, fontAsset);
            upgradePanelView.gameObject.SetActive(false);

            var eventSystemGo = new GameObject("EventSystem");
            eventSystemGo.AddComponent<EventSystem>();
            eventSystemGo.AddComponent<InputSystemUIInputModule>();

            var gmGo = new GameObject("GameManager");
            var gm = gmGo.AddComponent<GameManager>();
            SetSerializedFields(gm, so =>
            {
                so.FindProperty("_balance").objectReferenceValue = balance;
                so.FindProperty("_ball").objectReferenceValue = ballController;
                so.FindProperty("_striker").objectReferenceValue = striker;
                so.FindProperty("_ground").objectReferenceValue = groundComp;
                so.FindProperty("_spawner").objectReferenceValue = spawner;
                so.FindProperty("_input").objectReferenceValue = inputReader;
                so.FindProperty("_hud").objectReferenceValue = hudView;
                so.FindProperty("_powerMeter").objectReferenceValue = powerMeterView;
                so.FindProperty("_upgradePanel").objectReferenceValue = upgradePanelView;
            });

            EditorSceneManager.SaveScene(scene, MainScenePath);
            AddSceneToBuildSettings(MainScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[NeonSling] Built Neon Street Soccer scene at " + MainScenePath);
        }

        private static StrikerController BuildStriker(Sprite circleSprite, Sprite squareSprite, TMP_FontAsset font)
        {
            var strikerGo = new GameObject("Striker");
            strikerGo.transform.position = new Vector3(-0.95f, -2.15f, 0f);

            var bodyPivot = new GameObject("BodyPivot").transform;
            bodyPivot.SetParent(strikerGo.transform, false);

            // Jersey torso
            CreateSpritePart(bodyPivot, "Torso", squareSprite, new Vector3(0f, 0.1f, 0f), new Vector3(0.68f, 0.92f, 1f),
                new Color(0.08f, 0.85f, 1f, 1f), 4);
            var numberGo = new GameObject("JerseyNumber");
            numberGo.transform.SetParent(bodyPivot, false);
            numberGo.transform.localPosition = new Vector3(0.08f, 0.12f, 0f);
            var numTmp = numberGo.AddComponent<TextMeshPro>();
            if (font != null) numTmp.font = font;
            numTmp.text = "10";
            numTmp.fontSize = 4.2f;
            numTmp.fontStyle = FontStyles.Bold;
            numTmp.alignment = TextAlignmentOptions.Center;
            numTmp.color = new Color(0.04f, 0.08f, 0.18f, 1f);
            numTmp.sortingOrder = 5;

            // Stylized big head + neon headband
            CreateSpritePart(bodyPivot, "Head", circleSprite, new Vector3(0.04f, 0.92f, 0f), new Vector3(0.78f, 0.78f, 1f),
                new Color(1f, 0.82f, 0.65f, 1f), 4);
            CreateSpritePart(bodyPivot, "Headband", squareSprite, new Vector3(0.04f, 1.05f, 0f), new Vector3(0.78f, 0.14f, 1f),
                new Color(1f, 0.2f, 0.72f, 1f), 5);
            CreateSpritePart(bodyPivot, "Eye", circleSprite, new Vector3(0.24f, 0.93f, 0f), new Vector3(0.14f, 0.14f, 1f),
                new Color(0.05f, 0.08f, 0.15f, 1f), 5);

            // Standing leg
            CreateSpritePart(strikerGo.transform, "StandingLeg", squareSprite, new Vector3(-0.14f, -0.52f, 0f), new Vector3(0.24f, 0.65f, 1f),
                new Color(0.1f, 0.2f, 0.45f, 1f), 3);
            CreateSpritePart(strikerGo.transform, "StandingBoot", squareSprite, new Vector3(-0.08f, -0.82f, 0f), new Vector3(0.42f, 0.20f, 1f),
                new Color(0.2f, 0.95f, 1f, 1f), 4);

            // Kicking leg pivot + oversized neon boot
            var kickPivot = new GameObject("KickingLegPivot").transform;
            kickPivot.SetParent(strikerGo.transform, false);
            kickPivot.localPosition = new Vector3(0.08f, -0.25f, 0f);
            CreateSpritePart(kickPivot, "KickLeg", squareSprite, new Vector3(0f, -0.32f, 0f), new Vector3(0.25f, 0.65f, 1f),
                new Color(0.12f, 0.26f, 0.55f, 1f), 5);
            CreateSpritePart(kickPivot, "NeonBoot", squareSprite, new Vector3(0.14f, -0.62f, 0f), new Vector3(0.56f, 0.26f, 1f),
                new Color(1f, 0.25f, 0.78f, 1f), 6);

            var striker = strikerGo.AddComponent<StrikerController>();
            SetSerializedFields(striker, so =>
            {
                so.FindProperty("_bodyPivot").objectReferenceValue = bodyPivot;
                so.FindProperty("_kickingLegPivot").objectReferenceValue = kickPivot;
            });
            return striker;
        }

        private static void BuildParallaxStadium(Transform cameraTransform, Sprite squareSprite, Sprite circleSprite)
        {
            var root = new GameObject("ParallaxStadium");
            var parallax = root.AddComponent<ParallaxStadiumBackground>();

            // Layer 0: Distant stadium stands
            var farSegments = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                var seg = new GameObject($"Stands_{i}");
                seg.transform.SetParent(root.transform, false);
                CreateSpritePart(seg.transform, "Silhouettes", squareSprite, Vector3.zero, new Vector3(32f, 4.5f, 1f),
                    new Color(0.055f, 0.085f, 0.18f, 1f), -5);
                CreateSpritePart(seg.transform, "RimLight", squareSprite, new Vector3(0f, 2.25f, 0f), new Vector3(32f, 0.12f, 1f),
                    new Color(0.14f, 0.45f, 0.75f, 0.6f), -4);
                farSegments[i] = seg.transform;
            }

            // Layer 1: Floodlight towers
            var midSegments = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                var seg = new GameObject($"Floodlight_{i}");
                seg.transform.SetParent(root.transform, false);
                CreateSpritePart(seg.transform, "Pole", squareSprite, new Vector3(0f, 1.5f, 0f), new Vector3(0.35f, 10f, 1f),
                    new Color(0.09f, 0.14f, 0.28f, 1f), -3);
                CreateSpritePart(seg.transform, "LampBar", squareSprite, new Vector3(0f, 6.4f, 0f), new Vector3(2.4f, 0.6f, 1f),
                    new Color(0.75f, 0.96f, 1f, 0.95f), -2);
                CreateSpritePart(seg.transform, "GlowHalo", circleSprite, new Vector3(0f, 6.4f, 0f), new Vector3(4.2f, 2.6f, 1f),
                    new Color(0.25f, 0.85f, 1f, 0.16f), -3);
                midSegments[i] = seg.transform;
            }

            SetSerializedFields(parallax, so =>
            {
                so.FindProperty("_cameraTransform").objectReferenceValue = cameraTransform;
                SerializedProperty layersProp = so.FindProperty("_layers");
                layersProp.arraySize = 2;

                SerializedProperty l0 = layersProp.GetArrayElementAtIndex(0);
                l0.FindPropertyRelative("SegmentWidth").floatValue = 32f;
                l0.FindPropertyRelative("ParallaxFactor").floatValue = 0.20f;
                l0.FindPropertyRelative("BaseY").floatValue = -0.8f;
                l0.FindPropertyRelative("ZDepth").floatValue = 6f;
                SerializedProperty s0 = l0.FindPropertyRelative("Segments");
                s0.arraySize = 3;
                for (int i = 0; i < 3; i++) s0.GetArrayElementAtIndex(i).objectReferenceValue = farSegments[i];

                SerializedProperty l1 = layersProp.GetArrayElementAtIndex(1);
                l1.FindPropertyRelative("SegmentWidth").floatValue = 26f;
                l1.FindPropertyRelative("ParallaxFactor").floatValue = 0.45f;
                l1.FindPropertyRelative("BaseY").floatValue = 0.2f;
                l1.FindPropertyRelative("ZDepth").floatValue = 4f;
                SerializedProperty s1 = l1.FindPropertyRelative("Segments");
                s1.arraySize = 3;
                for (int i = 0; i < 3; i++) s1.GetArrayElementAtIndex(i).objectReferenceValue = midSegments[i];
            });
        }

        private static SpriteRenderer CreateSpritePart(
            Transform parent, string name, Sprite sprite, Vector3 localPos, Vector3 localScale, Color color, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return sr;
        }

        private static HudView BuildHud(Transform canvas, TMP_FontAsset font)
        {
            var hudGo = new GameObject("HUD", typeof(RectTransform));
            hudGo.transform.SetParent(canvas, false);
            RectTransform rt = hudGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            TMP_Text distText = CreateUiText(hudGo.transform, "DistanceText", "0.0 m", 76, new Color(0.18f, 0.92f, 1f), font,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -140f), new Vector2(600f, 110f), TextAlignmentOptions.Center);
            TMP_Text bestText = CreateUiText(hudGo.transform, "BestText", "BEST: 0.0m", 38, new Color(0.24f, 1f, 0.62f), font,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(220f, -65f), new Vector2(380f, 60f), TextAlignmentOptions.Left);
            TMP_Text coinsText = CreateUiText(hudGo.transform, "CoinsText", "COINS: 0", 38, new Color(1f, 0.85f, 0.2f), font,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-220f, -65f), new Vector2(380f, 60f), TextAlignmentOptions.Right);

            var hudView = hudGo.AddComponent<HudView>();
            SetSerializedFields(hudView, so =>
            {
                so.FindProperty("_distanceText").objectReferenceValue = distText;
                so.FindProperty("_bestText").objectReferenceValue = bestText;
                so.FindProperty("_coinsText").objectReferenceValue = coinsText;
            });
            return hudView;
        }

        private static PowerMeterView BuildPowerMeter(Transform canvas, Sprite squareSprite, TMP_FontAsset font)
        {
            var root = new GameObject("PowerMeter", typeof(RectTransform));
            root.transform.SetParent(canvas, false);
            RectTransform rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0f);
            rootRt.anchorMax = new Vector2(0.5f, 0f);
            rootRt.anchoredPosition = new Vector2(0f, 240f);
            rootRt.sizeDelta = new Vector2(720f, 140f);

            TMP_Text prompt = CreateUiText(root.transform, "PromptText", "TAP TO KICK!", 40, Color.white, font,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(680f, 55f), TextAlignmentOptions.Center);

            var barBg = new GameObject("BarBackground", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(root.transform, false);
            RectTransform bgRt = barBg.GetComponent<RectTransform>();
            bgRt.anchorMin = new Vector2(0.5f, 0f);
            bgRt.anchorMax = new Vector2(0.5f, 0f);
            bgRt.anchoredPosition = new Vector2(0f, 35f);
            bgRt.sizeDelta = new Vector2(680f, 44f);
            Image bgImg = barBg.GetComponent<Image>();
            bgImg.sprite = squareSprite;
            bgImg.color = new Color(0.11f, 0.16f, 0.30f, 0.95f);

            var fillGo = new GameObject("BarFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(barBg.transform, false);
            RectTransform fillRt = fillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(4f, 4f);
            fillRt.offsetMax = new Vector2(-4f, -4f);
            Image fillImg = fillGo.GetComponent<Image>();
            fillImg.sprite = squareSprite;
            fillImg.type = Image.Type.Filled;
            fillImg.fillMethod = Image.FillMethod.Horizontal;
            fillImg.color = new Color(0.15f, 0.75f, 1f, 1f);

            var perfectGo = new GameObject("PerfectZone", typeof(RectTransform), typeof(Image));
            perfectGo.transform.SetParent(barBg.transform, false);
            RectTransform perfectRt = perfectGo.GetComponent<RectTransform>();
            perfectRt.anchorMin = new Vector2(0.85f, 0f);
            perfectRt.anchorMax = new Vector2(0.96f, 1f);
            perfectRt.offsetMin = Vector2.zero;
            perfectRt.offsetMax = Vector2.zero;
            Image perfectImg = perfectGo.GetComponent<Image>();
            perfectImg.sprite = squareSprite;
            perfectImg.color = new Color(0.2f, 1f, 0.75f, 0.45f);

            var view = root.AddComponent<PowerMeterView>();
            SetSerializedFields(view, so =>
            {
                so.FindProperty("_root").objectReferenceValue = root;
                so.FindProperty("_fillImage").objectReferenceValue = fillImg;
                so.FindProperty("_perfectZoneRect").objectReferenceValue = perfectRt;
                so.FindProperty("_promptText").objectReferenceValue = prompt;
            });
            return view;
        }

        private static UpgradePanelView BuildUpgradePanel(Transform canvas, Sprite squareSprite, TMP_FontAsset font)
        {
            var panel = new GameObject("UpgradePanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvas, false);
            RectTransform rt = panel.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(880f, 960f);
            Image bg = panel.GetComponent<Image>();
            bg.sprite = squareSprite;
            bg.color = new Color(0.06f, 0.09f, 0.20f, 0.95f);

            TMP_Text summary = CreateUiText(panel.transform, "SummaryText", "DISTANCE: 0.0m\n+0 COINS", 48, Color.white, font,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(780f, 220f), TextAlignmentOptions.Center);

            (Button powerBtn, TMP_Text powerLbl) = CreateUiButton(panel.transform, "PowerUpgradeBtn", "POWER Lv.1\n20 C",
                new Vector2(0f, 60f), new Vector2(740f, 125f), new Color(0.12f, 0.42f, 0.85f), squareSprite, font);
            (Button bounceBtn, TMP_Text bounceLbl) = CreateUiButton(panel.transform, "BounceUpgradeBtn", "BOUNCE Lv.1\n20 C",
                new Vector2(0f, -90f), new Vector2(740f, 125f), new Color(0.55f, 0.22f, 0.85f), squareSprite, font);
            (Button incomeBtn, TMP_Text incomeLbl) = CreateUiButton(panel.transform, "IncomeUpgradeBtn", "INCOME Lv.1\n25 C",
                new Vector2(0f, -240f), new Vector2(740f, 125f), new Color(0.85f, 0.52f, 0.12f), squareSprite, font);
            (Button playBtn, _) = CreateUiButton(panel.transform, "PlayAgainBtn", "PLAY AGAIN",
                new Vector2(0f, -395f), new Vector2(740f, 130f), new Color(0.14f, 0.82f, 0.55f), squareSprite, font);

            var view = panel.AddComponent<UpgradePanelView>();
            SetSerializedFields(view, so =>
            {
                so.FindProperty("_root").objectReferenceValue = panel;
                so.FindProperty("_summaryText").objectReferenceValue = summary;
                so.FindProperty("_powerButton").objectReferenceValue = powerBtn;
                so.FindProperty("_powerLabel").objectReferenceValue = powerLbl;
                so.FindProperty("_bounceButton").objectReferenceValue = bounceBtn;
                so.FindProperty("_bounceLabel").objectReferenceValue = bounceLbl;
                so.FindProperty("_incomeButton").objectReferenceValue = incomeBtn;
                so.FindProperty("_incomeLabel").objectReferenceValue = incomeLbl;
                so.FindProperty("_playAgainButton").objectReferenceValue = playBtn;
            });
            return view;
        }

        private static TMP_Text CreateUiText(
            Transform parent, string name, string text, float fontSize, Color color, TMP_FontAsset font,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta, TextAlignmentOptions alignment)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.alignment = alignment;
            return tmp;
        }

        private static (Button, TMP_Text) CreateUiButton(
            Transform parent, string name, string text, Vector2 anchoredPos, Vector2 sizeDelta,
            Color bgColor, Sprite sprite, TMP_FontAsset font)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Image img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = bgColor;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            TMP_Text lbl = CreateUiText(go.transform, "Label", text, 34, Color.white, font,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, TextAlignmentOptions.Center);

            return (btn, lbl);
        }

        private static SlingBalanceSO CreateOrLoadBalanceConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<SlingBalanceSO>(BalanceAssetPath);
            if (existing != null) return existing;

            string legacyPath = ConfigDir + "/SlingBalanceConfig.asset";
            if (AssetDatabase.LoadAssetAtPath<SlingBalanceSO>(legacyPath) != null)
            {
                AssetDatabase.MoveAsset(legacyPath, BalanceAssetPath);
                var moved = AssetDatabase.LoadAssetAtPath<SlingBalanceSO>(BalanceAssetPath);
                if (moved != null) return moved;
            }

            var asset = ScriptableObject.CreateInstance<SlingBalanceSO>();
            AssetDatabase.CreateAsset(asset, BalanceAssetPath);
            return asset;
        }

        private static PhysicsMaterial2D CreateOrLoadPhysicsMaterial()
        {
            string path = ConfigDir + "/BallPhysicsMaterial.physicsMaterial2D";
            var existing = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
            if (existing != null) return existing;

            var mat = new PhysicsMaterial2D("BallPhysicsMaterial")
            {
                bounciness = 0.56f,
                friction = 0.08f
            };
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static VolumeProfile CreateOrLoadVolumeProfile()
        {
            string path = ConfigDir + "/NeonVolumeProfile.asset";
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing != null) return existing;

            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.9f);
            bloom.intensity.Override(1.35f);
            bloom.scatter.Override(0.65f);
            AssetDatabase.CreateAsset(profile, path);
            return profile;
        }

        private static GameObject CreateCoinPrefab(Sprite circleSprite)
        {
            string path = PrefabsDir + "/Coin.prefab";
            var go = new GameObject("Coin");
            go.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = circleSprite;
            sr.color = new Color(1f, 0.85f, 0.2f, 1f);
            sr.sortingOrder = 3;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.55f;
            go.AddComponent<CoinPickup>();
            return SaveAsPrefab(go, path);
        }

        private static GameObject CreateBoostRingPrefab(Sprite ringSprite)
        {
            string path = PrefabsDir + "/BoostRing.prefab";
            var go = new GameObject("BoostRing");
            go.transform.localScale = new Vector3(1.4f, 1.4f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ringSprite;
            sr.color = new Color(1f, 0.25f, 0.85f, 1f);
            sr.sortingOrder = 3;

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.55f;
            go.AddComponent<BoostRingTrigger>();
            return SaveAsPrefab(go, path);
        }

        private static GameObject CreateSpringPadPrefab(Sprite squareSprite)
        {
            string path = PrefabsDir + "/SpringPad.prefab";
            var go = new GameObject("SpringPad");
            go.transform.localScale = new Vector3(1.8f, 0.35f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = new Color(0.2f, 1f, 0.55f, 1f);
            sr.sortingOrder = 3;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.1f, 1.4f);
            go.AddComponent<SpringPadTrigger>();
            return SaveAsPrefab(go, path);
        }

        private static GameObject CreateDummyDefenderPrefab(Sprite circleSprite, Sprite squareSprite)
        {
            string path = PrefabsDir + "/DummyDefender.prefab";
            var go = new GameObject("DummyDefender");

            CreateSpritePart(go.transform, "Body", squareSprite, Vector3.zero, new Vector3(0.75f, 1.25f, 1f),
                new Color(1f, 0.35f, 0.15f, 1f), 3);
            CreateSpritePart(go.transform, "Head", circleSprite, new Vector3(0f, 0.85f, 0f), new Vector3(0.6f, 0.6f, 1f),
                new Color(1f, 0.78f, 0.5f, 1f), 3);

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.8f, 1.7f);
            go.AddComponent<DummyDefenderObstacle>();
            return SaveAsPrefab(go, path);
        }

        private static GameObject CreateMudZonePrefab(Sprite squareSprite)
        {
            string path = PrefabsDir + "/MudZone.prefab";
            var go = new GameObject("MudZone");
            go.transform.localScale = new Vector3(4.2f, 0.25f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = new Color(0.32f, 0.18f, 0.10f, 0.95f);
            sr.sortingOrder = 3;

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1f, 2.0f);
            go.AddComponent<MudZoneTrigger>();
            return SaveAsPrefab(go, path);
        }

        private static GameObject CreateFlyingKeeperPrefab(Sprite circleSprite, Sprite squareSprite)
        {
            string path = PrefabsDir + "/FlyingKeeper.prefab";
            var go = new GameObject("FlyingKeeper");

            CreateSpritePart(go.transform, "DroneBody", circleSprite, Vector3.zero, new Vector3(1.1f, 1.1f, 1f),
                new Color(1f, 0.18f, 0.28f, 1f), 4);
            CreateSpritePart(go.transform, "Visor", squareSprite, new Vector3(-0.12f, 0.08f, 0f), new Vector3(0.65f, 0.24f, 1f),
                new Color(1f, 0.92f, 0.3f, 1f), 5);

            var col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.6f;
            go.AddComponent<FlyingKeeperObstacle>();
            return SaveAsPrefab(go, path);
        }

        private static GameObject CreateDistanceMarkerPrefab(Sprite squareSprite, TMP_FontAsset font)
        {
            string path = PrefabsDir + "/DistanceMarker.prefab";
            var go = new GameObject("DistanceMarker");

            var pole = new GameObject("Pole");
            pole.transform.SetParent(go.transform, false);
            pole.transform.localScale = new Vector3(0.12f, 1.3f, 1f);
            var sr = pole.AddComponent<SpriteRenderer>();
            sr.sprite = squareSprite;
            sr.color = new Color(0.2f, 0.85f, 1f, 0.7f);
            sr.sortingOrder = 1;

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            var tmp = labelGo.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = "25m";
            tmp.fontSize = 4.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.6f, 0.92f, 1f, 0.9f);

            return SaveAsPrefab(go, path);
        }

        private static GameObject CreateBestFlagPrefab(Sprite flagSprite, TMP_FontAsset font)
        {
            string path = PrefabsDir + "/BestFlag.prefab";
            var go = new GameObject("BestFlag");

            var flagVisual = new GameObject("Flag");
            flagVisual.transform.SetParent(go.transform, false);
            flagVisual.transform.localScale = new Vector3(1.1f, 2.0f, 1f);
            var sr = flagVisual.AddComponent<SpriteRenderer>();
            sr.sprite = flagSprite;
            sr.color = new Color(0.2f, 1f, 0.65f, 1f);
            sr.sortingOrder = 2;

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            labelGo.transform.localPosition = new Vector3(0f, 1.5f, 0f);
            var tmp = labelGo.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = "BEST";
            tmp.fontSize = 5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.2f, 1f, 0.65f, 1f);

            return SaveAsPrefab(go, path);
        }

        private static FloatingText CreateFloatingTextPrefab(TMP_FontAsset font)
        {
            string path = PrefabsDir + "/FloatingText.prefab";
            var go = new GameObject("FloatingText");
            var tmp = go.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = "+10";
            tmp.fontSize = 6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.sortingOrder = 20;

            var ft = go.AddComponent<FloatingText>();
            SetSerializedFields(ft, so =>
            {
                so.FindProperty("_label").objectReferenceValue = tmp;
            });

            GameObject prefab = SaveAsPrefab(go, path);
            return prefab.GetComponent<FloatingText>();
        }

        private static GameObject SaveAsPrefab(GameObject tempGo, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(tempGo, path);
            Object.DestroyImmediate(tempGo);
            return prefab;
        }

        private static TMP_FontAsset ResolveFontAsset()
        {
            if (TMP_Settings.instance != null && TMP_Settings.defaultFontAsset != null)
            {
                return TMP_Settings.defaultFontAsset;
            }

            string fallbackPath = ConfigDir + "/NeonFallbackFont.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fallbackPath);
            if (existing != null) return existing;

            Font osFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (osFont == null) osFont = Font.CreateDynamicFontFromOSFont("Arial", 32);
            if (osFont == null) return null;

            TMP_FontAsset fontAsset = TMP_FontAsset.CreateFontAsset(osFont);
            if (fontAsset != null)
            {
                AssetDatabase.CreateAsset(fontAsset, fallbackPath);
                AssetDatabase.SaveAssets();
                fontAsset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fallbackPath);
            }
            return fontAsset;
        }

        private static Sprite CreateOrLoadSprite(string fileName, int size, System.Action<Texture2D, int> drawer)
        {
            string assetPath = SpritesDir + "/" + fileName;
            Sprite existing = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (existing != null) return existing;

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            drawer(tex, size);
            tex.Apply();

            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath);
            File.WriteAllBytes(fullPath, png);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(assetPath) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spritePixelsPerUnit = size;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static void DrawCircle(Texture2D tex, int size)
        {
            float half = (size - 1) * 0.5f;
            float r = half - 2f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                    float alpha = Mathf.Clamp01((r - dist) * 0.8f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
        }

        private static void DrawSoccerBall(Texture2D tex, int size)
        {
            float half = (size - 1) * 0.5f;
            float r = half - 2f;
            Vector2 center = new Vector2(half, half);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Vector2 p = new Vector2(x, y) - center;
                    float dist = p.magnitude;
                    float alpha = Mathf.Clamp01((r - dist) * 0.85f);
                    if (alpha <= 0.01f)
                    {
                        tex.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    bool centerPatch = dist < r * 0.30f;
                    float angle = Mathf.Atan2(p.y, p.x);
                    bool seam = Mathf.Abs(Mathf.Sin(angle * 2.5f)) < 0.14f && dist > r * 0.25f;
                    bool edgePatch = dist > r * 0.72f && Mathf.Sin(angle * 5f) > 0.45f;

                    Color col = (centerPatch || edgePatch)
                        ? new Color(0.08f, 0.12f, 0.22f, alpha)
                        : seam
                            ? new Color(0.18f, 0.92f, 1f, alpha)
                            : new Color(0.95f, 0.98f, 1f, alpha);
                    tex.SetPixel(x, y, col);
                }
            }
        }

        private static void DrawSquare(Texture2D tex, int size)
        {
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    tex.SetPixel(x, y, Color.white);
        }

        private static void DrawRing(Texture2D tex, int size)
        {
            float half = (size - 1) * 0.5f;
            float outer = half - 2f;
            float inner = outer * 0.68f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(half, half));
                    float outerA = Mathf.Clamp01(outer - dist);
                    float innerA = Mathf.Clamp01(dist - inner);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Min(outerA, innerA)));
                }
            }
        }

        private static void DrawFlag(Texture2D tex, int size)
        {
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool pole = x >= size * 0.45f && x <= size * 0.53f;
                    bool banner = y >= size * 0.55f && x >= size * 0.53f && x <= size * 0.92f;
                    tex.SetPixel(x, y, (pole || banner) ? Color.white : Color.clear);
                }
            }
        }

        private static void SetSerializedFields(Object target, System.Action<SerializedObject> setter)
        {
            var so = new SerializedObject(target);
            setter(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes)
            {
                if (s.path == scenePath) return;
            }
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureDirectories()
        {
            string[] dirs = { RootDir, ConfigDir, ResourcesDir, SpritesDir, PrefabsDir, ScenesDir };
            foreach (string dir in dirs)
            {
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            }
        }
    }
}
