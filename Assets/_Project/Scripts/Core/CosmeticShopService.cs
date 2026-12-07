using System;
using System.Collections.Generic;

namespace NeonSling.Core
{
    public enum CosmeticCategory
    {
        Ball = 0,
        Launcher = 1
    }

    public enum UnlockMethod
    {
        Default = 0,
        Coins = 1,
        RewardedAd = 2
    }

    public sealed class CosmeticDefinition
    {
        public string Id { get; }
        public string DisplayName { get; }
        public CosmeticCategory Category { get; }
        public UnlockMethod UnlockMethod { get; }
        public int CoinCost { get; }
        public int RequiredAds { get; }

        public CosmeticDefinition(
            string id,
            string displayName,
            CosmeticCategory category,
            UnlockMethod unlockMethod,
            int coinCost = 0,
            int requiredAds = 0)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Cosmetic skin ID must not be null or empty.", nameof(id));
            }

            Id = id.Trim();
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? Id : displayName.Trim();
            Category = category;
            UnlockMethod = unlockMethod;
            CoinCost = unlockMethod == UnlockMethod.Coins ? Math.Max(0, coinCost) : 0;
            RequiredAds = unlockMethod == UnlockMethod.RewardedAd ? Math.Max(1, requiredAds) : 0;
        }
    }

    public readonly struct CosmeticAdProgress
    {
        public string SkinId { get; }
        public int WatchedAds { get; }

        public CosmeticAdProgress(string skinId, int watchedAds)
        {
            SkinId = skinId ?? string.Empty;
            WatchedAds = Math.Max(0, watchedAds);
        }
    }

    /// <summary>
    /// Pure C# 2-tab cosmetic shop service managing Ball & Launcher skins,
    /// coin purchases, cumulative rewarded-ad unlocks, and active equipment per category.
    /// </summary>
    public sealed class CosmeticShopService
    {
        private static readonly IReadOnlyList<CosmeticDefinition> EmptyList = new CosmeticDefinition[0];

        private readonly Dictionary<string, CosmeticDefinition> _definitionsById =
            new Dictionary<string, CosmeticDefinition>(StringComparer.Ordinal);
        private readonly Dictionary<CosmeticCategory, List<CosmeticDefinition>> _itemsByCategory =
            new Dictionary<CosmeticCategory, List<CosmeticDefinition>>(2);
        private readonly HashSet<string> _unlockedIds =
            new HashSet<string>(StringComparer.Ordinal);
        private readonly Dictionary<string, int> _adProgressById =
            new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<CosmeticCategory, string> _equippedByCategory =
            new Dictionary<CosmeticCategory, string>(2);

        public event Action<CosmeticDefinition> OnSkinUnlocked;
        public event Action<CosmeticCategory, string> OnSkinEquipped;

        public string EquippedBallSkinId => GetEquippedSkinId(CosmeticCategory.Ball);
        public string EquippedLauncherSkinId => GetEquippedSkinId(CosmeticCategory.Launcher);

        public CosmeticShopService(
            IEnumerable<CosmeticDefinition> catalog,
            IEnumerable<string> savedUnlockedIds = null,
            IEnumerable<CosmeticAdProgress> savedAdProgress = null,
            string equippedBallSkinId = null,
            string equippedLauncherSkinId = null)
        {
            _itemsByCategory[CosmeticCategory.Ball] = new List<CosmeticDefinition>();
            _itemsByCategory[CosmeticCategory.Launcher] = new List<CosmeticDefinition>();

            if (catalog != null)
            {
                foreach (CosmeticDefinition item in catalog)
                {
                    if (item == null || _definitionsById.ContainsKey(item.Id))
                    {
                        continue;
                    }

                    _definitionsById[item.Id] = item;
                    if (!_itemsByCategory.TryGetValue(item.Category, out List<CosmeticDefinition> bucket))
                    {
                        bucket = new List<CosmeticDefinition>();
                        _itemsByCategory[item.Category] = bucket;
                    }
                    bucket.Add(item);

                    if (item.UnlockMethod == UnlockMethod.Default)
                    {
                        _unlockedIds.Add(item.Id);
                    }
                }
            }

            if (savedUnlockedIds != null)
            {
                foreach (string unlockedId in savedUnlockedIds)
                {
                    if (!string.IsNullOrWhiteSpace(unlockedId) && _definitionsById.ContainsKey(unlockedId.Trim()))
                    {
                        _unlockedIds.Add(unlockedId.Trim());
                    }
                }
            }

            if (savedAdProgress != null)
            {
                foreach (CosmeticAdProgress entry in savedAdProgress)
                {
                    if (string.IsNullOrWhiteSpace(entry.SkinId))
                    {
                        continue;
                    }

                    string normalizedId = entry.SkinId.Trim();
                    if (!_definitionsById.TryGetValue(normalizedId, out CosmeticDefinition def) ||
                        def.UnlockMethod != UnlockMethod.RewardedAd)
                    {
                        continue;
                    }

                    int clamped = Math.Max(0, Math.Min(entry.WatchedAds, def.RequiredAds));
                    _adProgressById[normalizedId] = clamped;
                    if (clamped >= def.RequiredAds)
                    {
                        _unlockedIds.Add(normalizedId);
                    }
                }
            }

            InitializeEquippedForCategory(CosmeticCategory.Ball, equippedBallSkinId);
            InitializeEquippedForCategory(CosmeticCategory.Launcher, equippedLauncherSkinId);
        }

        public IReadOnlyList<CosmeticDefinition> GetItemsByCategory(CosmeticCategory category)
        {
            return _itemsByCategory.TryGetValue(category, out List<CosmeticDefinition> items)
                ? items
                : EmptyList;
        }

        public bool TryGetDefinition(string skinId, out CosmeticDefinition definition)
        {
            if (string.IsNullOrWhiteSpace(skinId))
            {
                definition = null;
                return false;
            }

            return _definitionsById.TryGetValue(skinId.Trim(), out definition);
        }

        public bool IsUnlocked(string skinId)
        {
            if (string.IsNullOrWhiteSpace(skinId))
            {
                return false;
            }

            return _unlockedIds.Contains(skinId.Trim());
        }

        public int GetAdProgress(string skinId)
        {
            if (!TryGetDefinition(skinId, out CosmeticDefinition def) ||
                def.UnlockMethod != UnlockMethod.RewardedAd)
            {
                return 0;
            }

            if (_unlockedIds.Contains(def.Id))
            {
                return def.RequiredAds;
            }

            return _adProgressById.TryGetValue(def.Id, out int watched) ? watched : 0;
        }

        public string GetEquippedSkinId(CosmeticCategory category)
        {
            return _equippedByCategory.TryGetValue(category, out string id) ? id : string.Empty;
        }

        public bool IsEquipped(string skinId)
        {
            if (!TryGetDefinition(skinId, out CosmeticDefinition def))
            {
                return false;
            }

            return string.Equals(GetEquippedSkinId(def.Category), def.Id, StringComparison.Ordinal);
        }

        public bool CanUnlockWithCoins(string skinId, PlayerWallet wallet)
        {
            if (wallet == null || !TryGetDefinition(skinId, out CosmeticDefinition def))
            {
                return false;
            }

            if (_unlockedIds.Contains(def.Id) || def.UnlockMethod != UnlockMethod.Coins)
            {
                return false;
            }

            return wallet.CanAfford(def.CoinCost);
        }

        public bool TryUnlockWithCoins(string skinId, PlayerWallet wallet)
        {
            if (!CanUnlockWithCoins(skinId, wallet))
            {
                return false;
            }

            CosmeticDefinition def = _definitionsById[skinId.Trim()];
            if (!wallet.TrySpend(def.CoinCost))
            {
                return false;
            }

            _unlockedIds.Add(def.Id);
            OnSkinUnlocked?.Invoke(def);
            return true;
        }

        public bool CanWatchAdForSkin(string skinId)
        {
            if (!TryGetDefinition(skinId, out CosmeticDefinition def))
            {
                return false;
            }

            return def.UnlockMethod == UnlockMethod.RewardedAd && !_unlockedIds.Contains(def.Id);
        }

        public bool RecordRewardedAdWatch(
            string skinId,
            out bool unlockedNow,
            out int currentProgress,
            out int requiredAds)
        {
            unlockedNow = false;
            currentProgress = 0;
            requiredAds = 0;

            if (!TryGetDefinition(skinId, out CosmeticDefinition def) ||
                def.UnlockMethod != UnlockMethod.RewardedAd)
            {
                return false;
            }

            requiredAds = def.RequiredAds;
            if (_unlockedIds.Contains(def.Id))
            {
                currentProgress = requiredAds;
                return false;
            }

            int previous = _adProgressById.TryGetValue(def.Id, out int watched) ? watched : 0;
            currentProgress = Math.Min(requiredAds, previous + 1);
            _adProgressById[def.Id] = currentProgress;

            if (currentProgress >= requiredAds)
            {
                _unlockedIds.Add(def.Id);
                unlockedNow = true;
                OnSkinUnlocked?.Invoke(def);
            }

            return true;
        }

        public bool TryEquip(string skinId)
        {
            if (!TryGetDefinition(skinId, out CosmeticDefinition def))
            {
                return false;
            }

            if (!_unlockedIds.Contains(def.Id))
            {
                return false;
            }

            _equippedByCategory[def.Category] = def.Id;
            OnSkinEquipped?.Invoke(def.Category, def.Id);
            return true;
        }

        public List<string> ExportUnlockedSkinIds()
        {
            var result = new List<string>(_unlockedIds.Count);
            foreach (string id in _unlockedIds)
            {
                result.Add(id);
            }
            result.Sort(StringComparer.Ordinal);
            return result;
        }

        public List<CosmeticAdProgress> ExportAdProgress()
        {
            var result = new List<CosmeticAdProgress>(_adProgressById.Count);
            foreach (KeyValuePair<string, int> pair in _adProgressById)
            {
                if (pair.Value > 0)
                {
                    result.Add(new CosmeticAdProgress(pair.Key, pair.Value));
                }
            }
            result.Sort((a, b) => string.CompareOrdinal(a.SkinId, b.SkinId));
            return result;
        }

        private void InitializeEquippedForCategory(CosmeticCategory category, string requestedSkinId)
        {
            if (!string.IsNullOrWhiteSpace(requestedSkinId))
            {
                string trimmed = requestedSkinId.Trim();
                if (_definitionsById.TryGetValue(trimmed, out CosmeticDefinition def) &&
                    def.Category == category &&
                    _unlockedIds.Contains(trimmed))
                {
                    _equippedByCategory[category] = trimmed;
                    return;
                }
            }

            if (_itemsByCategory.TryGetValue(category, out List<CosmeticDefinition> items))
            {
                for (int i = 0; i < items.Count; i++)
                {
                    if (_unlockedIds.Contains(items[i].Id))
                    {
                        _equippedByCategory[category] = items[i].Id;
                        return;
                    }
                }
            }

            _equippedByCategory[category] = string.Empty;
        }
    }
}
