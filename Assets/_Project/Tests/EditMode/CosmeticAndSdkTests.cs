using System.Collections.Generic;
using NeonSling.Core;
using NeonSling.Runtime.Config;
using NeonSling.Runtime.Gameplay;
using NeonSling.Runtime.Services;
using NUnit.Framework;
using UnityEngine;

namespace NeonSling.Tests.EditMode
{
    public class CosmeticAndSdkTests
    {
        private const string TestPrefsPrefix = "NeonSling_UnitTest_";
        private SaveDataService _testSaveService;

        [SetUp]
        public void SetUp()
        {
            _testSaveService = new SaveDataService(TestPrefsPrefix);
            _testSaveService.DeleteAllKeys();
        }

        [TearDown]
        public void TearDown()
        {
            _testSaveService?.DeleteAllKeys();
        }

        private static List<CosmeticDefinition> CreateSampleCatalog()
        {
            return new List<CosmeticDefinition>
            {
                new CosmeticDefinition("ball_default", "Classic Ball", CosmeticCategory.Ball, UnlockMethod.Default),
                new CosmeticDefinition("ball_plasma", "Plasma Ball", CosmeticCategory.Ball, UnlockMethod.Coins, coinCost: 120),
                new CosmeticDefinition("ball_nova", "Nova Ball", CosmeticCategory.Ball, UnlockMethod.RewardedAd, requiredAds: 3),

                new CosmeticDefinition("launcher_default", "Street Striker", CosmeticCategory.Launcher, UnlockMethod.Default),
                new CosmeticDefinition("launcher_gold", "Gold Striker", CosmeticCategory.Launcher, UnlockMethod.Coins, coinCost: 180),
                new CosmeticDefinition("launcher_mecha", "Mecha Striker", CosmeticCategory.Launcher, UnlockMethod.RewardedAd, requiredAds: 2)
            };
        }

        [Test]
        public void CosmeticShop_DefaultSkins_AutoUnlockedAndEquippedOnBothTabs()
        {
            var shop = new CosmeticShopService(CreateSampleCatalog());

            Assert.AreEqual(3, shop.GetItemsByCategory(CosmeticCategory.Ball).Count);
            Assert.AreEqual(3, shop.GetItemsByCategory(CosmeticCategory.Launcher).Count);

            Assert.IsTrue(shop.IsUnlocked("ball_default"));
            Assert.IsTrue(shop.IsUnlocked("launcher_default"));
            Assert.IsFalse(shop.IsUnlocked("ball_plasma"));
            Assert.IsFalse(shop.IsUnlocked("launcher_gold"));

            Assert.AreEqual("ball_default", shop.EquippedBallSkinId);
            Assert.AreEqual("launcher_default", shop.EquippedLauncherSkinId);
        }

        [Test]
        public void CosmeticShop_UnlockWithCoins_WorksForBothTabs_AndPreventsOverspendOrDuplicateBuy()
        {
            var shop = new CosmeticShopService(CreateSampleCatalog());
            var wallet = new PlayerWallet(250);

            // Unlock Ball skin (120 coins)
            Assert.IsTrue(shop.TryUnlockWithCoins("ball_plasma", wallet));
            Assert.IsTrue(shop.IsUnlocked("ball_plasma"));
            Assert.AreEqual(130, wallet.Coins);

            // Duplicate purchase rejected
            Assert.IsFalse(shop.TryUnlockWithCoins("ball_plasma", wallet));
            Assert.AreEqual(130, wallet.Coins);

            // Insufficient coins for Launcher skin (needs 180, has 130)
            Assert.IsFalse(shop.TryUnlockWithCoins("launcher_gold", wallet));
            Assert.IsFalse(shop.IsUnlocked("launcher_gold"));
            Assert.AreEqual(130, wallet.Coins);

            // Add coins and unlock Launcher skin
            wallet.AddCoins(100);
            Assert.IsTrue(shop.TryUnlockWithCoins("launcher_gold", wallet));
            Assert.IsTrue(shop.IsUnlocked("launcher_gold"));
            Assert.AreEqual(50, wallet.Coins);

            // Cannot buy RewardedAd skin with Coins
            wallet.AddCoins(500);
            Assert.IsFalse(shop.TryUnlockWithCoins("ball_nova", wallet));
        }

        [Test]
        public void CosmeticShop_UnlockWithRewardedAd_AccumulatesWatchesForBothTabs()
        {
            var shop = new CosmeticShopService(CreateSampleCatalog());

            // Ball tab: ball_nova requires 3 ads
            Assert.IsTrue(shop.RecordRewardedAdWatch("ball_nova", out bool unlocked1, out int prog1, out int req1));
            Assert.IsFalse(unlocked1);
            Assert.AreEqual(1, prog1);
            Assert.AreEqual(3, req1);
            Assert.IsFalse(shop.IsUnlocked("ball_nova"));

            Assert.IsTrue(shop.RecordRewardedAdWatch("ball_nova", out bool unlocked2, out int prog2, out _));
            Assert.IsFalse(unlocked2);
            Assert.AreEqual(2, prog2);

            Assert.IsTrue(shop.RecordRewardedAdWatch("ball_nova", out bool unlocked3, out int prog3, out _));
            Assert.IsTrue(unlocked3);
            Assert.AreEqual(3, prog3);
            Assert.IsTrue(shop.IsUnlocked("ball_nova"));

            // Extra ad watch after unlock returns false
            Assert.IsFalse(shop.RecordRewardedAdWatch("ball_nova", out _, out int afterProg, out _));
            Assert.AreEqual(3, afterProg);

            // Launcher tab: launcher_mecha requires 2 ads
            Assert.IsTrue(shop.RecordRewardedAdWatch("launcher_mecha", out bool lUnlocked1, out int lProg1, out int lReq));
            Assert.IsFalse(lUnlocked1);
            Assert.AreEqual(1, lProg1);
            Assert.AreEqual(2, lReq);

            Assert.IsTrue(shop.RecordRewardedAdWatch("launcher_mecha", out bool lUnlocked2, out int lProg2, out _));
            Assert.IsTrue(lUnlocked2);
            Assert.AreEqual(2, lProg2);
            Assert.IsTrue(shop.IsUnlocked("launcher_mecha"));

            // Coin skin rejects ad watches
            Assert.IsFalse(shop.RecordRewardedAdWatch("ball_plasma", out _, out _, out _));
        }

        [Test]
        public void CosmeticShop_TryEquip_EquipsPerTabIndependently_AndRejectsLockedSkin()
        {
            var shop = new CosmeticShopService(CreateSampleCatalog());
            var wallet = new PlayerWallet(500);

            // Cannot equip locked skins
            Assert.IsFalse(shop.TryEquip("ball_plasma"));
            Assert.IsFalse(shop.TryEquip("launcher_gold"));
            Assert.AreEqual("ball_default", shop.EquippedBallSkinId);
            Assert.AreEqual("launcher_default", shop.EquippedLauncherSkinId);

            // Unlock and equip both tabs independently
            shop.TryUnlockWithCoins("ball_plasma", wallet);
            shop.TryUnlockWithCoins("launcher_gold", wallet);

            Assert.IsTrue(shop.TryEquip("ball_plasma"));
            Assert.AreEqual("ball_plasma", shop.EquippedBallSkinId);
            Assert.AreEqual("launcher_default", shop.EquippedLauncherSkinId);

            Assert.IsTrue(shop.TryEquip("launcher_gold"));
            Assert.AreEqual("ball_plasma", shop.EquippedBallSkinId);
            Assert.AreEqual("launcher_gold", shop.EquippedLauncherSkinId);
        }

        [Test]
        public void SaveDataService_BackwardCompatibility_LoadsLegacySaveWithoutCosmeticKeysSafely()
        {
            PlayerPrefs.SetInt(TestPrefsPrefix + "Coins", 340);
            PlayerPrefs.SetFloat(TestPrefsPrefix + "BestDistance", 128.5f);
            PlayerPrefs.SetInt(TestPrefsPrefix + "PowerLevel", 3);
            PlayerPrefs.SetInt(TestPrefsPrefix + "BounceLevel", 2);
            PlayerPrefs.SetInt(TestPrefsPrefix + "IncomeLevel", 1);

            PlayerSaveData loaded = _testSaveService.Load();

            Assert.AreEqual(340, loaded.Coins);
            Assert.AreEqual(128.5f, loaded.BestDistance, 0.01f);
            Assert.AreEqual(3, loaded.PowerLevel);
            Assert.AreEqual(2, loaded.BounceLevel);
            Assert.AreEqual(1, loaded.IncomeLevel);
            Assert.AreEqual(0, loaded.BoostLevel);
            Assert.AreEqual(CosmeticCatalogSO.DefaultBallSkinId, loaded.EquippedBallSkinId);
            Assert.AreEqual(CosmeticCatalogSO.DefaultLauncherSkinId, loaded.EquippedLauncherSkinId);
            Assert.IsNotNull(loaded.UnlockedSkinIds);
            Assert.Contains(CosmeticCatalogSO.DefaultBallSkinId, loaded.UnlockedSkinIds);
            Assert.Contains(CosmeticCatalogSO.DefaultLauncherSkinId, loaded.UnlockedSkinIds);
            Assert.IsNotNull(loaded.SkinAdProgress);
            Assert.AreEqual(0, loaded.SkinAdProgress.Count);
        }

        [Test]
        public void SaveDataService_RoundTrip_PersistsUpgradesUnlockedSkinsAdProgressAndEquippedIds()
        {
            var data = new PlayerSaveData
            {
                Coins = 520,
                BestDistance = 245.5f,
                PowerLevel = 4,
                BounceLevel = 3,
                BoostLevel = 5,
                IncomeLevel = 2,
                TotalRuns = 12,
                UnlockedSkinIds = new List<string> { "ball_default", "ball_plasma", "launcher_default", "launcher_gold" },
                SkinAdProgress = new List<SkinAdProgressEntry>
                {
                    new SkinAdProgressEntry("ball_nova", 2),
                    new SkinAdProgressEntry("launcher_mecha", 1)
                },
                EquippedBallSkinId = "ball_plasma",
                EquippedLauncherSkinId = "launcher_gold"
            };

            _testSaveService.Save(data);
            PlayerSaveData loaded = _testSaveService.Load();

            Assert.AreEqual(520, loaded.Coins);
            Assert.AreEqual(245.5f, loaded.BestDistance, 0.01f);
            Assert.AreEqual(4, loaded.GetUpgradeLevel(UpgradeType.Power));
            Assert.AreEqual(3, loaded.GetUpgradeLevel(UpgradeType.Bounce));
            Assert.AreEqual(5, loaded.GetUpgradeLevel(UpgradeType.BoostForce));
            Assert.AreEqual(2, loaded.GetUpgradeLevel(UpgradeType.Income));
            Assert.AreEqual("ball_plasma", loaded.EquippedBallSkinId);
            Assert.AreEqual("launcher_gold", loaded.EquippedLauncherSkinId);
            Assert.Contains("ball_plasma", loaded.UnlockedSkinIds);
            Assert.Contains("launcher_gold", loaded.UnlockedSkinIds);
            Assert.AreEqual(2, loaded.SkinAdProgress.Count);

            // Rehydrate CosmeticShopService from loaded save data
            var adProgress = new List<CosmeticAdProgress>();
            for (int i = 0; i < loaded.SkinAdProgress.Count; i++)
            {
                adProgress.Add(new CosmeticAdProgress(loaded.SkinAdProgress[i].SkinId, loaded.SkinAdProgress[i].WatchedAds));
            }

            var shop = new CosmeticShopService(
                CreateSampleCatalog(),
                loaded.UnlockedSkinIds,
                adProgress,
                loaded.EquippedBallSkinId,
                loaded.EquippedLauncherSkinId);

            Assert.AreEqual("ball_plasma", shop.EquippedBallSkinId);
            Assert.AreEqual("launcher_gold", shop.EquippedLauncherSkinId);
            Assert.AreEqual(2, shop.GetAdProgress("ball_nova"));
            Assert.AreEqual(1, shop.GetAdProgress("launcher_mecha"));
        }

        [Test]
        public void MockAnalyticsService_EmitsFormattedAnalyticsLogs_ForAllFiveEvents()
        {
            var captured = new List<string>();
            var analytics = new MockAnalyticsService(msg => captured.Add(msg));

            analytics.LogRunStarted(1, "ball_plasma", "launcher_gold");
            analytics.LogRunCompleted(1, 142.35f, 95, true);
            analytics.LogUpgradePurchased(UpgradeType.BoostForce, 3, 60, 140);
            analytics.LogSkinUnlocked("ball_nova", CosmeticCategory.Ball, UnlockMethod.RewardedAd, 3);
            analytics.LogRewardedAdCompleted(RunRewardTracker.DoubleCoinsPlacement, true);

            Assert.AreEqual(5, captured.Count);
            Assert.AreEqual(5, analytics.LoggedEventCount);
            for (int i = 0; i < captured.Count; i++)
            {
                StringAssert.StartsWith("[Analytics]", captured[i]);
            }

            StringAssert.Contains("event=run_started", captured[0]);
            StringAssert.Contains("ball_skin=ball_plasma", captured[0]);
            StringAssert.Contains("event=run_completed", captured[1]);
            StringAssert.Contains("distance_m=142.4", captured[1]);
            StringAssert.Contains("event=upgrade_purchased", captured[2]);
            StringAssert.Contains("type=BoostForce", captured[2]);
            StringAssert.Contains("event=skin_unlocked", captured[3]);
            StringAssert.Contains("skin_id=ball_nova", captured[3]);
            StringAssert.Contains("event=rewarded_ad_completed", captured[4]);
            StringAssert.Contains("rewarded=True", captured[4]);
        }

        [Test]
        public void MockRewardedAdsService_Simulates1Point2SecondDuration_AndRunRewardTrackerDoublesCoinsOncePerRun()
        {
            var hostGo = new GameObject("MockAdsHost");
            try
            {
                var ads = hostGo.AddComponent<MockRewardedAdsService>();
                ads.LogToConsole = false;
                Assert.AreEqual(1.2f, ads.SimulatedWatchSeconds, 0.001f);
                Assert.IsTrue(ads.IsRewardedAdReady);

                var logs = new List<string>();
                var analytics = new MockAnalyticsService(msg => logs.Add(msg));
                var wallet = new PlayerWallet(100);
                var tracker = new RunRewardTracker();

                // End of run earns 80 base coins -> wallet = 180
                tracker.RecordRunCompleted(80, wallet);
                Assert.AreEqual(180, wallet.Coins);
                Assert.AreEqual(80, tracker.TotalEarnedCoins);
                Assert.IsTrue(tracker.CanClaimDoubleCoins(ads));

                // Click x2 Earned Coins -> starts 1.2s ad watch
                int grantedBonus = 0;
                Assert.IsTrue(tracker.TryClaimDoubleCoins(ads, wallet, analytics, bonus => grantedBonus = bonus));
                Assert.IsTrue(tracker.IsClaimInProgress);
                Assert.IsFalse(ads.IsRewardedAdReady);

                // Second click while ad is playing is blocked
                Assert.IsFalse(tracker.TryClaimDoubleCoins(ads, wallet, analytics));

                // After 0.6s (< 1.2s), ad is still playing and coins not doubled yet
                ads.TickSimulation(0.6f);
                Assert.IsTrue(ads.IsShowingAd);
                Assert.AreEqual(180, wallet.Coins);

                // After remaining 0.65s (>= 1.2s total), ad completes and +80 bonus coins are awarded (total run coins = 160 = x2)
                ads.TickSimulation(0.65f);
                Assert.IsFalse(ads.IsShowingAd);
                Assert.IsTrue(ads.IsRewardedAdReady);
                Assert.IsTrue(tracker.HasClaimedDoubleCoins);
                Assert.AreEqual(80, grantedBonus);
                Assert.AreEqual(160, tracker.TotalEarnedCoins);
                Assert.AreEqual(260, wallet.Coins);
                Assert.AreEqual(1, logs.Count);

                // Clicking x2 a second time in the same run is strictly rejected
                Assert.IsFalse(tracker.CanClaimDoubleCoins(ads));
                Assert.IsFalse(tracker.TryClaimDoubleCoins(ads, wallet, analytics));
                Assert.AreEqual(260, wallet.Coins);

                // Starting a new run resets x2 eligibility for the next run's completion
                tracker.ResetForNewRun();
                Assert.IsFalse(tracker.HasClaimedDoubleCoins);
                tracker.RecordRunCompleted(50, wallet);
                Assert.IsTrue(tracker.CanClaimDoubleCoins(ads));
            }
            finally
            {
                Object.DestroyImmediate(hostGo);
            }
        }

        [Test]
        public void RunRewardTracker_WhenAdIsCancelledOrFails_DoesNotGrantBonusCoins()
        {
            var hostGo = new GameObject("MockAdsHostCancel");
            try
            {
                var ads = hostGo.AddComponent<MockRewardedAdsService>();
                ads.LogToConsole = false;

                var wallet = new PlayerWallet(0);
                var tracker = new RunRewardTracker();
                tracker.RecordRunCompleted(60, wallet);
                Assert.AreEqual(60, wallet.Coins);

                Assert.IsTrue(tracker.TryClaimDoubleCoins(ads, wallet));
                ads.CancelActiveAd();

                Assert.IsFalse(tracker.HasClaimedDoubleCoins);
                Assert.AreEqual(60, wallet.Coins);
                Assert.AreEqual(60, tracker.TotalEarnedCoins);
            }
            finally
            {
                Object.DestroyImmediate(hostGo);
            }
        }

        [Test]
        public void Phase3_CosmeticCatalogAsset_Has4BallsAnd4Launchers_WithSpritesAndGradients()
        {
            var catalog = Resources.Load<CosmeticCatalogSO>("CosmeticCatalog");
            Assert.IsNotNull(catalog, "Resources/CosmeticCatalog.asset must exist.");

            var defs = catalog.BuildCoreDefinitions();
            var shop = new CosmeticShopService(defs);

            Assert.AreEqual(4, shop.GetItemsByCategory(CosmeticCategory.Ball).Count, "Expected 4 Ball Skins.");
            Assert.AreEqual(4, shop.GetItemsByCategory(CosmeticCategory.Launcher).Count, "Expected 4 Launcher Skins.");

            for (int i = 0; i < catalog.Skins.Count; i++)
            {
                CosmeticSkinSO skin = catalog.Skins[i];
                Assert.IsNotNull(skin);
                Assert.IsNotNull(skin.PrimarySprite, $"Skin {skin.SkinId} must have PrimarySprite assigned.");
                Assert.IsNotNull(skin.Icon, $"Skin {skin.SkinId} must have Icon assigned.");
                Assert.IsNotNull(skin.TrailGradient, $"Skin {skin.SkinId} must have TrailGradient assigned.");
                Assert.Greater(skin.ParticleColor.a, 0.5f, $"Skin {skin.SkinId} must have ParticleColor configured.");
                Assert.Greater(skin.EnergyBandColor.a, 0.5f, $"Skin {skin.SkinId} must have EnergyBandColor configured.");
            }
        }

        [Test]
        public void SlingLauncherController_AimingPullback42Deg_AndLaunchRecoil_BehaveDeterministically()
        {
            var root = new GameObject("TestSlingLauncher");
            var barrel = new GameObject("BarrelPivot");
            barrel.transform.SetParent(root.transform, false);
            var bodySr = barrel.AddComponent<SpriteRenderer>();

            var upperTip = new GameObject("UpperTip");
            upperTip.transform.SetParent(barrel.transform, false);
            upperTip.transform.localPosition = new Vector3(0.8f, 0.4f, 0f);

            var lowerTip = new GameObject("LowerTip");
            lowerTip.transform.SetParent(barrel.transform, false);
            lowerTip.transform.localPosition = new Vector3(0.8f, -0.4f, 0f);

            var upperBand = new GameObject("UpperBand").AddComponent<LineRenderer>();
            upperBand.transform.SetParent(root.transform, false);
            var lowerBand = new GameObject("LowerBand").AddComponent<LineRenderer>();
            lowerBand.transform.SetParent(root.transform, false);

            try
            {
                var launcher = root.AddComponent<SlingLauncherController>();
                Vector3 restPos = new Vector3(0f, -2.55f, 0f);
                launcher.ResetLauncher(restPos, 42f);

                Assert.AreEqual(42f, barrel.transform.localEulerAngles.z, 0.05f);

                Vector3 pulledZero = launcher.SetTension(0f, restPos, false);
                Assert.AreEqual(restPos.x, pulledZero.x, 0.001f);
                Assert.AreEqual(restPos.y, pulledZero.y, 0.001f);

                Vector3 pulledFull = launcher.SetTension(1f, restPos, true);
                Assert.Less(pulledFull.x, restPos.x, "Pullback at 42 deg must move ball backward (-X).");
                Assert.Less(pulledFull.y, restPos.y, "Pullback at 42 deg must move ball downward (-Y).");

                var skin = ScriptableObject.CreateInstance<CosmeticSkinSO>();
                skin.PrimaryColor = Color.white;
                skin.EnergyBandColor = new Color(1f, 0.4f, 0.1f, 1f);
                launcher.ApplySkin(skin);

                Vector3 preLaunchBarrelPos = barrel.transform.localPosition;
                launcher.PlayLaunch(1f);
                Assert.Less(barrel.transform.localPosition.x, preLaunchBarrelPos.x, "Launch must trigger immediate backward recoil.");
                Object.DestroyImmediate(skin);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
