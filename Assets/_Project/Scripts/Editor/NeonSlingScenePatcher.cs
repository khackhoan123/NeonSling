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
    /// Non-destructive in-place scene reference patcher for Main.unity.
    /// Updates ParallaxStadiumBackground to follow CameraRig (instead of shaken Main Camera)
    /// and ensures canonical Resources/SlingBalanceConfig.asset references without rebuilding the scene.
    /// </summary>
    public static class NeonSlingScenePatcher
    {
        private const string MainScenePath = "Assets/_Project/Scenes/Main.unity";
        private const string BalanceAssetPath = "Assets/_Project/Resources/SlingBalanceConfig.asset";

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
        }

        private static void TryAutoPatchLoadedMainScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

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
                modifiedCount += BindBalanceIfMissing(Object.FindAnyObjectByType<GameManager>(), balance);
                modifiedCount += BindBalanceIfMissing(Object.FindAnyObjectByType<WorldSpawner>(), balance);
                modifiedCount += BindBalanceIfMissing(Object.FindAnyObjectByType<HitStopController>(), balance);
            }

            modifiedCount += PatchPhase2(scene);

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

        private const string SkinsDir = "Assets/_Project/Config/Skins";
        private const string CatalogPath = "Assets/_Project/Resources/CosmeticCatalog.asset";

        private static int PatchPhase2(Scene scene)
        {
            int changes = 0;
            CosmeticCatalogSO catalog = EnsureCosmeticAssets();

            GameManager gm = Object.FindAnyObjectByType<GameManager>(FindObjectsInactive.Include);
            UpgradePanelView panel = Object.FindAnyObjectByType<UpgradePanelView>(FindObjectsInactive.Include);
            if (gm == null || panel == null) return 0;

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

            var panelSo = new SerializedObject(panel);
            SerializedProperty boostBtnProp = panelSo.FindProperty("_boostButton");
            var powerBtn = panelSo.FindProperty("_powerButton").objectReferenceValue as Button;
            if (boostBtnProp != null && boostBtnProp.objectReferenceValue == null && powerBtn != null)
            {
                Undo.RecordObject(panel, "Add Phase 2 Upgrade Panel Buttons");

                var panelRt = (RectTransform)panel.transform;
                Transform parent = powerBtn.transform.parent;
                panelRt.sizeDelta = new Vector2(880f, 1400f);

                MoveButton(powerBtn, 300f);
                MoveButton(panelSo.FindProperty("_bounceButton").objectReferenceValue as Button, 160f);
                MoveButton(panelSo.FindProperty("_incomeButton").objectReferenceValue as Button, -120f);
                MoveButton(panelSo.FindProperty("_playAgainButton").objectReferenceValue as Button, -550f);

                Button boost = CloneButton(powerBtn, "BoostUpgradeBtn", "BOOST Lv.1\n25 C", 20f, new Color(0.9f, 0.2f, 0.55f));
                Button x2 = CloneButton(powerBtn, "DoubleCoinsBtn", "WATCH AD x2", -260f, new Color(0.95f, 0.75f, 0.15f));
                Button shop = CloneButton(powerBtn, "ShopBtn", "SHOP", -400f, new Color(0.2f, 0.65f, 0.75f));

                boostBtnProp.objectReferenceValue = boost;
                panelSo.FindProperty("_boostLabel").objectReferenceValue = boost.GetComponentInChildren<TMP_Text>(true);
                panelSo.FindProperty("_doubleCoinsButton").objectReferenceValue = x2;
                panelSo.FindProperty("_doubleCoinsLabel").objectReferenceValue = x2.GetComponentInChildren<TMP_Text>(true);
                panelSo.FindProperty("_shopButton").objectReferenceValue = shop;
                panelSo.ApplyModifiedProperties();
                EditorUtility.SetDirty(panel);
                changes++;
            }

            gmSo.Update();
            SerializedProperty shopProp = gmSo.FindProperty("_shop");
            if (shopProp != null && shopProp.objectReferenceValue == null)
            {
                Transform canvas = panel.transform.parent;
                var go = new GameObject("ShopPanel", typeof(RectTransform), typeof(Image));
                Undo.RegisterCreatedObjectUndo(go, "Create ShopPanel");
                go.transform.SetParent(canvas, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(900f, 1500f);
                go.GetComponent<Image>().color = new Color(0.04f, 0.06f, 0.15f, 0.98f);

                var view = go.AddComponent<ShopPanelView>();
                var font = panel.GetComponentInChildren<TMP_Text>(true);
                if (font != null)
                {
                    var viewSo = new SerializedObject(view);
                    viewSo.FindProperty("_font").objectReferenceValue = font.font;
                    viewSo.ApplyModifiedProperties();
                }

                go.SetActive(false);
                shopProp.objectReferenceValue = view;
                gmSo.ApplyModifiedProperties();
                EditorUtility.SetDirty(gm);
                changes++;
            }

            return changes;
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
            var existing = AssetDatabase.LoadAssetAtPath<CosmeticCatalogSO>(CatalogPath);
            if (existing != null) return existing;

            if (!AssetDatabase.IsValidFolder(SkinsDir))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Config", "Skins");
            }

            var skins = new[]
            {
                MakeSkin("ball_default", "Classic Soccer", CosmeticCategory.Ball, UnlockMethod.Default, 0, 0, Color.white, new Color(0.2f, 1f, 0.9f)),
                MakeSkin("ball_cyber_plasma", "Cyber Plasma", CosmeticCategory.Ball, UnlockMethod.Coins, 150, 0, new Color(0.35f, 0.9f, 1f), new Color(0.2f, 0.4f, 1f)),
                MakeSkin("ball_supernova", "Supernova Core", CosmeticCategory.Ball, UnlockMethod.RewardedAd, 0, 3, new Color(1f, 0.75f, 0.2f), new Color(1f, 0.25f, 0.1f)),
                MakeSkin("launcher_default", "Street Striker", CosmeticCategory.Launcher, UnlockMethod.Default, 0, 0, Color.white, new Color(1f, 0.25f, 0.78f)),
                MakeSkin("launcher_golden_boot", "Golden Striker", CosmeticCategory.Launcher, UnlockMethod.Coins, 200, 0, Color.white, new Color(1f, 0.82f, 0.2f)),
                MakeSkin("launcher_mecha_leg", "Mecha Striker", CosmeticCategory.Launcher, UnlockMethod.RewardedAd, 0, 3, Color.white, new Color(0.6f, 0.9f, 1f))
            };

            var catalog = ScriptableObject.CreateInstance<CosmeticCatalogSO>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
            var so = new SerializedObject(catalog);
            SerializedProperty arr = so.FindProperty("_skins");
            arr.arraySize = skins.Length;
            for (int i = 0; i < skins.Length; i++)
            {
                arr.GetArrayElementAtIndex(i).objectReferenceValue = skins[i];
            }
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        private static CosmeticSkinSO MakeSkin(
            string id, string displayName, CosmeticCategory category, UnlockMethod method,
            int coinCost, int requiredAds, Color primary, Color accent)
        {
            var skin = ScriptableObject.CreateInstance<CosmeticSkinSO>();
            skin.SkinId = id;
            skin.DisplayName = displayName;
            skin.Category = category;
            skin.UnlockMethod = method;
            skin.CoinCost = coinCost;
            skin.RequiredAds = requiredAds;
            skin.PrimaryColor = primary;
            skin.AccentColor = accent;

            if (category == CosmeticCategory.Ball && id != "ball_default")
            {
                var g = new Gradient();
                g.SetKeys(
                    new[] { new GradientColorKey(primary, 0f), new GradientColorKey(accent, 1f) },
                    new[] { new GradientAlphaKey(0.95f, 0f), new GradientAlphaKey(0f, 1f) });
                skin.TrailGradient = g;
            }

            AssetDatabase.CreateAsset(skin, SkinsDir + "/" + id + ".asset");
            return skin;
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
