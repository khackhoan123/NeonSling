using NeonSling.Runtime.Config;
using NeonSling.Runtime.Feedback;
using NeonSling.Runtime.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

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
