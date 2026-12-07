using UnityEngine;

namespace NeonSling.Runtime.Gameplay
{
    public struct PlayerSaveData
    {
        public int Coins;
        public float BestDistance;
        public int PowerLevel;
        public int BounceLevel;
        public int IncomeLevel;
        public int BoostLevel;
        public int TotalRuns;
    }

    /// <summary>
    /// Persists player progression and stats locally via PlayerPrefs.
    /// </summary>
    public sealed class SaveDataService
    {
        private const string CoinsKey = "NeonSling_Coins";
        private const string BestDistanceKey = "NeonSling_BestDistance";
        private const string PowerLevelKey = "NeonSling_PowerLevel";
        private const string BounceLevelKey = "NeonSling_BounceLevel";
        private const string IncomeLevelKey = "NeonSling_IncomeLevel";
        private const string BoostLevelKey = "NeonSling_BoostLevel";
        private const string TotalRunsKey = "NeonSling_TotalRuns";

        public PlayerSaveData Load()
        {
            return new PlayerSaveData
            {
                Coins = PlayerPrefs.GetInt(CoinsKey, 0),
                BestDistance = PlayerPrefs.GetFloat(BestDistanceKey, 0f),
                PowerLevel = PlayerPrefs.GetInt(PowerLevelKey, 0),
                BounceLevel = PlayerPrefs.GetInt(BounceLevelKey, 0),
                IncomeLevel = PlayerPrefs.GetInt(IncomeLevelKey, 0),
                BoostLevel = PlayerPrefs.GetInt(BoostLevelKey, 0),
                TotalRuns = PlayerPrefs.GetInt(TotalRunsKey, 0)
            };
        }

        public void Save(PlayerSaveData data)
        {
            PlayerPrefs.SetInt(CoinsKey, data.Coins);
            PlayerPrefs.SetFloat(BestDistanceKey, data.BestDistance);
            PlayerPrefs.SetInt(PowerLevelKey, data.PowerLevel);
            PlayerPrefs.SetInt(BounceLevelKey, data.BounceLevel);
            PlayerPrefs.SetInt(IncomeLevelKey, data.IncomeLevel);
            PlayerPrefs.SetInt(BoostLevelKey, data.BoostLevel);
            PlayerPrefs.SetInt(TotalRunsKey, data.TotalRuns);
            PlayerPrefs.Save();
        }
    }
}
