using System.Collections.Generic;
using NeonSling.Core;
using UnityEngine;

namespace NeonSling.Runtime.Config
{
    [CreateAssetMenu(fileName = "SlingBalanceConfig", menuName = "NeonSling/Balance Config")]
    public sealed class SlingBalanceSO : ScriptableObject
    {
        [Header("Aiming & Launch")]
        [Range(15f, 75f)] public float LaunchAngleDegrees = 42f;
        public float BaseLaunchSpeed = 24f;
        public float PowerSpeedPerLevel = 2.6f;
        [Range(0.1f, 0.8f)] public float MinPowerRatio = 0.38f;
        public float MeterOscillationSpeed = 1.75f;

        [Header("Perfect Timing Window")]
        [Range(0f, 1f)] public float PerfectMin = 0.85f;
        [Range(0f, 1f)] public float PerfectMax = 0.96f;
        public float PerfectMultiplier = 1.35f;

        [Header("Street Soccer Physics & Braking")]
        [Range(2.2f, 4.0f)] public float BallGravityScale = 3.0f;
        public float AirLinearDamping = 0.04f;
        public float GroundedRollingDrag = 2.4f;
        public float BrakeVelocityThreshold = 2.2f;
        public float BrakeDeceleration = 6.5f;
        public float StopVelocityThreshold = 0.35f;
        public float StopConfirmDuration = 0.35f;
        [Tooltip("Max |vy| (m/s) at which a slow-rolling ball stops bouncing and settles on the ground.")]
        public float GroundSettleVerticalThreshold = 2.2f;
        [Range(0f, 1f), Tooltip("Vertical velocity kept after a ground impact while moving slowly horizontally.")]
        public float LowSpeedBounceDamping = 0.35f;
        [Tooltip("Max |vy| allowed while settled on ground for the ball to count as stopped.")]
        public float GroundedStopVerticalTolerance = 0.75f;

        [Header("Hit-Stop & Juice")]
        public float HitStopDuration = 0.07f;
        public float BoostSpeedAdd = 9.5f;
        public float BoostUpwardLift = 5.5f;
        public float SpringPadUpwardSpeed = 14.5f;
        public float SpringPadForwardBoost = 6.5f;

        [Header("Bounce Physics")]
        [Range(0.2f, 0.9f)] public float BaseBounciness = 0.56f;
        public float BouncinessPerLevel = 0.04f;
        [Range(0.5f, 0.92f)] public float MaxBounciness = 0.84f;

        [Header("World Spawning & Tiered Obstacles")]
        [Min(5.5f)] public float MinGroundObstacleSpacing = 6.0f;
        public float MarkerIntervalMeters = 25f;
        public float SpawnAheadDistance = 42f;
        public float DespawnBehindDistance = 24f;
        public float CoinArcSpacingMin = 14f;
        public float CoinArcSpacingMax = 22f;
        public int CoinValue = 10;
        public float BoostRingInterval = 30f;
        public float SpringPadInterval = 24f;
        public float DummyStartDistance = 40f;
        public float DummyInterval = 26f;
        [Range(0.4f, 0.9f)] public float DummyHorizontalMultiplier = 0.70f;
        public float MudStartDistance = 80f;
        public float MudInterval = 34f;
        public float MudLinearDamping = 7.5f;
        public float KeeperStartDistance = 150f;
        public float KeeperInterval = 42f;
        [Range(0.4f, 0.9f)] public float KeeperHorizontalMultiplier = 0.65f;

        [Header("Upgrades & Economy")]
        public float CoinsPerMeter = 0.6f;
        public float IncomePerLevel = 0.25f;
        public float BoostPerLevel = 0.12f;
        public int PowerBaseCost = 20;
        public int BounceBaseCost = 20;
        public int BoostBaseCost = 25;
        public int IncomeBaseCost = 25;
        public float UpgradeCostGrowth = 1.55f;

        [Header("Optional Data-Driven Upgrade Overrides")]
        [SerializeField] private UpgradeDefinitionSO[] _upgradeDefinitions;

        public List<UpgradeSpec> BuildUpgradeSpecs()
        {
            var specs = new List<UpgradeSpec>(4);
            bool hasPower = false;
            bool hasBounce = false;
            bool hasBoost = false;
            bool hasIncome = false;

            int bounceMaxLevel = BouncinessPerLevel > 0.0001f
                ? Mathf.Max(1, Mathf.CeilToInt((MaxBounciness - BaseBounciness) / BouncinessPerLevel))
                : 1;

            if (_upgradeDefinitions != null)
            {
                for (int i = 0; i < _upgradeDefinitions.Length; i++)
                {
                    UpgradeDefinitionSO def = _upgradeDefinitions[i];
                    if (def == null) continue;

                    UpgradeSpec spec = def.ToSpec(UpgradeCostGrowth);
                    if (def.UpgradeType == UpgradeType.Bounce && spec.MaxLevel <= 0)
                    {
                        spec = new UpgradeSpec(spec.Type, spec.DisplayName, spec.BaseCost, spec.CostGrowth, bounceMaxLevel);
                    }

                    specs.Add(spec);
                    switch (def.UpgradeType)
                    {
                        case UpgradeType.Power: hasPower = true; break;
                        case UpgradeType.Bounce: hasBounce = true; break;
                        case UpgradeType.BoostForce: hasBoost = true; break;
                        case UpgradeType.Income: hasIncome = true; break;
                    }
                }
            }

            if (!hasPower) specs.Add(new UpgradeSpec(UpgradeType.Power, "POWER", PowerBaseCost, UpgradeCostGrowth));
            if (!hasBounce) specs.Add(new UpgradeSpec(UpgradeType.Bounce, "BOUNCE", BounceBaseCost, UpgradeCostGrowth, bounceMaxLevel));
            if (!hasBoost) specs.Add(new UpgradeSpec(UpgradeType.BoostForce, "BOOST", BoostBaseCost, UpgradeCostGrowth));
            if (!hasIncome) specs.Add(new UpgradeSpec(UpgradeType.Income, "INCOME", IncomeBaseCost, UpgradeCostGrowth));

            return specs;
        }
    }
}
