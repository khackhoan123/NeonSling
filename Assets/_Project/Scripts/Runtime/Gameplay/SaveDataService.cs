using System;
using System.Collections.Generic;
using NeonSling.Core;
using NeonSling.Runtime.Config;
using UnityEngine;

namespace NeonSling.Runtime.Gameplay
{
    [Serializable]
    public struct SkinAdProgressEntry
    {
        public string SkinId;
        public int WatchedAds;

        public SkinAdProgressEntry(string skinId, int watchedAds)
        {
            SkinId = skinId;
            WatchedAds = watchedAds;
        }
    }

    public struct PlayerSaveData
    {
        public int Coins;
        public float BestDistance;
        public int PowerLevel;
        public int BounceLevel;
        public int IncomeLevel;
        public int BoostLevel;
        public int TotalRuns;
        public List<string> UnlockedSkinIds;
        public List<SkinAdProgressEntry> SkinAdProgress;
        public string EquippedBallSkinId;
        public string EquippedLauncherSkinId;

        public int GetUpgradeLevel(UpgradeType type)
        {
            switch (type)
            {
                case UpgradeType.Power:
                    return PowerLevel;
                case UpgradeType.Bounce:
                    return BounceLevel;
                case UpgradeType.BoostForce:
                    return BoostLevel;
                case UpgradeType.Income:
                    return IncomeLevel;
                default:
                    return 0;
            }
        }

        public void SetUpgradeLevel(UpgradeType type, int level)
        {
            int safeLevel = Mathf.Max(0, level);
            switch (type)
            {
                case UpgradeType.Power:
                    PowerLevel = safeLevel;
                    break;
                case UpgradeType.Bounce:
                    BounceLevel = safeLevel;
                    break;
                case UpgradeType.BoostForce:
                    BoostLevel = safeLevel;
                    break;
                case UpgradeType.Income:
                    IncomeLevel = safeLevel;
                    break;
            }
        }
    }

    /// <summary>
    /// Persists player progression, 4-stat upgrades, and 2-tab cosmetic ownership locally via PlayerPrefs.
    /// Maintains full backward compatibility with legacy Phase 1 save keys.
    /// </summary>
    public sealed class SaveDataService
    {
        [Serializable]
        private sealed class CosmeticSavePayload
        {
            public List<string> UnlockedSkinIds = new List<string>();
            public List<SkinAdProgressEntry> SkinAdProgress = new List<SkinAdProgressEntry>();
        }

        private readonly string _coinsKey;
        private readonly string _bestDistanceKey;
        private readonly string _powerLevelKey;
        private readonly string _bounceLevelKey;
        private readonly string _incomeLevelKey;
        private readonly string _boostLevelKey;
        private readonly string _totalRunsKey;
        private readonly string _equippedBallSkinKey;
        private readonly string _equippedLauncherSkinKey;
        private readonly string _cosmeticsPayloadKey;

        public SaveDataService(string keyPrefix = "NeonSling_")
        {
            string prefix = string.IsNullOrEmpty(keyPrefix) ? "NeonSling_" : keyPrefix;
            _coinsKey = prefix + "Coins";
            _bestDistanceKey = prefix + "BestDistance";
            _powerLevelKey = prefix + "PowerLevel";
            _bounceLevelKey = prefix + "BounceLevel";
            _incomeLevelKey = prefix + "IncomeLevel";
            _boostLevelKey = prefix + "BoostLevel";
            _totalRunsKey = prefix + "TotalRuns";
            _equippedBallSkinKey = prefix + "EquippedBallSkinId";
            _equippedLauncherSkinKey = prefix + "EquippedLauncherSkinId";
            _cosmeticsPayloadKey = prefix + "CosmeticsPayload";
        }

        public PlayerSaveData Load()
        {
            string equippedBall = PlayerPrefs.GetString(_equippedBallSkinKey, string.Empty);
            if (string.IsNullOrWhiteSpace(equippedBall))
            {
                equippedBall = CosmeticCatalogSO.DefaultBallSkinId;
            }
            else
            {
                equippedBall = equippedBall.Trim();
            }

            string equippedLauncher = PlayerPrefs.GetString(_equippedLauncherSkinKey, string.Empty);
            if (string.IsNullOrWhiteSpace(equippedLauncher))
            {
                equippedLauncher = CosmeticCatalogSO.DefaultLauncherSkinId;
            }
            else
            {
                equippedLauncher = equippedLauncher.Trim();
            }

            var unlockedSkins = new List<string>();
            var adProgress = new List<SkinAdProgressEntry>();

            string rawJson = PlayerPrefs.GetString(_cosmeticsPayloadKey, string.Empty);
            if (!string.IsNullOrWhiteSpace(rawJson))
            {
                try
                {
                    CosmeticSavePayload payload = JsonUtility.FromJson<CosmeticSavePayload>(rawJson);
                    if (payload != null)
                    {
                        if (payload.UnlockedSkinIds != null)
                        {
                            for (int i = 0; i < payload.UnlockedSkinIds.Count; i++)
                            {
                                AddUniqueSkinId(unlockedSkins, payload.UnlockedSkinIds[i]);
                            }
                        }

                        if (payload.SkinAdProgress != null)
                        {
                            for (int i = 0; i < payload.SkinAdProgress.Count; i++)
                            {
                                SkinAdProgressEntry entry = payload.SkinAdProgress[i];
                                if (!string.IsNullOrWhiteSpace(entry.SkinId) && entry.WatchedAds > 0)
                                {
                                    adProgress.Add(new SkinAdProgressEntry(entry.SkinId.Trim(), entry.WatchedAds));
                                }
                            }
                        }
                    }
                }
                catch (Exception)
                {
                    // Legacy or malformed cosmetic JSON falls back safely to defaults without wiping progression.
                }
            }

            AddUniqueSkinId(unlockedSkins, CosmeticCatalogSO.DefaultBallSkinId);
            AddUniqueSkinId(unlockedSkins, CosmeticCatalogSO.DefaultLauncherSkinId);
            AddUniqueSkinId(unlockedSkins, equippedBall);
            AddUniqueSkinId(unlockedSkins, equippedLauncher);

            return new PlayerSaveData
            {
                Coins = Mathf.Max(0, PlayerPrefs.GetInt(_coinsKey, 0)),
                BestDistance = Mathf.Max(0f, PlayerPrefs.GetFloat(_bestDistanceKey, 0f)),
                PowerLevel = Mathf.Max(0, PlayerPrefs.GetInt(_powerLevelKey, 0)),
                BounceLevel = Mathf.Max(0, PlayerPrefs.GetInt(_bounceLevelKey, 0)),
                IncomeLevel = Mathf.Max(0, PlayerPrefs.GetInt(_incomeLevelKey, 0)),
                BoostLevel = Mathf.Max(0, PlayerPrefs.GetInt(_boostLevelKey, 0)),
                TotalRuns = Mathf.Max(0, PlayerPrefs.GetInt(_totalRunsKey, 0)),
                UnlockedSkinIds = unlockedSkins,
                SkinAdProgress = adProgress,
                EquippedBallSkinId = equippedBall,
                EquippedLauncherSkinId = equippedLauncher
            };
        }

        public void Save(PlayerSaveData data)
        {
            PlayerPrefs.SetInt(_coinsKey, Mathf.Max(0, data.Coins));
            PlayerPrefs.SetFloat(_bestDistanceKey, Mathf.Max(0f, data.BestDistance));
            PlayerPrefs.SetInt(_powerLevelKey, Mathf.Max(0, data.PowerLevel));
            PlayerPrefs.SetInt(_bounceLevelKey, Mathf.Max(0, data.BounceLevel));
            PlayerPrefs.SetInt(_incomeLevelKey, Mathf.Max(0, data.IncomeLevel));
            PlayerPrefs.SetInt(_boostLevelKey, Mathf.Max(0, data.BoostLevel));
            PlayerPrefs.SetInt(_totalRunsKey, Mathf.Max(0, data.TotalRuns));

            string ballSkin = string.IsNullOrWhiteSpace(data.EquippedBallSkinId)
                ? CosmeticCatalogSO.DefaultBallSkinId
                : data.EquippedBallSkinId.Trim();
            string launcherSkin = string.IsNullOrWhiteSpace(data.EquippedLauncherSkinId)
                ? CosmeticCatalogSO.DefaultLauncherSkinId
                : data.EquippedLauncherSkinId.Trim();

            PlayerPrefs.SetString(_equippedBallSkinKey, ballSkin);
            PlayerPrefs.SetString(_equippedLauncherSkinKey, launcherSkin);

            var payload = new CosmeticSavePayload();
            if (data.UnlockedSkinIds != null)
            {
                for (int i = 0; i < data.UnlockedSkinIds.Count; i++)
                {
                    AddUniqueSkinId(payload.UnlockedSkinIds, data.UnlockedSkinIds[i]);
                }
            }
            AddUniqueSkinId(payload.UnlockedSkinIds, CosmeticCatalogSO.DefaultBallSkinId);
            AddUniqueSkinId(payload.UnlockedSkinIds, CosmeticCatalogSO.DefaultLauncherSkinId);
            AddUniqueSkinId(payload.UnlockedSkinIds, ballSkin);
            AddUniqueSkinId(payload.UnlockedSkinIds, launcherSkin);

            if (data.SkinAdProgress != null)
            {
                for (int i = 0; i < data.SkinAdProgress.Count; i++)
                {
                    SkinAdProgressEntry entry = data.SkinAdProgress[i];
                    if (!string.IsNullOrWhiteSpace(entry.SkinId) && entry.WatchedAds > 0)
                    {
                        payload.SkinAdProgress.Add(new SkinAdProgressEntry(entry.SkinId.Trim(), entry.WatchedAds));
                    }
                }
            }

            PlayerPrefs.SetString(_cosmeticsPayloadKey, JsonUtility.ToJson(payload));
            PlayerPrefs.Save();
        }

        public void DeleteAllKeys()
        {
            PlayerPrefs.DeleteKey(_coinsKey);
            PlayerPrefs.DeleteKey(_bestDistanceKey);
            PlayerPrefs.DeleteKey(_powerLevelKey);
            PlayerPrefs.DeleteKey(_bounceLevelKey);
            PlayerPrefs.DeleteKey(_incomeLevelKey);
            PlayerPrefs.DeleteKey(_boostLevelKey);
            PlayerPrefs.DeleteKey(_totalRunsKey);
            PlayerPrefs.DeleteKey(_equippedBallSkinKey);
            PlayerPrefs.DeleteKey(_equippedLauncherSkinKey);
            PlayerPrefs.DeleteKey(_cosmeticsPayloadKey);
        }

        private static void AddUniqueSkinId(List<string> list, string rawId)
        {
            if (string.IsNullOrWhiteSpace(rawId))
            {
                return;
            }

            string id = rawId.Trim();
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i], id, StringComparison.Ordinal))
                {
                    return;
                }
            }

            list.Add(id);
        }
    }
}
