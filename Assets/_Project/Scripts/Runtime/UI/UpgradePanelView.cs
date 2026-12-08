using System;
using System.Collections.Generic;
using NeonSling.Core;
using NeonSling.Runtime.Config;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NeonSling.Runtime.UI
{
    /// <summary>
    /// End-of-Run Result & 2x2 Upgrade Panel (9:16 Mobile Hybrid-Casual):
    /// - Full-screen dark scrim + smooth C# AnimationCurve spring pop-in
    /// - Distance, Best/NEW RECORD badge, Earned Coins summary
    /// - WATCH AD (x2 COINS) rewarded button with claimed lock state
    /// - 2x2 Grid of 4 Upgrade Cards (Power, Bounce, Boost, Income) with Icon, Level, Stat Delta, Price, Affordable state
    /// - Prominent 3D "PLAY AGAIN" CTA button
    /// </summary>
    public sealed class UpgradePanelView : MonoBehaviour
    {
        [Serializable]
        public struct UpgradeSlotBinding
        {
            public UpgradeType Type;
            public string FallbackTitle;
            public Button Button;
            public TMP_Text Label;
            public TMP_Text TitleText;
            public TMP_Text LevelText;
            public TMP_Text DeltaText;
            public TMP_Text CostText;
            public Image IconImage;
            public Image CardBackground;
            public Image GlowBorder;
            public Image CostBadgeBackground;
        }

        [Header("Root & Pop-In Animation")]
        [SerializeField] private GameObject _root;
        [SerializeField] private CanvasGroup _scrimCanvasGroup;
        [SerializeField] private RectTransform _cardTransform;
        [SerializeField] private AnimationCurve _popInCurve = new AnimationCurve(
            new Keyframe(0f, 0.72f, 0f, 3.2f),
            new Keyframe(0.68f, 1.04f, 0f, 0f),
            new Keyframe(1f, 1f, 0f, 0f));
        [SerializeField] private float _popInDuration = 0.26f;

        [Header("Summary Header")]
        [SerializeField] private TMP_Text _summaryText;
        [SerializeField] private TMP_Text _distanceValueText;
        [SerializeField] private TMP_Text _bestValueText;
        [SerializeField] private GameObject _newRecordBadge;
        [SerializeField] private TMP_Text _earnedCoinsText;

        [Header("Legacy / Direct Upgrade Slots")]
        [SerializeField] private Button _powerButton;
        [SerializeField] private TMP_Text _powerLabel;
        [SerializeField] private Button _bounceButton;
        [SerializeField] private TMP_Text _bounceLabel;
        [SerializeField] private Button _boostButton;
        [SerializeField] private TMP_Text _boostLabel;
        [SerializeField] private Button _incomeButton;
        [SerializeField] private TMP_Text _incomeLabel;

        [Header("Data-Driven 2x2 Upgrade Cards")]
        [SerializeField] private UpgradeSlotBinding[] _additionalSlots;

        [Header("Rewarded Ad x2 Coins")]
        [SerializeField] private Button _doubleCoinsButton;
        [SerializeField] private TMP_Text _doubleCoinsLabel;
        [SerializeField] private Image _doubleCoinsBackground;

        [Header("Shop & Play Again")]
        [SerializeField] private Button _shopButton;
        [SerializeField] private Button _playAgainButton;

        // MASTER.md Dark-Mode High-Contrast Palette (>= 4.5:1)
        private static readonly Color CardAffordableBg = new Color(0.098f, 0.129f, 0.204f, 1f);    // #192134
        private static readonly Color CardLockedBg = new Color(0.075f, 0.090f, 0.145f, 0.92f);     // Muted dark
        private static readonly Color CostAffordableBg = new Color(0.133f, 0.773f, 0.369f, 1f);    // #22C55E
        private static readonly Color CostLockedBg = new Color(0.20f, 0.24f, 0.33f, 1f);           // Muted slate
        private static readonly Color CostAffordableText = new Color(0.059f, 0.090f, 0.165f, 1f);  // #0F172A (8.6:1 on #22C55E)
        private static readonly Color CostLockedText = new Color(0.580f, 0.639f, 0.722f, 1f);      // #94A3B8
        private static readonly Color GlowAffordable = new Color(0.145f, 0.588f, 0.98f, 0.85f);    // Electric Neon Blue
        private static readonly Color GlowLocked = new Color(1f, 1f, 1f, 0.08f);
        private static readonly Color AdReadyBg = new Color(0.980f, 0.800f, 0.082f, 1f);           // Vibrant Gold
        private static readonly Color AdLockedBg = new Color(0.20f, 0.24f, 0.33f, 1f);
        private static readonly Color AdReadyText = new Color(0.059f, 0.090f, 0.165f, 1f);         // #0F172A
        private static readonly Color AdLockedText = new Color(0.75f, 0.80f, 0.88f, 1f);

        private readonly List<UpgradeSlotBinding> _resolvedSlots = new List<UpgradeSlotBinding>(4);
        private bool _slotsResolved;
        private bool _isPoppingIn;
        private float _popElapsed;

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
            GameObject target = _root != null ? _root : gameObject;
            target.SetActive(visible);

            if (visible)
            {
                _isPoppingIn = true;
                _popElapsed = 0f;
                if (_scrimCanvasGroup != null)
                {
                    _scrimCanvasGroup.alpha = 0f;
                }
                if (_cardTransform != null)
                {
                    _cardTransform.localScale = Vector3.one * 0.72f;
                }
            }
            else
            {
                _isPoppingIn = false;
            }
        }

        private void Update()
        {
            if (!_isPoppingIn) return;

            _popElapsed += Time.unscaledDeltaTime;
            float duration = Mathf.Max(0.05f, _popInDuration);
            float t = Mathf.Clamp01(_popElapsed / duration);

            if (_scrimCanvasGroup != null)
            {
                _scrimCanvasGroup.alpha = t;
            }

            if (_cardTransform != null)
            {
                float s = _popInCurve != null ? _popInCurve.Evaluate(t) : Mathf.Lerp(0.72f, 1f, t);
                _cardTransform.localScale = new Vector3(s, s, 1f);
            }

            if (t >= 1f)
            {
                _isPoppingIn = false;
            }
        }

        public void RefreshSummary(float distance, float bestDistance, int earnedCoins, bool isNewBest)
        {
            if (_distanceValueText != null)
            {
                _distanceValueText.SetText("{0:0.0} m", Mathf.Max(0f, distance));
            }

            if (_bestValueText != null)
            {
                _bestValueText.SetText("BEST {0:0.0}m", Mathf.Max(0f, bestDistance));
            }

            if (_newRecordBadge != null)
            {
                _newRecordBadge.SetActive(isNewBest);
            }

            if (_earnedCoinsText != null)
            {
                _earnedCoinsText.SetText("+{0:0}", earnedCoins);
            }

            if (_summaryText != null)
            {
                string bestBadge = isNewBest ? "NEW RECORD!" : $"BEST: {bestDistance:0.0}m";
                _summaryText.text = $"DISTANCE: {distance:0.0}m\n{bestBadge}\n+{earnedCoins} COINS";
            }
        }

        public void RefreshUpgrades(int coins, UpgradeService upgradeService, SlingBalanceSO balance = null)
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
                UpdateSlot(slot, title, level, cost, affordable, isMax, balance);
            }
        }

        public void RefreshDoubleCoinsButton(bool canClaim, bool alreadyClaimed, bool inProgress, int bonusCoins)
        {
            if (_doubleCoinsButton != null)
            {
                _doubleCoinsButton.interactable = canClaim;
            }

            if (_doubleCoinsBackground != null)
            {
                _doubleCoinsBackground.color = canClaim ? AdReadyBg : AdLockedBg;
            }

            if (_doubleCoinsLabel != null)
            {
                _doubleCoinsLabel.color = canClaim ? AdReadyText : AdLockedText;
                if (alreadyClaimed)
                {
                    _doubleCoinsLabel.text = "x2 COINS CLAIMED!";
                }
                else if (inProgress)
                {
                    _doubleCoinsLabel.text = "WATCHING AD...";
                }
                else
                {
                    _doubleCoinsLabel.text = bonusCoins > 0
                        ? $"WATCH AD (x2 COINS)  +{bonusCoins}"
                        : "WATCH AD (x2 COINS)";
                }
            }
        }

        private void EnsureSlotsResolved()
        {
            if (_slotsResolved) return;
            _slotsResolved = true;
            _resolvedSlots.Clear();

            if (_additionalSlots != null && _additionalSlots.Length > 0)
            {
                for (int i = 0; i < _additionalSlots.Length; i++)
                {
                    UpgradeSlotBinding extra = _additionalSlots[i];
                    if (extra.Button != null || extra.Label != null || extra.TitleText != null)
                    {
                        _resolvedSlots.Add(extra);
                    }
                }
            }

            if (_resolvedSlots.Count == 0)
            {
                TryAddBuiltInSlot(UpgradeType.Power, "POWER", _powerButton, _powerLabel);
                TryAddBuiltInSlot(UpgradeType.Bounce, "BOUNCE", _bounceButton, _bounceLabel);
                TryAddBuiltInSlot(UpgradeType.BoostForce, "BOOST", _boostButton, _boostLabel);
                TryAddBuiltInSlot(UpgradeType.Income, "INCOME", _incomeButton, _incomeLabel);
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

        private static void UpdateSlot(
            UpgradeSlotBinding slot,
            string title,
            int level,
            int cost,
            bool affordable,
            bool isMaxLevel,
            SlingBalanceSO balance)
        {
            if (slot.Button != null)
            {
                slot.Button.interactable = affordable;
            }

            if (slot.TitleText != null)
            {
                slot.TitleText.text = title;
            }

            if (slot.LevelText != null)
            {
                slot.LevelText.SetText("LV.{0:0}", level + 1);
            }

            if (slot.DeltaText != null)
            {
                slot.DeltaText.text = FormatStatSummary(slot.Type, level, isMaxLevel, balance);
            }

            if (slot.CostText != null)
            {
                slot.CostText.text = isMaxLevel ? "MAX" : cost.ToString();
                slot.CostText.color = affordable ? CostAffordableText : CostLockedText;
            }

            if (slot.CardBackground != null)
            {
                slot.CardBackground.color = affordable ? CardAffordableBg : CardLockedBg;
            }

            if (slot.GlowBorder != null)
            {
                slot.GlowBorder.color = affordable ? GlowAffordable : GlowLocked;
            }

            if (slot.CostBadgeBackground != null)
            {
                slot.CostBadgeBackground.color = affordable ? CostAffordableBg : CostLockedBg;
            }

            if (slot.IconImage != null)
            {
                slot.IconImage.color = affordable ? Color.white : new Color(0.65f, 0.70f, 0.78f, 0.75f);
            }

            // Legacy single-label fallback
            if (slot.Label != null && slot.TitleText == null)
            {
                slot.Label.text = isMaxLevel
                    ? $"{title} MAX"
                    : $"{title} Lv.{level + 1}\n{cost} C";
            }
        }

        private static string FormatStatSummary(UpgradeType type, int level, bool isMaxLevel, SlingBalanceSO balance)
        {
            float baseSpeed = balance != null ? balance.BaseLaunchSpeed : 24f;
            float powerPerLevel = balance != null ? balance.PowerSpeedPerLevel : 2.6f;

            float baseBounce = balance != null ? balance.BaseBounciness : 0.56f;
            float bouncePerLevel = balance != null ? balance.BouncinessPerLevel : 0.04f;
            float maxBounce = balance != null ? balance.MaxBounciness : 0.84f;

            float boostPerLevel = balance != null ? balance.BoostPerLevel : 0.12f;
            float incomePerLevel = balance != null ? balance.IncomePerLevel : 0.25f;

            switch (type)
            {
                case UpgradeType.Power:
                {
                    float current = baseSpeed + (level * powerPerLevel);
                    return isMaxLevel
                        ? $"{current:0.0} SPD (MAX)"
                        : $"{current:0.0} (+{powerPerLevel:0.0}) SPD";
                }
                case UpgradeType.Bounce:
                {
                    float current = SlingCalculator.CalculateBounciness(level, baseBounce, bouncePerLevel, maxBounce) * 100f;
                    float next = SlingCalculator.CalculateBounciness(level + 1, baseBounce, bouncePerLevel, maxBounce) * 100f;
                    float delta = Mathf.Max(0f, next - current);
                    return isMaxLevel || delta < 0.05f
                        ? $"{current:0}% BNC (MAX)"
                        : $"{current:0}% (+{delta:0}%)";
                }
                case UpgradeType.BoostForce:
                {
                    float current = SlingCalculator.CalculateBoostMultiplier(level, boostPerLevel) * 100f;
                    float delta = boostPerLevel * 100f;
                    return isMaxLevel
                        ? $"{current:0}% BST (MAX)"
                        : $"{current:0}% (+{delta:0}%)";
                }
                case UpgradeType.Income:
                {
                    float current = SlingCalculator.CalculateIncomeMultiplier(level, incomePerLevel) * 100f;
                    float delta = incomePerLevel * 100f;
                    return isMaxLevel
                        ? $"{current:0}% INC (MAX)"
                        : $"{current:0}% (+{delta:0}%)";
                }
                default:
                    return isMaxLevel ? "MAXED" : "+1 LVL";
            }
        }
    }
}
