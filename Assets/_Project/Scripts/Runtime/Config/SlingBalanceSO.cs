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
        public int PowerBaseCost = 20;
        public int BounceBaseCost = 20;
        public int IncomeBaseCost = 25;
        public float UpgradeCostGrowth = 1.55f;
    }
}
