using System.Collections.Generic;
using System.IO;
using NeonSling.Runtime.Config;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NeonSling.Editor
{
    public static class NeonSlingBuildValidator
    {
        private const string MainScenePath = "Assets/_Project/Scenes/Main.unity";
        private const string WebGLOutputDir = "Builds/WebGL";

        [MenuItem("Tools/NeonSling/Validate Project Only", false, 10)]
        public static void ValidateProjectOnly()
        {
            int errors = ValidateProject();
            if (errors == 0)
            {
                EditorUtility.DisplayDialog("NeonSling Validation", "All project checks passed with 0 errors!", "OK");
            }
            else
            {
                EditorUtility.DisplayDialog("NeonSling Validation", $"Validation found {errors} error(s). Check the Console for details.", "OK");
            }
        }

        [MenuItem("Tools/NeonSling/Validate Project & Build WebGL", false, 11)]
        public static void ValidateAndBuildWebGL()
        {
            ApplyRecommendedPlayerSettings();

            int errors = ValidateProject();
            if (errors > 0)
            {
                EditorUtility.DisplayDialog(
                    "NeonSling Build Aborted",
                    $"Validation found {errors} error(s). Fix them in the Console before building WebGL.",
                    "OK");
                return;
            }

            if (!Directory.Exists(WebGLOutputDir))
            {
                Directory.CreateDirectory(WebGLOutputDir);
            }

            var buildOptions = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = WebGLOutputDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(buildOptions);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[NeonSlingBuildValidator] WebGL build succeeded: {WebGLOutputDir} ({summary.totalSize / (1024f * 1024f):F2} MB)");
                EditorUtility.DisplayDialog("WebGL Build Succeeded", $"Built successfully to:\n{Path.GetFullPath(WebGLOutputDir)}", "OK");
            }
            else
            {
                Debug.LogError($"[NeonSlingBuildValidator] WebGL build failed: {summary.result}");
                EditorUtility.DisplayDialog("WebGL Build Failed", $"Build result: {summary.result}. Check Console for details.", "OK");
            }
        }

        public static void ApplyRecommendedPlayerSettings()
        {
            PlayerSettings.productName = "Neon Sling";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.defaultWebScreenWidth = 540;
            PlayerSettings.defaultWebScreenHeight = 960;
        }

        public static int ValidateProject()
        {
            int errors = 0;

            // 1. Validate canonical Resources assets
            if (Resources.Load<SlingBalanceSO>("SlingBalanceConfig") == null)
            {
                Debug.LogError("[Validate] Missing Assets/_Project/Resources/SlingBalanceConfig.asset");
                errors++;
            }

            if (Resources.Load<CosmeticCatalogSO>("CosmeticCatalog") == null)
            {
                Debug.LogError("[Validate] Missing Assets/_Project/Resources/CosmeticCatalog.asset");
                errors++;
            }

            // 2. Validate Main.unity in Build Settings
            bool mainInBuild = false;
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (s.path == MainScenePath && s.enabled)
                {
                    mainInBuild = true;
                    break;
                }
            }

            if (!mainInBuild)
            {
                Debug.LogError($"[Validate] {MainScenePath} is missing or disabled in EditorBuildSettings.");
                errors++;
            }

            // 3. Validate UI Prefabs
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" });
            foreach (string guid in prefabGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    Debug.LogError($"[Validate] Failed to load prefab at {path}");
                    errors++;
                    continue;
                }

                errors += ValidateGameObjectHierarchy(prefab, path);
            }

            // 4. Validate Main.unity Scene references
            if (File.Exists(MainScenePath))
            {
                Scene activeScene = SceneManager.GetActiveScene();
                bool openedTemp = false;
                if (activeScene.path != MainScenePath)
                {
                    activeScene = EditorSceneManager.OpenScene(MainScenePath, OpenSceneMode.Additive);
                    openedTemp = true;
                }

                foreach (GameObject root in activeScene.GetRootGameObjects())
                {
                    errors += ValidateGameObjectHierarchy(root, MainScenePath);
                }

                if (openedTemp)
                {
                    EditorSceneManager.CloseScene(activeScene, true);
                }
            }
            else
            {
                Debug.LogError($"[Validate] Scene not found: {MainScenePath}");
                errors++;
            }

            if (errors == 0)
            {
                Debug.Log("[NeonSlingBuildValidator] Validation PASSED: 0 null references or missing scripts found.");
            }

            return errors;
        }

        private static int ValidateGameObjectHierarchy(GameObject root, string contextLabel)
        {
            int errors = 0;
            var transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform t in transforms)
            {
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
                if (missing > 0)
                {
                    Debug.LogError($"[Validate] {contextLabel} -> '{t.name}' has {missing} missing script(s).", t.gameObject);
                    errors += missing;
                }

                var behaviours = t.GetComponents<MonoBehaviour>();
                foreach (MonoBehaviour mb in behaviours)
                {
                    if (mb == null) continue;
                    string typeName = mb.GetType().Namespace ?? string.Empty;
                    if (!typeName.StartsWith("NeonSling")) continue;

                    using var so = new SerializedObject(mb);
                    SerializedProperty prop = so.GetIterator();
                    bool enterChildren = true;
                    while (prop.NextVisible(enterChildren))
                    {
                        enterChildren = false;
                        if (prop.propertyType == SerializedPropertyType.ObjectReference &&
                            prop.objectReferenceValue == null &&
                            prop.name != "_striker") // Legacy optional field
                        {
                            Debug.LogError(
                                $"[Validate] Null reference '{prop.name}' on {mb.GetType().Name} ('{t.name}') in {contextLabel}.",
                                mb);
                            errors++;
                        }
                    }
                }
            }

            return errors;
        }
    }
}
