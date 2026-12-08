using System;
using System.Globalization;
using NeonSling.Core;
using UnityEngine;

namespace NeonSling.Runtime.Services
{
    /// <summary>
    /// Simulates a 1.2s unscaled-time rewarded ad watch flow before returning completion.
    /// Pause/TimeScale-safe and deterministically step-testable in EditMode via TickSimulation.
    /// </summary>
    public sealed class MockRewardedAdsService : MonoBehaviour, IAdsService
    {
        public const float DefaultSimulatedDurationSeconds = 1.2f;

        [SerializeField, Min(0f)] private float _simulatedWatchSeconds = DefaultSimulatedDurationSeconds;
        [SerializeField] private bool _adInventoryAvailable = true;
        [SerializeField] private bool _logToConsole = true;

        private bool _isShowingAd;
        private float _remainingWatchSeconds;
        private string _activePlacement;
        private Action<bool> _pendingCallback;

        public float SimulatedWatchSeconds
        {
            get => _simulatedWatchSeconds;
            set => _simulatedWatchSeconds = Mathf.Max(0f, value);
        }

        public bool AdInventoryAvailable
        {
            get => _adInventoryAvailable;
            set => _adInventoryAvailable = value;
        }

        public bool LogToConsole
        {
            get => _logToConsole;
            set => _logToConsole = value;
        }

        public bool IsShowingAd => _isShowingAd;

        public float RemainingWatchSeconds => _isShowingAd ? Mathf.Max(0f, _remainingWatchSeconds) : 0f;

        public float NormalizedProgress
        {
            get
            {
                if (!_isShowingAd) return 0f;
                if (_simulatedWatchSeconds <= 0.0001f) return 1f;
                return Mathf.Clamp01(1f - (_remainingWatchSeconds / _simulatedWatchSeconds));
            }
        }

        public bool IsRewardedAdReady => _adInventoryAvailable && !_isShowingAd;

        public void ShowRewardedAd(string placement, Action<bool> onCompleted)
        {
            string safePlacement = string.IsNullOrWhiteSpace(placement) ? "default_rewarded" : placement;

            if (!IsRewardedAdReady)
            {
                if (_logToConsole)
                {
                    Debug.LogWarning($"[MockAds] Rewarded ad not ready | placement={safePlacement}");
                }
                onCompleted?.Invoke(false);
                return;
            }

            _isShowingAd = true;
            _activePlacement = safePlacement;
            _pendingCallback = onCompleted;
            _remainingWatchSeconds = Mathf.Max(0f, _simulatedWatchSeconds);

            if (_logToConsole)
            {
                string dur = _remainingWatchSeconds.ToString("F1", CultureInfo.InvariantCulture);
                Debug.Log($"[MockAds] Started rewarded ad simulation ({dur}s) | placement={safePlacement}");
            }

            if (_remainingWatchSeconds <= 0f)
            {
                FinishActiveAd(rewarded: true);
            }
        }

        public void TickSimulation(float unscaledDeltaSeconds)
        {
            if (!_isShowingAd || unscaledDeltaSeconds <= 0f)
            {
                return;
            }

            _remainingWatchSeconds -= unscaledDeltaSeconds;
            if (_remainingWatchSeconds <= 0f)
            {
                FinishActiveAd(rewarded: true);
            }
        }

        public void CancelActiveAd()
        {
            if (!_isShowingAd)
            {
                return;
            }

            FinishActiveAd(rewarded: false);
        }

        private void Update()
        {
            if (_isShowingAd)
            {
                TickSimulation(Time.unscaledDeltaTime);
            }
        }

        private void OnDisable()
        {
            if (_isShowingAd)
            {
                FinishActiveAd(rewarded: false);
            }
        }

        private void FinishActiveAd(bool rewarded)
        {
            string finishedPlacement = _activePlacement;
            Action<bool> callback = _pendingCallback;

            _isShowingAd = false;
            _remainingWatchSeconds = 0f;
            _activePlacement = null;
            _pendingCallback = null;

            if (_logToConsole)
            {
                Debug.Log($"[MockAds] Completed rewarded ad simulation | placement={finishedPlacement} | rewarded={rewarded}");
            }

            callback?.Invoke(rewarded);
        }
    }
}
