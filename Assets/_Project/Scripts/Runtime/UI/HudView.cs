using System;
using NeonSling.Runtime.Feedback;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NeonSling.Runtime.UI
{
    /// <summary>
    /// Top Safe-Area HUD for NeonSling (9:16 Mobile Hybrid-Casual):
    /// - Coins pill with smooth rolling number counter & pop feedback
    /// - Live distance readout & Best distance pill
    /// - Sound Mute toggle button
    /// - SKINS shop button (visible only in AimingState)
    /// - Glowing "NEW RECORD!" banner when the ball crosses the BEST flag mid-flight
    /// Zero-GC during active ball flight.
    /// </summary>
    public sealed class HudView : MonoBehaviour
    {
        [Header("Distance & Best")]
        [SerializeField] private TMP_Text _distanceText;
        [SerializeField] private TMP_Text _bestText;

        [Header("Coins Pill (Smooth Roll)")]
        [SerializeField] private TMP_Text _coinsText;
        [SerializeField] private RectTransform _coinsPillRect;

        [Header("Controls")]
        [SerializeField] private Button _soundToggleButton;
        [SerializeField] private Image _soundIconImage;
        [SerializeField] private GameObject _soundMutedIndicator;
        [SerializeField] private Button _skinsButton;

        [Header("New Record Banner")]
        [SerializeField] private GameObject _newRecordRoot;
        [SerializeField] private RectTransform _newRecordRect;
        [SerializeField] private CanvasGroup _newRecordCanvasGroup;
        [SerializeField] private TMP_Text _newRecordText;
        [SerializeField] private AnimationCurve _newRecordPopCurve = new AnimationCurve(
            new Keyframe(0f, 0.25f, 0f, 4.5f),
            new Keyframe(0.55f, 1.14f, 0f, 0f),
            new Keyframe(1f, 1f, 0f, 0f));

        private int _lastDistanceTenths = -1;
        private int _displayedCoins = int.MinValue;
        private int _targetCoins;
        private float _rollingCoinsFloat;
        private bool _isRollingCoins;
        private float _coinPunchTimer;

        private bool _newRecordAnimActive;
        private float _newRecordAnimTime;
        private const float NewRecordPopDuration = 0.34f;
        private const float NewRecordHoldDuration = 1.35f;
        private const float NewRecordFadeDuration = 0.38f;

        private ProceduralSfxPlayer _sfxPlayer;

        private void Awake()
        {
            _sfxPlayer = FindAnyObjectByType<ProceduralSfxPlayer>();

            if (_soundToggleButton != null)
            {
                RefreshSoundIcon();
                _soundToggleButton.onClick.RemoveAllListeners();
                _soundToggleButton.onClick.AddListener(HandleSoundToggleClicked);
            }

            ResetNewRecordBanner();
        }

        public void BindShopButton(Action onOpenShop)
        {
            if (_skinsButton == null) return;
            _skinsButton.onClick.RemoveAllListeners();
            if (onOpenShop != null)
            {
                _skinsButton.onClick.AddListener(() => onOpenShop.Invoke());
            }
        }

        public void SetSkinsButtonVisible(bool visible)
        {
            if (_skinsButton != null && _skinsButton.gameObject.activeSelf != visible)
            {
                _skinsButton.gameObject.SetActive(visible);
            }
        }

        private void HandleSoundToggleClicked()
        {
            if (_sfxPlayer != null)
            {
                _sfxPlayer.ToggleMute();
                RefreshSoundIcon();
            }
        }

        private void RefreshSoundIcon()
        {
            bool muted = _sfxPlayer != null && _sfxPlayer.IsMuted;
            if (_soundIconImage != null)
            {
                _soundIconImage.color = muted
                    ? new Color(0.58f, 0.64f, 0.72f, 0.55f)
                    : Color.white;
            }
            if (_soundMutedIndicator != null)
            {
                _soundMutedIndicator.SetActive(muted);
            }
        }

        public void SetDistance(float meters)
        {
            if (_distanceText == null) return;

            float clamped = Mathf.Max(0f, meters);
            int tenths = Mathf.RoundToInt(clamped * 10f);
            if (tenths == _lastDistanceTenths) return;

            _lastDistanceTenths = tenths;
            _distanceText.SetText("{0:0.0} m", tenths * 0.1f);
        }

        public void SetBestDistance(float bestMeters)
        {
            if (_bestText != null)
            {
                _bestText.SetText("BEST {0:0.0}m", Mathf.Max(0f, bestMeters));
            }
        }

        public void SetCoins(int coins, bool instant = false)
        {
            if (_coinsText == null) return;

            if (instant || _displayedCoins == int.MinValue)
            {
                _targetCoins = coins;
                _displayedCoins = coins;
                _rollingCoinsFloat = coins;
                _isRollingCoins = false;
                _coinsText.SetText("{0:0}", coins);
                return;
            }

            if (coins == _targetCoins) return;

            bool gained = coins > _targetCoins;
            _targetCoins = coins;
            _isRollingCoins = true;
            if (gained)
            {
                _coinPunchTimer = 0.22f;
            }
        }

        public void TriggerNewRecordBanner()
        {
            if (_newRecordRoot == null) return;

            _newRecordRoot.SetActive(true);
            _newRecordAnimActive = true;
            _newRecordAnimTime = 0f;

            if (_newRecordCanvasGroup != null)
            {
                _newRecordCanvasGroup.alpha = 1f;
            }
            if (_newRecordRect != null)
            {
                _newRecordRect.localScale = Vector3.one * 0.25f;
            }
            if (_newRecordText != null)
            {
                _newRecordText.SetText("NEW RECORD!");
            }
        }

        public void ResetNewRecordBanner()
        {
            _newRecordAnimActive = false;
            _newRecordAnimTime = 0f;
            if (_newRecordRoot != null)
            {
                _newRecordRoot.SetActive(false);
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            if (_isRollingCoins && _coinsText != null)
            {
                float diff = _targetCoins - _rollingCoinsFloat;
                float speed = Mathf.Max(45f, Mathf.Abs(diff) * 7.5f);
                _rollingCoinsFloat = Mathf.MoveTowards(_rollingCoinsFloat, _targetCoins, speed * dt);

                int rounded = Mathf.RoundToInt(_rollingCoinsFloat);
                if (rounded != _displayedCoins)
                {
                    _displayedCoins = rounded;
                    _coinsText.SetText("{0:0}", _displayedCoins);
                }

                if (Mathf.Abs(_rollingCoinsFloat - _targetCoins) < 0.05f)
                {
                    _rollingCoinsFloat = _targetCoins;
                    if (_displayedCoins != _targetCoins)
                    {
                        _displayedCoins = _targetCoins;
                        _coinsText.SetText("{0:0}", _displayedCoins);
                    }
                    _isRollingCoins = false;
                }
            }

            if (_coinPunchTimer > 0f && _coinsPillRect != null)
            {
                _coinPunchTimer = Mathf.Max(0f, _coinPunchTimer - dt);
                float normalized = _coinPunchTimer / 0.22f;
                float scale = 1f + Mathf.Sin(normalized * Mathf.PI) * 0.12f;
                _coinsPillRect.localScale = new Vector3(scale, scale, 1f);
            }

            if (_newRecordAnimActive)
            {
                UpdateNewRecordBanner(dt);
            }
        }

        private void UpdateNewRecordBanner(float dt)
        {
            _newRecordAnimTime += dt;

            if (_newRecordAnimTime <= NewRecordPopDuration)
            {
                float p = _newRecordAnimTime / NewRecordPopDuration;
                float scale = _newRecordPopCurve != null ? _newRecordPopCurve.Evaluate(p) : Mathf.Lerp(0.3f, 1f, p);
                if (_newRecordRect != null)
                {
                    _newRecordRect.localScale = new Vector3(scale, scale, 1f);
                }
                if (_newRecordCanvasGroup != null)
                {
                    _newRecordCanvasGroup.alpha = Mathf.Clamp01(p * 2.5f);
                }
                return;
            }

            float holdEnd = NewRecordPopDuration + NewRecordHoldDuration;
            if (_newRecordAnimTime <= holdEnd)
            {
                float pulse = 1f + Mathf.Sin((_newRecordAnimTime - NewRecordPopDuration) * 14f) * 0.05f;
                if (_newRecordRect != null)
                {
                    _newRecordRect.localScale = new Vector3(pulse, pulse, 1f);
                }
                return;
            }

            float fadeProgress = (_newRecordAnimTime - holdEnd) / NewRecordFadeDuration;
            if (fadeProgress < 1f)
            {
                if (_newRecordCanvasGroup != null)
                {
                    _newRecordCanvasGroup.alpha = 1f - fadeProgress;
                }
                return;
            }

            ResetNewRecordBanner();
        }
    }
}
