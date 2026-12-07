using System;
using System.Collections.Generic;
using NeonSling.Core;
using NeonSling.Runtime.Config;
using NeonSling.Runtime.Gameplay;
using NUnit.Framework;
using UnityEngine;

namespace NeonSling.Tests.EditMode
{
    public class SlingLogicTests
    {
        [Test]
        public void IsPerfectTiming_WithinRange_ReturnsTrue()
        {
            Assert.IsTrue(SlingCalculator.IsPerfectTiming(0.85f));
            Assert.IsTrue(SlingCalculator.IsPerfectTiming(0.90f));
            Assert.IsTrue(SlingCalculator.IsPerfectTiming(0.96f));
        }

        [Test]
        public void IsPerfectTiming_OutsideRange_ReturnsFalse()
        {
            Assert.IsFalse(SlingCalculator.IsPerfectTiming(0.849f));
            Assert.IsFalse(SlingCalculator.IsPerfectTiming(0.961f));
            Assert.IsFalse(SlingCalculator.IsPerfectTiming(0.10f));
        }

        [Test]
        public void CalculateLaunchVelocity_PerfectShot_Applies135MultiplierAt42Degrees()
        {
            LaunchCalculation normal = SlingCalculator.CalculateLaunchVelocity(
                power01: 0.80f,
                powerLevel: 0,
                baseLaunchSpeed: 20f,
                powerPerLevel: 2f,
                minPowerRatio: 0.35f,
                angleDegrees: 42f,
                perfectMin: 0.85f,
                perfectMax: 0.96f,
                perfectMultiplier: 1.35f);

            LaunchCalculation perfect = SlingCalculator.CalculateLaunchVelocity(
                power01: 0.90f,
                powerLevel: 0,
                baseLaunchSpeed: 20f,
                powerPerLevel: 2f,
                minPowerRatio: 0.35f,
                angleDegrees: 42f,
                perfectMin: 0.85f,
                perfectMax: 0.96f,
                perfectMultiplier: 1.35f);

            Assert.IsFalse(normal.IsPerfect);
            Assert.IsTrue(perfect.IsPerfect);

            float expectedSpeed = 20f * (0.35f + 0.65f * 0.90f) * 1.35f;
            Assert.AreEqual(expectedSpeed, perfect.Speed, 0.001f);

            double actualAngle = Math.Atan2(perfect.Velocity.Y, perfect.Velocity.X) * 180.0 / Math.PI;
            Assert.AreEqual(42.0, actualAngle, 0.01);
        }

        [Test]
        public void CalculateBounciness_ClampsAtMaxBounciness()
        {
            float level0 = SlingCalculator.CalculateBounciness(0, 0.56f, 0.05f, 0.90f);
            float level10 = SlingCalculator.CalculateBounciness(10, 0.56f, 0.05f, 0.90f);

            Assert.AreEqual(0.56f, level0, 0.0001f);
            Assert.AreEqual(0.90f, level10, 0.0001f);
        }

        [Test]
        public void CalculateUpgradeCost_ScalesExponentiallyWithLevel()
        {
            int cost0 = SlingCalculator.CalculateUpgradeCost(0, 20, 1.5f);
            int cost1 = SlingCalculator.CalculateUpgradeCost(1, 20, 1.5f);
            int cost2 = SlingCalculator.CalculateUpgradeCost(2, 20, 1.5f);

            Assert.AreEqual(20, cost0);
            Assert.AreEqual(30, cost1);
            Assert.AreEqual(45, cost2);
        }

        [Test]
        public void CalculateRunCoins_AppliesIncomeMultiplier()
        {
            int coinsLevel0 = SlingCalculator.CalculateRunCoins(
                distanceMeters: 100f,
                collectedCoins: 20,
                coinsPerMeter: 0.5f,
                incomeLevel: 0,
                incomePerLevel: 0.25f);

            int coinsLevel2 = SlingCalculator.CalculateRunCoins(
                distanceMeters: 100f,
                collectedCoins: 20,
                coinsPerMeter: 0.5f,
                incomeLevel: 2,
                incomePerLevel: 0.25f);

            Assert.AreEqual(70, coinsLevel0);
            Assert.AreEqual(105, coinsLevel2);
        }

        [Test]
        public void CalculateBoostMultiplier_ScalesWithBoostLevel_AndClampsNegativeInputs()
        {
            Assert.AreEqual(1.00f, SlingCalculator.CalculateBoostMultiplier(0, 0.12f), 0.0001f);
            Assert.AreEqual(1.12f, SlingCalculator.CalculateBoostMultiplier(1, 0.12f), 0.0001f);
            Assert.AreEqual(1.60f, SlingCalculator.CalculateBoostMultiplier(5, 0.12f), 0.0001f);
            Assert.AreEqual(1.00f, SlingCalculator.CalculateBoostMultiplier(-3, 0.12f), 0.0001f);
            Assert.AreEqual(1.00f, SlingCalculator.CalculateBoostMultiplier(4, -0.5f), 0.0001f);
        }

        [Test]
        public void DampGroundBounceVertical_SlowBall_StopsMicroBounceLoop()
        {
            // Fast rolling ball keeps its bounce untouched
            float fast = SlingCalculator.DampGroundBounceVertical(8f, 5f, 2.2f, 2.2f, 0.35f, out bool fastSettle);
            Assert.AreEqual(5f, fast, 0.0001f);
            Assert.IsFalse(fastSettle);

            // Slow ball with strong bounce is damped
            float damped = SlingCalculator.DampGroundBounceVertical(1f, 8f, 2.2f, 2.2f, 0.35f, out bool dampSettle);
            Assert.AreEqual(2.8f, damped, 0.0001f);
            Assert.IsFalse(dampSettle);

            // Tiny bounce is killed and ball settles
            float tiny = SlingCalculator.DampGroundBounceVertical(0.5f, 1.5f, 2.2f, 2.2f, 0.35f, out bool tinySettle);
            Assert.AreEqual(0f, tiny, 0.0001f);
            Assert.IsTrue(tinySettle);

            // Repeated impacts converge to settle in a finite number of bounces
            float vy = 9f;
            int bounces = 0;
            bool settled = false;
            while (!settled && bounces < 20)
            {
                vy = SlingCalculator.DampGroundBounceVertical(0.2f, vy, 2.2f, 2.2f, 0.35f, out settled);
                bounces++;
            }
            Assert.IsTrue(settled);
            Assert.LessOrEqual(bounces, 3);
        }

        [Test]
        public void IsBallBelowStopThreshold_AllowsSmallVerticalJitterWhenSettledOnGround()
        {
            Assert.IsFalse(SlingCalculator.IsBallBelowStopThreshold(0.1f, 0.6f, false, 0.35f));
            Assert.IsTrue(SlingCalculator.IsBallBelowStopThreshold(0.1f, 0.6f, true, 0.35f, 0.75f));
            Assert.IsFalse(SlingCalculator.IsBallBelowStopThreshold(0.5f, 0.1f, true, 0.35f, 0.75f));
            Assert.IsFalse(SlingCalculator.IsBallBelowStopThreshold(0.1f, 3f, true, 0.35f, 0.75f));
            Assert.IsTrue(SlingCalculator.IsBallBelowStopThreshold(0.1f, 0.1f, false, 0.35f));
        }

        [Test]
        public void ShouldEnterGroundSettle_RequiresLowHorizontalAndVerticalSpeed()
        {
            Assert.IsTrue(SlingCalculator.ShouldEnterGroundSettle(1f, 1f, 2.2f, 2.2f));
            Assert.IsFalse(SlingCalculator.ShouldEnterGroundSettle(3f, 1f, 2.2f, 2.2f));
            Assert.IsFalse(SlingCalculator.ShouldEnterGroundSettle(1f, 4f, 2.2f, 2.2f));
        }

        [Test]
        public void SlingBalanceSO_DefaultValues_IncludeBoostPerLevelAndBoostBaseCost()
        {
            var balance = ScriptableObject.CreateInstance<SlingBalanceSO>();
            try
            {
                Assert.AreEqual(0.12f, balance.BoostPerLevel, 0.0001f);
                Assert.AreEqual(25, balance.BoostBaseCost);

                List<UpgradeSpec> specs = balance.BuildUpgradeSpecs();
                Assert.AreEqual(4, specs.Count);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(balance);
            }
        }

        [Test]
        public void UpgradeService_PurchasesAllFourUpgradeTypes_AndScalesCosts()
        {
            var specs = new List<UpgradeSpec>
            {
                new UpgradeSpec(UpgradeType.Power, "POWER", 20, 1.55f),
                new UpgradeSpec(UpgradeType.Bounce, "BOUNCE", 20, 1.55f),
                new UpgradeSpec(UpgradeType.BoostForce, "BOOST", 25, 1.55f),
                new UpgradeSpec(UpgradeType.Income, "INCOME", 25, 1.55f, maxLevel: 2)
            };

            var service = new UpgradeService(specs);
            var wallet = new PlayerWallet(200);

            Assert.IsTrue(service.TryPurchaseUpgrade(UpgradeType.Power, wallet, out int powerLv, out int powerSpent));
            Assert.AreEqual(1, powerLv);
            Assert.AreEqual(20, powerSpent);

            Assert.IsTrue(service.TryPurchaseUpgrade(UpgradeType.Bounce, wallet, out int bounceLv, out int bounceSpent));
            Assert.AreEqual(1, bounceLv);
            Assert.AreEqual(20, bounceSpent);

            Assert.IsTrue(service.TryPurchaseUpgrade(UpgradeType.BoostForce, wallet, out int boostLv, out int boostSpent));
            Assert.AreEqual(1, boostLv);
            Assert.AreEqual(25, boostSpent);
            Assert.AreEqual(SlingCalculator.CalculateUpgradeCost(1, 25, 1.55f), service.GetNextCost(UpgradeType.BoostForce));

            // Income capped at maxLevel = 2
            Assert.IsTrue(service.TryPurchaseUpgrade(UpgradeType.Income, wallet, out int incLv1, out _));
            Assert.AreEqual(1, incLv1);
            Assert.IsTrue(service.TryPurchaseUpgrade(UpgradeType.Income, wallet, out int incLv2, out _));
            Assert.AreEqual(2, incLv2);
            Assert.IsTrue(service.IsMaxLevel(UpgradeType.Income));
            Assert.IsFalse(service.TryPurchaseUpgrade(UpgradeType.Income, wallet, out _, out _));

            // Insufficient funds rejected cleanly
            wallet.SetCoins(5);
            Assert.IsFalse(service.TryPurchaseUpgrade(UpgradeType.BoostForce, wallet, out int unchangedBoost, out int spentZero));
            Assert.AreEqual(1, unchangedBoost);
            Assert.AreEqual(0, spentZero);
            Assert.AreEqual(5, wallet.Coins);
        }

        [Test]
        public void BallController_ApplyBoostAndSpringPad_AmplifiesForcesByBoostMultiplier()
        {
            var go = new GameObject("TestBall");
            try
            {
                go.AddComponent<Rigidbody2D>();
                go.AddComponent<CircleCollider2D>();
                var ball = go.AddComponent<BallController>();

                float boostMult = SlingCalculator.CalculateBoostMultiplier(boostLevel: 5, boostPerLevel: 0.12f); // 1.6f
                ball.ResetToStart(Vector3.zero, bounciness: 0.56f, boostMultiplier: boostMult);
                ball.Launch(new Vector2(10f, 0f), isPerfect: false);

                ball.ApplyBoost(speedAdd: 10f, upwardLift: 5f);
                Assert.AreEqual(26f, ball.CurrentVelocity.x, 0.001f); // 10 + 10 * 1.6
                Assert.AreEqual(8f, ball.CurrentVelocity.y, 0.001f);  // 5 * 1.6

                ball.ApplySpringPad(upwardSpeed: 15f, forwardBoost: 5f);
                Assert.AreEqual(34f, ball.CurrentVelocity.x, 0.001f); // 26 + 5 * 1.6
                Assert.AreEqual(24f, ball.CurrentVelocity.y, 0.001f); // 15 * 1.6
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void PlayerWallet_AddAndSpend_UpdatesBalanceSafely()
        {
            var wallet = new PlayerWallet(50);
            int lastEventValue = -1;
            wallet.OnCoinsChanged += v => lastEventValue = v;

            wallet.AddCoins(25);
            Assert.AreEqual(75, wallet.Coins);
            Assert.AreEqual(75, lastEventValue);

            Assert.IsTrue(wallet.TrySpend(40));
            Assert.AreEqual(35, wallet.Coins);

            Assert.IsFalse(wallet.TrySpend(100));
            Assert.AreEqual(35, wallet.Coins);
        }

        [Test]
        public void ResolveGroundSpawnX_EnforcesAtLeast5Point5MetersBetweenAllGroundObjects()
        {
            var occupied = new List<float> { 25f, 50f, 75f };
            const float minSpacing = 6.0f;

            // SpringPad near 25m marker gets pushed safely past 25m + 6.0m
            float springX = SlingCalculator.ResolveGroundSpawnX(23f, occupied, minSpacing, reserveMarkerMultiples: true, markerInterval: 25f);
            occupied.Add(springX);

            // DummyDefender colliding with springX gets pushed safely forward
            float dummyX = SlingCalculator.ResolveGroundSpawnX(springX + 2.0f, occupied, minSpacing, reserveMarkerMultiples: true, markerInterval: 25f);
            occupied.Add(dummyX);

            // MudZone near upcoming 50m marker gets pushed safely past 50m + 6.0m
            float mudX = SlingCalculator.ResolveGroundSpawnX(47.5f, occupied, minSpacing, reserveMarkerMultiples: true, markerInterval: 25f);
            occupied.Add(mudX);

            for (int i = 0; i < occupied.Count; i++)
            {
                for (int j = i + 1; j < occupied.Count; j++)
                {
                    float gap = Math.Abs(occupied[i] - occupied[j]);
                    Assert.GreaterOrEqual(gap, SlingCalculator.HardMinGroundSpacing,
                        $"Ground objects at {occupied[i]} and {occupied[j]} violated >= 5.5m minimum spacing.");
                }
            }
        }

        [Test]
        public void StateMachine_TransitionsCleanlyAndInvokesLifecycleCallbacks()
        {
            var fsm = new StateMachine();
            var stateA = new StubState();
            var stateB = new StubState();

            fsm.ChangeState(stateA);
            fsm.Tick(0.1f);
            fsm.FixedTick(0.02f);
            Assert.AreEqual(1, stateA.EnterCount);
            Assert.AreEqual(1, stateA.TickCount);
            Assert.AreEqual(1, stateA.FixedTickCount);
            Assert.AreEqual(0, stateA.ExitCount);

            fsm.ChangeState(stateB);
            Assert.AreEqual(1, stateA.ExitCount);
            Assert.AreEqual(1, stateB.EnterCount);
            Assert.AreSame(stateB, fsm.CurrentState);
        }

        private sealed class StubState : IState
        {
            public int EnterCount;
            public int TickCount;
            public int FixedTickCount;
            public int ExitCount;

            public void Enter() => EnterCount++;
            public void Tick(float deltaTime) => TickCount++;
            public void FixedTick(float fixedDeltaTime) => FixedTickCount++;
            public void Exit() => ExitCount++;
        }
    }
}
