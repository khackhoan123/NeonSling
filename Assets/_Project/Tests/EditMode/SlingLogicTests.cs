using System;
using System.Collections.Generic;
using NeonSling.Core;
using NUnit.Framework;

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
