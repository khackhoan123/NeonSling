using NeonSling.Runtime.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NeonSling.Runtime.UI
{
    /// <summary>
    /// Displays a clean 1.2s simulated rewarded ad overlay with a smooth progress bar
    /// whenever MockRewardedAdsService is active. Zero-GC while idle.
    /// </summary>
    public sealed class AdSimulationOverlay : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private Image _progressFill;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _countdownText;

        private MockRewardedAdsService _adsService;
        private bool _isVisible;
        private int _lastTenths = -1;

        public void Bind(MockRewardedAdsService adsService)
        {
            _adsService = adsService;
            SetOverlayActive(false);
        }

        private void Awake()
        {
            SetOverlayActive(false);
        }

        private void Update()
        {
            if (_adsService == null) return;

            bool showing = _adsService.IsShowingAd;
            if (showing != _isVisible)
            {
                SetOverlayActive(showing);
                if (showing)
                {
                    transform.SetAsLastSibling();
                    _lastTenths = -1;
                    if (_titleText != null)
                    {
                        _titleText.text = "WATCHING REWARDED AD...";
                    }
                }
            }

            if (!showing) return;

            if (_progressFill != null)
            {
                _progressFill.fillAmount = _adsService.NormalizedProgress;
            }

            if (_countdownText != null)
            {
                float rem = Mathf.Max(0f, _adsService.RemainingWatchSeconds);
                int tenths = Mathf.CeilToInt(rem * 10f);
                if (tenths != _lastTenths)
                {
                    _lastTenths = tenths;
                    _countdownText.SetText("{0:0.0}s", tenths * 0.1f);
                }
            }
        }

        private void SetOverlayActive(bool active)
        {
            _isVisible = active;
            if (_root != null)
            {
                _root.SetActive(active);
            }
            else if (gameObject != null)
            {
                // Keep component alive if _root isn't assigned separately
                if (transform.childCount > 0)
                {
                    for (int i = 0; i < transform.childCount; i++)
                    {
                        transform.GetChild(i).gameObject.SetActive(active);
                    }
                }
            }
        }
    }
}
