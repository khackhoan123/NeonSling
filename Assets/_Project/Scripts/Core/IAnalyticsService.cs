namespace NeonSling.Core
{
    /// <summary>
    /// SDK-agnostic analytics contract decoupling gameplay & economy events from 3rd-party telemetry providers.
    /// </summary>
    public interface IAnalyticsService
    {
        void LogRunStarted(int runNumber, string equippedBallSkinId, string equippedLauncherSkinId);

        void LogRunCompleted(int runNumber, float distanceMeters, int earnedCoins, bool isNewBest);

        void LogUpgradePurchased(UpgradeType upgradeType, int newLevel, int costSpent, int remainingCoins);

        void LogSkinUnlocked(string skinId, CosmeticCategory category, UnlockMethod unlockMethod, int costOrAds);

        void LogRewardedAdCompleted(string placement, bool rewarded);
    }
}
