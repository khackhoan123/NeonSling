using System;

namespace NeonSling.Core
{
    /// <summary>
    /// SDK-agnostic rewarded ads contract decoupling monetization flows from ad mediation SDKs.
    /// </summary>
    public interface IAdsService
    {
        bool IsRewardedAdReady { get; }

        void ShowRewardedAd(string placement, Action<bool> onCompleted);
    }
}
