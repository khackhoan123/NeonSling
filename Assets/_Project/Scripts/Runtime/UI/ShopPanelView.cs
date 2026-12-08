using System;
using System.Collections.Generic;
using NeonSling.Core;
using NeonSling.Runtime.Config;
using NeonSling.Runtime.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NeonSling.Runtime.UI
{
    /// <summary>
    /// 2-Tab ("BALLS" | "SLINGS") Mobile 9:16 Cosmetic Shop Popup:
    /// - Full-screen dark scrim + smooth C# AnimationCurve pop-in
    /// - Smooth tab switching between BALLS and SLINGS
    /// - Pre-built 2x2 grid of 4 Skin Cards (zero runtime Instantiate/Destroy)
    /// - Shows Skin PNG preview, name, status/action (EQUIPPED / EQUIP / Coin Price / WATCH AD)
    /// - Selecting EQUIP immediately updates the ball or sling skin at the starting line!
    /// </summary>
    public sealed class ShopPanelView : MonoBehaviour
    {
        [Serializable]
        public struct ShopCardSlot
        {
            public GameObject Root;
            public Image CardBackground;
            public Image EquippedGlow;
            public Image PreviewImage;
            public TMP_Text NameText;
            public TMP_Text SubStatusText;
            public Button ActionButton;
            public Image ActionBackground;
            public Image ActionIcon;
            public TMP_Text ActionLabel;
        }

        [Header("Root & Animation")]
        [SerializeField] private GameObject _root;
        [SerializeField] private CanvasGroup _scrimCanvasGroup;
        [SerializeField] private RectTransform _cardTransform;
        [SerializeField] private AnimationCurve _popInCurve = new AnimationCurve(
            new Keyframe(0f, 0.78f, 0f, 3.0f),
            new Keyframe(0.70f, 1.03f, 0f, 0f),
            new Keyframe(1f, 1f, 0f, 0f));
        [SerializeField] private float _popInDuration = 0.24f;

        [Header("Header & Tabs")]
        [SerializeField] private TMP_Text _coinsText;
        [SerializeField] private Button _ballsTabButton;
        [SerializeField] private Image _ballsTabBg;
        [SerializeField] private TMP_Text _ballsTabLabel;
        [SerializeField] private Button _slingsTabButton;
        [SerializeField] private Image _slingsTabBg;
        [SerializeField] private TMP_Text _slingsTabLabel;
        [SerializeField] private Button _closeButton;

        [Header("2x2 Skin Grid Slots (4 items per tab)")]
        [SerializeField] private ShopCardSlot[] _cardSlots;

        [Header("Action Icons")]
        [SerializeField] private Sprite _coinIconSprite;
        [SerializeField] private Sprite _adIconSprite;

        // MASTER.md Dark-Mode High-Contrast Tokens (>= 4.5:1)
        private static readonly Color TabActiveBg = new Color(0.145f, 0.388f, 0.922f, 1f);        // #2563EB
        private static readonly Color TabIdleBg = new Color(0.098f, 0.129f, 0.204f, 1f);          // #192134
        private static readonly Color TabActiveText = Color.white;
        private static readonly Color TabIdleText = new Color(0.580f, 0.639f, 0.722f, 1f);        // #94A3B8

        private static readonly Color EquippedBg = new Color(0.133f, 0.773f, 0.369f, 0.22f);
        private static readonly Color EquippedText = new Color(0.28f, 0.95f, 0.56f, 1f);
        private static readonly Color EquippedGlowColor = new Color(0.133f, 0.773f, 0.369f, 0.92f);
        private static readonly Color IdleGlowColor = new Color(1f, 1f, 1f, 0.08f);

        private static readonly Color EquipBtnBg = new Color(0.145f, 0.388f, 0.922f, 1f);         // #2563EB
        private static readonly Color BuyAffordableBg = new Color(0.133f, 0.773f, 0.369f, 1f);    // #22C55E
        private static readonly Color BuyLockedBg = new Color(0.20f, 0.24f, 0.33f, 1f);
        private static readonly Color WatchAdBg = new Color(0.980f, 0.800f, 0.082f, 1f);          // Gold
        private static readonly Color DarkText = new Color(0.059f, 0.090f, 0.165f, 1f);           // #0F172A
        private static readonly Color MutedText = new Color(0.580f, 0.639f, 0.722f, 1f);          // #94A3B8

        private GameManager _game;
        private CosmeticCategory _tab = CosmeticCategory.Ball;
        private bool _isBound;
        private bool _isPoppingIn;
        private float _popElapsed;

        public void Bind(GameManager game)
        {
            _game = game;
            if (_isBound) return;
            _isBound = true;

            if (_ballsTabButton != null)
            {
                _ballsTabButton.onClick.RemoveAllListeners();
                _ballsTabButton.onClick.AddListener(() => SelectTab(CosmeticCategory.Ball));
            }

            if (_slingsTabButton != null)
            {
                _slingsTabButton.onClick.RemoveAllListeners();
                _slingsTabButton.onClick.AddListener(() => SelectTab(CosmeticCategory.Launcher));
            }

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveAllListeners();
                _closeButton.onClick.AddListener(Hide);
            }
        }

        public void Show()
        {
            GameObject target = _root != null ? _root : gameObject;
            target.SetActive(true);
            transform.SetAsLastSibling();

            _isPoppingIn = true;
            _popElapsed = 0f;
            if (_scrimCanvasGroup != null) _scrimCanvasGroup.alpha = 0f;
            if (_cardTransform != null) _cardTransform.localScale = Vector3.one * 0.78f;

            Refresh();
        }

        public void Hide()
        {
            _isPoppingIn = false;
            GameObject target = _root != null ? _root : gameObject;
            target.SetActive(false);
        }

        public void SelectTab(CosmeticCategory tab)
        {
            if (_tab == tab) return;
            _tab = tab;
            Refresh();
        }

        public void Refresh()
        {
            if (_game == null || _game.Cosmetics == null) return;

            if (_coinsText != null && _game.Wallet != null)
            {
                _coinsText.SetText("{0:0}", _game.Wallet.Coins);
            }

            bool isBalls = _tab == CosmeticCategory.Ball;
            if (_ballsTabBg != null) _ballsTabBg.color = isBalls ? TabActiveBg : TabIdleBg;
            if (_ballsTabLabel != null) _ballsTabLabel.color = isBalls ? TabActiveText : TabIdleText;
            if (_slingsTabBg != null) _slingsTabBg.color = !isBalls ? TabActiveBg : TabIdleBg;
            if (_slingsTabLabel != null) _slingsTabLabel.color = !isBalls ? TabActiveText : TabIdleText;

            if (_cardSlots == null || _cardSlots.Length == 0) return;

            IReadOnlyList<CosmeticDefinition> items = _game.Cosmetics.GetItemsByCategory(_tab);
            for (int i = 0; i < _cardSlots.Length; i++)
            {
                ShopCardSlot slot = _cardSlots[i];
                if (i >= items.Count)
                {
                    if (slot.Root != null) slot.Root.SetActive(false);
                    continue;
                }

                if (slot.Root != null) slot.Root.SetActive(true);
                BindCardSlot(slot, items[i]);
            }
        }

        private void BindCardSlot(ShopCardSlot slot, CosmeticDefinition def)
        {
            CosmeticShopService shop = _game.Cosmetics;
            string id = def.Id;
            bool isEquipped = shop.IsEquipped(id);
            bool isUnlocked = shop.IsUnlocked(id);

            if (slot.NameText != null)
            {
                slot.NameText.text = def.DisplayName.ToUpperInvariant();
            }

            if (slot.PreviewImage != null)
            {
                Sprite preview = null;
                Color tint = Color.white;
                if (_game.CosmeticCatalog != null &&
                    _game.CosmeticCatalog.TryGetSkin(id, out CosmeticSkinSO skinSo))
                {
                    preview = skinSo.PrimarySprite != null ? skinSo.PrimarySprite : skinSo.Icon;
                    tint = skinSo.PrimarySprite != null ? Color.white : skinSo.PrimaryColor;
                }

                slot.PreviewImage.sprite = preview;
                slot.PreviewImage.color = preview != null ? tint : Color.clear;
                slot.PreviewImage.preserveAspect = true;
            }

            if (slot.EquippedGlow != null)
            {
                slot.EquippedGlow.color = isEquipped ? EquippedGlowColor : IdleGlowColor;
            }

            if (slot.SubStatusText != null)
            {
                if (isEquipped) slot.SubStatusText.text = "ACTIVE";
                else if (isUnlocked) slot.SubStatusText.text = "OWNED";
                else if (def.UnlockMethod == UnlockMethod.Coins) slot.SubStatusText.text = "UNLOCK WITH COINS";
                else slot.SubStatusText.text = $"ADS {shop.GetAdProgress(id)}/{def.RequiredAds}";
            }

            if (slot.ActionButton == null) return;
            slot.ActionButton.onClick.RemoveAllListeners();

            if (isEquipped)
            {
                slot.ActionButton.interactable = false;
                if (slot.ActionBackground != null) slot.ActionBackground.color = EquippedBg;
                if (slot.ActionLabel != null)
                {
                    slot.ActionLabel.text = "EQUIPPED";
                    slot.ActionLabel.color = EquippedText;
                }
                SetSlotActionIcon(slot.ActionIcon, null);
            }
            else if (isUnlocked)
            {
                slot.ActionButton.interactable = true;
                if (slot.ActionBackground != null) slot.ActionBackground.color = EquipBtnBg;
                if (slot.ActionLabel != null)
                {
                    slot.ActionLabel.text = "EQUIP";
                    slot.ActionLabel.color = Color.white;
                }
                SetSlotActionIcon(slot.ActionIcon, null);
                slot.ActionButton.onClick.AddListener(() =>
                {
                    _game.TryEquipSkin(id);
                    Refresh();
                });
            }
            else if (def.UnlockMethod == UnlockMethod.Coins)
            {
                bool canAfford = _game.Wallet != null && _game.Wallet.CanAfford(def.CoinCost);
                slot.ActionButton.interactable = canAfford;
                if (slot.ActionBackground != null) slot.ActionBackground.color = canAfford ? BuyAffordableBg : BuyLockedBg;
                if (slot.ActionLabel != null)
                {
                    slot.ActionLabel.text = def.CoinCost.ToString();
                    slot.ActionLabel.color = canAfford ? DarkText : MutedText;
                }
                SetSlotActionIcon(slot.ActionIcon, _coinIconSprite);
                slot.ActionButton.onClick.AddListener(() =>
                {
                    if (_game.TryUnlockSkinWithCoins(id))
                    {
                        _game.TryEquipSkin(id);
                    }
                    Refresh();
                });
            }
            else
            {
                bool ready = _game.Ads != null && _game.Ads.IsRewardedAdReady;
                slot.ActionButton.interactable = ready;
                if (slot.ActionBackground != null) slot.ActionBackground.color = ready ? WatchAdBg : BuyLockedBg;
                if (slot.ActionLabel != null)
                {
                    slot.ActionLabel.text = $"WATCH AD ({shop.GetAdProgress(id)}/{def.RequiredAds})";
                    slot.ActionLabel.color = ready ? DarkText : MutedText;
                }
                SetSlotActionIcon(slot.ActionIcon, _adIconSprite);
                slot.ActionButton.onClick.AddListener(() =>
                {
                    _game.TryWatchAdForSkin(id, (ok, unlocked) =>
                    {
                        if (unlocked)
                        {
                            _game.TryEquipSkin(id);
                        }
                        Refresh();
                    });
                });
            }
        }

        private static void SetSlotActionIcon(Image iconImage, Sprite sprite)
        {
            if (iconImage == null) return;
            bool hasSprite = sprite != null;
            iconImage.gameObject.SetActive(hasSprite);
            if (hasSprite)
            {
                iconImage.sprite = sprite;
                iconImage.preserveAspect = true;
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
                float s = _popInCurve != null ? _popInCurve.Evaluate(t) : Mathf.Lerp(0.78f, 1f, t);
                _cardTransform.localScale = new Vector3(s, s, 1f);
            }

            if (t >= 1f)
            {
                _isPoppingIn = false;
            }
        }
    }
}
