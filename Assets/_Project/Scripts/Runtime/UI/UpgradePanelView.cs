using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NeonSling.Runtime.UI
{
    public sealed class UpgradePanelView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _summaryText;

        [Header("Power Upgrade")]
        [SerializeField] private Button _powerButton;
        [SerializeField] private TMP_Text _powerLabel;

        [Header("Bounce Upgrade")]
        [SerializeField] private Button _bounceButton;
        [SerializeField] private TMP_Text _bounceLabel;

        [Header("Income Upgrade")]
        [SerializeField] private Button _incomeButton;
        [SerializeField] private TMP_Text _incomeLabel;

        [Header("Play Again")]
        [SerializeField] private Button _playAgainButton;

        public void Bind(
            Action onUpgradePower,
            Action onUpgradeBounce,
            Action onUpgradeIncome,
            Action onPlayAgain)
        {
            if (_powerButton != null)
            {
                _powerButton.onClick.RemoveAllListeners();
                _powerButton.onClick.AddListener(() => onUpgradePower?.Invoke());
            }

            if (_bounceButton != null)
            {
                _bounceButton.onClick.RemoveAllListeners();
                _bounceButton.onClick.AddListener(() => onUpgradeBounce?.Invoke());
            }

            if (_incomeButton != null)
            {
                _incomeButton.onClick.RemoveAllListeners();
                _incomeButton.onClick.AddListener(() => onUpgradeIncome?.Invoke());
            }

            if (_playAgainButton != null)
            {
                _playAgainButton.onClick.RemoveAllListeners();
                _playAgainButton.onClick.AddListener(() => onPlayAgain?.Invoke());
            }
        }

        public void SetVisible(bool visible)
        {
            if (_root != null)
            {
                _root.SetActive(visible);
            }
            else
            {
                gameObject.SetActive(visible);
            }
        }

        public void RefreshSummary(float distance, float bestDistance, int earnedCoins, bool isNewBest)
        {
            if (_summaryText == null) return;
            string bestBadge = isNewBest ? "NEW RECORD!" : $"BEST: {bestDistance:0.0}m";
            _summaryText.text = $"DISTANCE: {distance:0.0}m\n{bestBadge}\n+{earnedCoins} COINS";
        }

        public void RefreshUpgradeButtons(
            int coins,
            int powerLevel, int powerCost,
            int bounceLevel, int bounceCost,
            int incomeLevel, int incomeCost)
        {
            UpdateButton(_powerButton, _powerLabel, "POWER", powerLevel, powerCost, coins >= powerCost);
            UpdateButton(_bounceButton, _bounceLabel, "BOUNCE", bounceLevel, bounceCost, coins >= bounceCost);
            UpdateButton(_incomeButton, _incomeLabel, "INCOME", incomeLevel, incomeCost, coins >= incomeCost);
        }

        private static void UpdateButton(Button btn, TMP_Text label, string title, int level, int cost, bool affordable)
        {
            if (btn != null)
            {
                btn.interactable = affordable;
            }

            if (label != null)
            {
                label.text = $"{title} Lv.{level + 1}\n{cost} C";
            }
        }
    }
}
