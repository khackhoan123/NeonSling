using TMPro;
using UnityEngine;

namespace NeonSling.Runtime.UI
{
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _distanceText;
        [SerializeField] private TMP_Text _bestText;
        [SerializeField] private TMP_Text _coinsText;
        [SerializeField] private UnityEngine.UI.Button _soundToggleButton;
        [SerializeField] private UnityEngine.UI.Image _soundIconImage;

        private int _lastDistanceTenths = -1;
        private int _lastCoins = int.MinValue;
        private NeonSling.Runtime.Feedback.ProceduralSfxPlayer _sfxPlayer;

        private void Awake()
        {
            if (_soundToggleButton != null)
            {
                _sfxPlayer = FindAnyObjectByType<NeonSling.Runtime.Feedback.ProceduralSfxPlayer>();
                RefreshSoundIcon();
                _soundToggleButton.onClick.RemoveAllListeners();
                _soundToggleButton.onClick.AddListener(HandleSoundToggleClicked);
            }
        }

        private void HandleSoundToggleClicked()
        {
            if (_sfxPlayer == null)
            {
                _sfxPlayer = FindAnyObjectByType<NeonSling.Runtime.Feedback.ProceduralSfxPlayer>();
            }
            if (_sfxPlayer != null)
            {
                _sfxPlayer.ToggleMute();
                RefreshSoundIcon();
            }
        }

        private void RefreshSoundIcon()
        {
            if (_soundIconImage == null) return;
            bool muted = _sfxPlayer != null && _sfxPlayer.IsMuted;
            _soundIconImage.color = muted ? new Color(0.45f, 0.5f, 0.6f, 0.55f) : Color.white;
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
                _bestText.SetText("BEST: {0:0.0}m", Mathf.Max(0f, bestMeters));
            }
        }

        public void SetCoins(int coins)
        {
            if (_coinsText == null || coins == _lastCoins) return;

            _lastCoins = coins;
            _coinsText.SetText("COINS: {0:0}", coins);
        }
    }
}
