using System;

namespace NeonSling.Core
{
    /// <summary>
    /// Pure C# coordinator for end-of-run coin payout and at-most-once "x2 Earned Coins" rewarded ad bonus.
    /// </summary>
    public sealed class RunRewardTracker
    {
        public const string DoubleCoinsPlacement = "result_double_coins";

        private int _runToken;

        public int BaseEarnedCoins { get; private set; }
        public int BonusEarnedCoins { get; private set; }
        public int TotalEarnedCoins => BaseEarnedCoins + BonusEarnedCoins;
        public bool HasClaimedDoubleCoins { get; private set; }
        public bool IsClaimInProgress { get; private set; }

        public event Action OnStateChanged;

        public void ResetForNewRun()
        {
            _runToken++;
            BaseEarnedCoins = 0;
            BonusEarnedCoins = 0;
            HasClaimedDoubleCoins = false;
            IsClaimInProgress = false;
            OnStateChanged?.Invoke();
        }

        public int RecordRunCompleted(int earnedCoins, PlayerWallet wallet)
        {
            _runToken++;
            BaseEarnedCoins = Math.Max(0, earnedCoins);
            BonusEarnedCoins = 0;
            HasClaimedDoubleCoins = false;
            IsClaimInProgress = false;

            if (BaseEarnedCoins > 0 && wallet != null)
            {
                wallet.AddCoins(BaseEarnedCoins);
            }

            OnStateChanged?.Invoke();
            return BaseEarnedCoins;
        }

        public bool CanClaimDoubleCoins(IAdsService adsService)
        {
            return BaseEarnedCoins > 0
                && !HasClaimedDoubleCoins
                && !IsClaimInProgress
                && adsService != null
                && adsService.IsRewardedAdReady;
        }

        public bool TryClaimDoubleCoins(
            IAdsService adsService,
            PlayerWallet wallet,
            IAnalyticsService analytics = null,
            Action<int> onBonusGranted = null)
        {
            if (wallet == null || !CanClaimDoubleCoins(adsService))
            {
                return false;
            }

            int expectedToken = _runToken;
            IsClaimInProgress = true;
            OnStateChanged?.Invoke();

            adsService.ShowRewardedAd(DoubleCoinsPlacement, rewarded =>
            {
                if (_runToken != expectedToken)
                {
                    return;
                }

                IsClaimInProgress = false;
                analytics?.LogRewardedAdCompleted(DoubleCoinsPlacement, rewarded);

                if (!rewarded || HasClaimedDoubleCoins)
                {
                    OnStateChanged?.Invoke();
                    return;
                }

                HasClaimedDoubleCoins = true;
                BonusEarnedCoins = BaseEarnedCoins;
                wallet.AddCoins(BonusEarnedCoins);
                onBonusGranted?.Invoke(BonusEarnedCoins);
                OnStateChanged?.Invoke();
            });

            return true;
        }
    }
}
