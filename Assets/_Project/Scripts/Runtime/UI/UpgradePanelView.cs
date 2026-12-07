using System;
using System.Collections.Generic;
using NeonSling.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NeonSling.Runtime.UI
{
    public sealed class UpgradePanelView : MonoBehaviour
    {
        [Serializable]
        public struct UpgradeSlotBinding
        {
            public UpgradeType Type;
            public string FallbackTitle;
            public Button Button;
            public TMP_Text Label;
        }

        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _summaryText;

        [Header("Power Upgrade")]
        [SerializeField] private Button _powerButton;
        [SerializeField] private TMP_Text _powerLabel;

        [Header("Bounce Upgrade")]
        [SerializeField] private Button _bounceButton;
        [SerializeField] private TMP_Text _bounceLabel;

        [Header("Boost Force Upgrade")]
        [SerializeField] private Button _boostButton;
        [SerializeField] private TMP_Text _boostLabel;

        [Header("Income Upgrade")]
        [SerializeField] private Button _incomeButton;
        [SerializeField] private TMP_Text _incomeLabel;

        [Header("Optional Data-Driven Slot Overrides")]
        [SerializeField] private UpgradeSlotBinding[] _additionalSlots;

        [Header("Rewarded Ad x2 Coins")]
        [SerializeField] private Button _doubleCoinsButton;
        [SerializeField] private TMP_Text _doubleCoinsLabel;

        [Header("Shop")]
        [SerializeField] private Button _shopButton;

        [Header("Play Again")]
        [SerializeField] private Button _playAgainButton;

        private readonly List<UpgradeSlotBinding> _resolvedSlots = new List<UpgradeSlotBinding>(4);
        private bool _slotsResolved;

        public void Bind(
            Action<UpgradeType> onUpgradeRequested,
            Action onPlayAgain,
            Action onClaimDoubleCoins = null,
            Action onOpenShop = null)
        {
            EnsureSlotsResolved();

            for (int i = 0; i < _resolvedSlots.Count; i++)
            {
                UpgradeSlotBinding slot = _resolvedSlots[i];
                if (slot.Button == null) continue;

                UpgradeType capturedType = slot.Type;
                slot.Button.onClick.RemoveAllListeners();
                slot.Button.onClick.AddListener(() => onUpgradeRequested?.Invoke(capturedType));
            }

            if (_doubleCoinsButton != null)
            {
                _doubleCoinsButton.onClick.RemoveAllListeners();
                _doubleCoinsButton.onClick.AddListener(() => onClaimDoubleCoins?.Invoke());
            }

            if (_shopButton != null)
            {
                _shopButton.onClick.RemoveAllListeners();
                _shopButton.onClick.AddListener(() => onOpenShop?.Invoke());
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

        public void RefreshUpgrades(int coins, UpgradeService upgradeService)
        {
            if (upgradeService == null) return;

            EnsureSlotsResolved();
            for (int i = 0; i < _resolvedSlots.Count; i++)
            {
                UpgradeSlotBinding slot = _resolvedSlots[i];
                int level = upgradeService.GetLevel(slot.Type);
                int cost = upgradeService.GetNextCost(slot.Type);
                bool isMax = upgradeService.IsMaxLevel(slot.Type);
                string title = upgradeService.TryGetSpec(slot.Type, out UpgradeSpec spec)
                    ? spec.DisplayName
                    : slot.FallbackTitle;

                bool affordable = !isMax && coins >= cost;
                UpdateButton(slot.Button, slot.Label, title, level, cost, affordable, isMax);
            }
        }

        public void RefreshDoubleCoinsButton(bool canClaim, bool alreadyClaimed, bool inProgress, int bonusCoins)
        {
            if (_doubleCoinsButton != null)
            {
                _doubleCoinsButton.interactable = canClaim;
            }

            if (_doubleCoinsLabel != null)
            {
                if (alreadyClaimed)
                {
                    _doubleCoinsLabel.text = "x2 CLAIMED!";
                }
                else if (inProgress)
                {
                    _doubleCoinsLabel.text = "WATCHING AD...";
                }
                else
                {
                    _doubleCoinsLabel.text = bonusCoins > 0
                        ? $"WATCH AD x2 (+{bonusCoins} C)"
                        : "WATCH AD x2";
                }
            }
        }

        private void EnsureSlotsResolved()
        {
            if (_slotsResolved) return;
            _slotsResolved = true;
            _resolvedSlots.Clear();

            TryAddBuiltInSlot(UpgradeType.Power, "POWER", _powerButton, _powerLabel);
            TryAddBuiltInSlot(UpgradeType.Bounce, "BOUNCE", _bounceButton, _bounceLabel);
            TryAddBuiltInSlot(UpgradeType.BoostForce, "BOOST", _boostButton, _boostLabel);
            TryAddBuiltInSlot(UpgradeType.Income, "INCOME", _incomeButton, _incomeLabel);

            if (_additionalSlots != null)
            {
                for (int i = 0; i < _additionalSlots.Length; i++)
                {
                    UpgradeSlotBinding extra = _additionalSlots[i];
                    if (extra.Button != null || extra.Label != null)
                    {
                        _resolvedSlots.Add(extra);
                    }
                }
            }
        }

        private void TryAddBuiltInSlot(UpgradeType type, string fallbackTitle, Button button, TMP_Text label)
        {
            if (button == null && label == null) return;

            _resolvedSlots.Add(new UpgradeSlotBinding
            {
                Type = type,
                FallbackTitle = fallbackTitle,
                Button = button,
                Label = label
            });
        }

        private static void UpdateButton(
            Button btn,
            TMP_Text label,
            string title,
            int level,
            int cost,
            bool affordable,
            bool isMaxLevel)
        {
            if (btn != null)
            {
                btn.interactable = affordable;
            }

            if (label != null)
            {
                label.text = isMaxLevel
                    ? $"{title} MAX"
                    : $"{title} Lv.{level + 1}\n{cost} C";
            }
        }
    }
}
