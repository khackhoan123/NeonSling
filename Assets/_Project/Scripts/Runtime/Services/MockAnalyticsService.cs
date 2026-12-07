using System;
using System.Globalization;
using NeonSling.Core;
using UnityEngine;

namespace NeonSling.Runtime.Services
{
    /// <summary>
    /// Product/QA-friendly mock analytics logger producing structured [Analytics] telemetry lines.
    /// </summary>
    public sealed class MockAnalyticsService : IAnalyticsService
    {
        private readonly Action<string> _logSink;

        public string LastLogMessage { get; private set; } = string.Empty;
        public int LoggedEventCount { get; private set; }

        public MockAnalyticsService(Action<string> logSink = null)
        {
            _logSink = logSink ?? Debug.Log;
        }

        public void LogRunStarted(int runNumber, string equippedBallSkinId, string equippedLauncherSkinId)
        {
            string ball = string.IsNullOrWhiteSpace(equippedBallSkinId) ? "none" : equippedBallSkinId;
            string launcher = string.IsNullOrWhiteSpace(equippedLauncherSkinId) ? "none" : equippedLauncherSkinId;
            Emit($"[Analytics] event=run_started | run={runNumber} | ball_skin={ball} | launcher_skin={launcher}");
        }

        public void LogRunCompleted(int runNumber, float distanceMeters, int earnedCoins, bool isNewBest)
        {
            string formattedDist = distanceMeters.ToString("F1", CultureInfo.InvariantCulture);
            Emit($"[Analytics] event=run_completed | run={runNumber} | distance_m={formattedDist} | earned_coins={earnedCoins} | new_best={isNewBest}");
        }

        public void LogUpgradePurchased(UpgradeType upgradeType, int newLevel, int costSpent, int remainingCoins)
        {
            Emit($"[Analytics] event=upgrade_purchased | type={upgradeType} | new_level={newLevel} | cost={costSpent} | remaining_coins={remainingCoins}");
        }

        public void LogSkinUnlocked(string skinId, CosmeticCategory category, UnlockMethod unlockMethod, int costOrAds)
        {
            string safeId = string.IsNullOrWhiteSpace(skinId) ? "unknown" : skinId;
            Emit($"[Analytics] event=skin_unlocked | skin_id={safeId} | category={category} | method={unlockMethod} | cost_or_ads={costOrAds}");
        }

        public void LogRewardedAdCompleted(string placement, bool rewarded)
        {
            string safePlacement = string.IsNullOrWhiteSpace(placement) ? "unknown" : placement;
            Emit($"[Analytics] event=rewarded_ad_completed | placement={safePlacement} | rewarded={rewarded}");
        }

        private void Emit(string message)
        {
            LastLogMessage = message;
            LoggedEventCount++;
            _logSink?.Invoke(message);
        }
    }
}
