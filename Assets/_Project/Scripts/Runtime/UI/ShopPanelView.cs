using System.Collections.Generic;
using NeonSling.Core;
using NeonSling.Runtime.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NeonSling.Runtime.UI
{
    /// <summary>
    /// 2-tab cosmetic shop (Balls / Launchers). The row list is data-driven from CosmeticShopService,
    /// so new skin assets appear automatically without touching this view. UI is built lazily in code.
    /// </summary>
    public sealed class ShopPanelView : MonoBehaviour
    {
        [SerializeField] private TMP_FontAsset _font;

        private static readonly Color TabActive = new Color(0.15f, 0.75f, 1f, 1f);
        private static readonly Color TabIdle = new Color(0.16f, 0.2f, 0.34f, 1f);
        private static readonly Color RowColor = new Color(0.1f, 0.14f, 0.28f, 1f);
        private static readonly Color ActionColor = new Color(0.14f, 0.7f, 0.5f, 1f);

        private readonly List<GameObject> _rows = new List<GameObject>(8);

        private GameManager _game;
        private CosmeticCategory _tab = CosmeticCategory.Ball;
        private RectTransform _content;
        private TMP_Text _coinsText;
        private Image _ballTabImage;
        private Image _launcherTabImage;
        private bool _built;

        public void Bind(GameManager game)
        {
            _game = game;
        }

        public void Show()
        {
            EnsureBuilt();
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            Refresh();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void Refresh()
        {
            if (!_built || _game == null || _game.Cosmetics == null) return;

            _coinsText.text = $"COINS: {_game.Wallet.Coins}";
            _ballTabImage.color = _tab == CosmeticCategory.Ball ? TabActive : TabIdle;
            _launcherTabImage.color = _tab == CosmeticCategory.Launcher ? TabActive : TabIdle;

            for (int i = 0; i < _rows.Count; i++)
            {
                Destroy(_rows[i]);
            }
            _rows.Clear();

            IReadOnlyList<CosmeticDefinition> items = _game.Cosmetics.GetItemsByCategory(_tab);
            for (int i = 0; i < items.Count; i++)
            {
                BuildRow(items[i]);
            }
        }

        private void SelectTab(CosmeticCategory tab)
        {
            _tab = tab;
            Refresh();
        }

        private void BuildRow(CosmeticDefinition def)
        {
            CosmeticShopService shop = _game.Cosmetics;
            RectTransform row = NewRect("Row_" + def.Id, _content);
            Image bg = row.gameObject.AddComponent<Image>();
            bg.color = RowColor;
            LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = 130f;
            _rows.Add(row.gameObject);

            string status;
            if (shop.IsEquipped(def.Id)) status = "Equipped";
            else if (shop.IsUnlocked(def.Id)) status = "Owned";
            else if (def.UnlockMethod == UnlockMethod.Coins) status = $"{def.CoinCost} coins";
            else status = $"Watch ads {shop.GetAdProgress(def.Id)}/{def.RequiredAds}";

            Sprite skinIcon = null;
            Color iconTint = Color.white;
            if (_game.CosmeticCatalog != null && _game.CosmeticCatalog.TryGetSkin(def.Id, out NeonSling.Runtime.Config.CosmeticSkinSO skinSo))
            {
                skinIcon = skinSo.Icon != null ? skinSo.Icon : skinSo.PrimarySprite;
                iconTint = skinSo.PrimaryColor;
            }

            float textMinX = 0f;
            if (skinIcon != null)
            {
                RectTransform iconRt = NewRect("Icon", row);
                Image iconImg = iconRt.gameObject.AddComponent<Image>();
                iconImg.sprite = skinIcon;
                iconImg.color = iconTint;
                iconImg.preserveAspect = true;
                iconImg.raycastTarget = false;
                Stretch(iconRt, new Vector2(0.02f, 0.12f), new Vector2(0.18f, 0.88f), Vector2.zero, Vector2.zero);
                textMinX = 0.19f;
            }

            TMP_Text name = NewText(row, "Name", $"{def.DisplayName}\n<size=60%>{status}</size>", 36, TextAlignmentOptions.Left);
            Stretch(name.rectTransform, new Vector2(textMinX, 0f), new Vector2(0.62f, 1f), new Vector2(textMinX > 0f ? 8f : 24f, 0f), Vector2.zero);

            string label;
            bool interactable;
            UnityEngine.Events.UnityAction action;
            string id = def.Id;

            if (shop.IsEquipped(id))
            {
                label = "EQUIPPED"; interactable = false; action = null;
            }
            else if (shop.IsUnlocked(id))
            {
                label = "EQUIP"; interactable = true;
                action = () => { _game.TryEquipSkin(id); Refresh(); };
            }
            else if (def.UnlockMethod == UnlockMethod.Coins)
            {
                label = $"BUY {def.CoinCost}C";
                interactable = _game.Wallet.CanAfford(def.CoinCost);
                action = () => { _game.TryUnlockSkinWithCoins(id); Refresh(); };
            }
            else
            {
                label = "WATCH AD";
                interactable = _game.Ads != null && _game.Ads.IsRewardedAdReady;
                action = () => _game.TryWatchAdForSkin(id, (ok, unlocked) => Refresh());
            }

            Button btn = NewButton(row, "Action", label, ActionColor, interactable);
            Stretch((RectTransform)btn.transform, new Vector2(0.64f, 0.15f), new Vector2(0.98f, 0.85f), Vector2.zero, Vector2.zero);
            if (action != null) btn.onClick.AddListener(action);
        }

        private void EnsureBuilt()
        {
            if (_built) return;
            _built = true;

            TMP_Text title = NewText((RectTransform)transform, "Title", "SHOP", 56, TextAlignmentOptions.Center);
            Stretch(title.rectTransform, new Vector2(0f, 0.92f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);

            _coinsText = NewText((RectTransform)transform, "Coins", "COINS: 0", 34, TextAlignmentOptions.Center);
            _coinsText.color = new Color(1f, 0.85f, 0.2f);
            Stretch(_coinsText.rectTransform, new Vector2(0f, 0.86f), new Vector2(1f, 0.92f), Vector2.zero, Vector2.zero);

            Button ballTab = NewButton((RectTransform)transform, "BallsTab", "BALLS", TabActive, true);
            _ballTabImage = ballTab.GetComponent<Image>();
            Stretch((RectTransform)ballTab.transform, new Vector2(0.05f, 0.78f), new Vector2(0.48f, 0.85f), Vector2.zero, Vector2.zero);
            ballTab.onClick.AddListener(() => SelectTab(CosmeticCategory.Ball));

            Button launcherTab = NewButton((RectTransform)transform, "LaunchersTab", "LAUNCHERS", TabIdle, true);
            _launcherTabImage = launcherTab.GetComponent<Image>();
            Stretch((RectTransform)launcherTab.transform, new Vector2(0.52f, 0.78f), new Vector2(0.95f, 0.85f), Vector2.zero, Vector2.zero);
            launcherTab.onClick.AddListener(() => SelectTab(CosmeticCategory.Launcher));

            _content = NewRect("Content", (RectTransform)transform);
            Stretch(_content, new Vector2(0.05f, 0.12f), new Vector2(0.95f, 0.76f), Vector2.zero, Vector2.zero);
            VerticalLayoutGroup layout = _content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 12f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            Button close = NewButton((RectTransform)transform, "Close", "CLOSE", new Color(0.85f, 0.25f, 0.3f), true);
            Stretch((RectTransform)close.transform, new Vector2(0.25f, 0.02f), new Vector2(0.75f, 0.1f), Vector2.zero, Vector2.zero);
            close.onClick.AddListener(Hide);
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        private TMP_Text NewText(RectTransform parent, string name, string text, float size, TextAlignmentOptions align)
        {
            RectTransform rt = NewRect(name, parent);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (_font != null) tmp.font = _font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = align;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            return tmp;
        }

        private Button NewButton(RectTransform parent, string name, string label, Color color, bool interactable)
        {
            RectTransform rt = NewRect(name, parent);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.interactable = interactable;

            TMP_Text text = NewText(rt, "Label", label, 30, TextAlignmentOptions.Center);
            Stretch(text.rectTransform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return btn;
        }
    }
}
