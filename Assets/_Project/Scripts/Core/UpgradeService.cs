using System;
using System.Collections.Generic;

namespace NeonSling.Core
{
    /// <summary>
    /// Immutable specification for a single upgrade track.
    /// </summary>
    public readonly struct UpgradeSpec
    {
        public UpgradeType Type { get; }
        public string DisplayName { get; }
        public int BaseCost { get; }
        public float CostGrowth { get; }
        public int MaxLevel { get; }

        public UpgradeSpec(
            UpgradeType type,
            string displayName,
            int baseCost,
            float costGrowth,
            int maxLevel = 0)
        {
            Type = type;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? type.ToString().ToUpperInvariant() : displayName;
            BaseCost = Math.Max(1, baseCost);
            CostGrowth = Math.Max(1f, costGrowth);
            MaxLevel = Math.Max(0, maxLevel);
        }
    }

    /// <summary>
    /// Pure C# data-driven upgrade evaluator and level state container (Open/Closed Principle).
    /// </summary>
    public sealed class UpgradeService
    {
        private readonly Dictionary<UpgradeType, UpgradeSpec> _specs = new Dictionary<UpgradeType, UpgradeSpec>(4);
        private readonly Dictionary<UpgradeType, int> _levels = new Dictionary<UpgradeType, int>(4);
        private readonly List<UpgradeType> _orderedTypes = new List<UpgradeType>(4);

        public IReadOnlyList<UpgradeType> RegisteredTypes => _orderedTypes;

        public UpgradeService(IEnumerable<UpgradeSpec> specs)
        {
            if (specs == null)
            {
                return;
            }

            foreach (UpgradeSpec spec in specs)
            {
                if (!_specs.ContainsKey(spec.Type))
                {
                    _orderedTypes.Add(spec.Type);
                }

                _specs[spec.Type] = spec;
                if (!_levels.ContainsKey(spec.Type))
                {
                    _levels[spec.Type] = 0;
                }
            }
        }

        public bool IsRegistered(UpgradeType type)
        {
            return _specs.ContainsKey(type);
        }

        public bool TryGetSpec(UpgradeType type, out UpgradeSpec spec)
        {
            return _specs.TryGetValue(type, out spec);
        }

        public int GetLevel(UpgradeType type)
        {
            return _levels.TryGetValue(type, out int level) ? level : 0;
        }

        public void SetLevel(UpgradeType type, int level)
        {
            if (!_specs.TryGetValue(type, out UpgradeSpec spec))
            {
                return;
            }

            int clamped = Math.Max(0, level);
            if (spec.MaxLevel > 0 && clamped > spec.MaxLevel)
            {
                clamped = spec.MaxLevel;
            }

            _levels[type] = clamped;
        }

        public bool IsMaxLevel(UpgradeType type)
        {
            if (!_specs.TryGetValue(type, out UpgradeSpec spec))
            {
                return true;
            }

            return spec.MaxLevel > 0 && GetLevel(type) >= spec.MaxLevel;
        }

        public int GetNextCost(UpgradeType type)
        {
            if (!_specs.TryGetValue(type, out UpgradeSpec spec))
            {
                return 0;
            }

            int currentLevel = GetLevel(type);
            return SlingCalculator.CalculateUpgradeCost(currentLevel, spec.BaseCost, spec.CostGrowth);
        }

        public bool CanUpgrade(UpgradeType type, PlayerWallet wallet)
        {
            if (wallet == null || !_specs.ContainsKey(type) || IsMaxLevel(type))
            {
                return false;
            }

            int cost = GetNextCost(type);
            return wallet.CanAfford(cost);
        }

        public bool TryPurchaseUpgrade(
            UpgradeType type,
            PlayerWallet wallet,
            out int newLevel,
            out int spentCost)
        {
            newLevel = GetLevel(type);
            spentCost = 0;

            if (!CanUpgrade(type, wallet))
            {
                return false;
            }

            int cost = GetNextCost(type);
            if (!wallet.TrySpend(cost))
            {
                return false;
            }

            newLevel = GetLevel(type) + 1;
            _levels[type] = newLevel;
            spentCost = cost;
            return true;
        }
    }
}
