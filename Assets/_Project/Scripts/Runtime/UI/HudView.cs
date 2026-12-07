using TMPro;
using UnityEngine;

namespace NeonSling.Runtime.UI
{
    public sealed class HudView : MonoBehaviour
    {
        [SerializeField] private TMP_Text _distanceText;
        [SerializeField] private TMP_Text _bestText;
        [SerializeField] private TMP_Text _coinsText;

        private int _lastDistanceTenths = -1;
        private int _lastCoins = int.MinValue;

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
