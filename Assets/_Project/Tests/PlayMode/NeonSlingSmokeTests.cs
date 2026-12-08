using System.Collections;
using NUnit.Framework;
using NeonSling.Runtime.Gameplay;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace NeonSling.Tests.PlayMode
{
    public sealed class NeonSlingSmokeTests
    {
        [UnityTest]
        public IEnumerator CoreLoop_AimingToFlyingToResult_SavesDataSuccessfully()
        {
            AsyncOperation loadOp = SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            Assert.IsNotNull(loadOp, "Failed to start loading Main scene. Ensure Main.unity is in Build Settings.");
            while (!loadOp.isDone)
            {
                yield return null;
            }

            // Allow Awake/Start to complete.
            yield return null;
            yield return null;

            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            Assert.IsNotNull(gm, "GameManager not found in Main scene.");
            Assert.IsNotNull(gm.Ball, "BallController reference is null on GameManager.");
            Assert.IsNotNull(gm.UpgradePanel, "UpgradePanelView reference is null on GameManager.");

            // 1. Verify initial Aiming state.
            Assert.AreEqual(0f, gm.CurrentDistance, 0.01f, "Initial distance should be 0 in AimingState.");
            Assert.IsFalse(gm.UpgradePanel.gameObject.activeSelf, "UpgradePanel should be hidden in AimingState.");

            int initialRuns = gm.SaveData.TotalRuns;

            // 2. Trigger Launch -> transition to FlyingState (gentle velocity so test settles fast even with high Bounce upgrades).
            gm.NotifyRunStarted();
            gm.Ball.Launch(new Vector2(4f, 2f), false);
            gm.TransitionToFlying();

            // 3. Verify ball moves and Distance increases.
            float distanceTimeout = 5f;
            float elapsed = 0f;
            while (gm.CurrentDistance <= 0.1f && elapsed < distanceTimeout)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            Assert.Greater(gm.CurrentDistance, 0.1f, "Ball did not move or CurrentDistance did not increase in FlyingState.");

            // 4. Wait for ball to stop -> transition to ResultUpgradeState & save data.
            float settleTimeout = 15f;
            elapsed = 0f;
            try
            {
                Time.timeScale = 4f;
                while (!gm.UpgradePanel.gameObject.activeSelf && elapsed < settleTimeout)
                {
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
            }
            finally
            {
                Time.timeScale = 1f;
            }

            Assert.IsTrue(gm.UpgradePanel.gameObject.activeSelf, "Game did not transition to ResultUpgradeState within timeout.");
            Assert.Greater(gm.SaveData.TotalRuns, initialRuns, "TotalRuns should increment and save after completing a run.");
        }
    }
}
