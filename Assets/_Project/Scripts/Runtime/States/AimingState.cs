using NeonSling.Core;
using NeonSling.Runtime.Config;
using NeonSling.Runtime.Gameplay;
using UnityEngine;

namespace NeonSling.Runtime.States
{
    public sealed class AimingState : IState
    {
        private readonly GameManager _game;
        private float _phaseTime;

        public AimingState(GameManager game)
        {
            _game = game;
        }

        public void Enter()
        {
            _phaseTime = 0f;
            _game.PrepareRun();
            _game.PowerMeter.SetVisible(true);
            _game.PowerMeter.SetPerfectWindow(_game.Balance.PerfectMin, _game.Balance.PerfectMax);
            _game.PowerMeter.SetPrompt("TAP TO FIRE!");
            _game.UpgradePanel.SetVisible(false);
            if (_game.Hud != null)
            {
                _game.Hud.SetSkinsButtonVisible(true);
            }
        }

        public void Tick(float deltaTime)
        {
            SlingBalanceSO balance = _game.Balance;
            if (balance == null) return;
            _phaseTime += deltaTime * balance.MeterOscillationSpeed;
            float power01 = Mathf.PingPong(_phaseTime, 1f);
            bool isPerfect = SlingCalculator.IsPerfectTiming(power01, balance.PerfectMin, balance.PerfectMax);

            _game.PowerMeter.SetPower(power01, isPerfect);
            if (_game.Launcher != null)
            {
                Vector3 pulledBallPos = _game.Launcher.SetTension(power01, _game.StartPosition, isPerfect);
                if (_game.Ball != null)
                {
                    _game.Ball.SetAimingPosition(pulledBallPos);
                }
            }
            else if (_game.Striker != null)
            {
                _game.Striker.SetWindUp(power01);
            }

            if (_game.Input.WasLaunchPressedThisFrame())
            {
                LaunchCalculation calc = SlingCalculator.CalculateLaunchVelocity(
                    power01,
                    _game.GetUpgradeLevel(UpgradeType.Power),
                    balance.BaseLaunchSpeed,
                    balance.PowerSpeedPerLevel,
                    balance.MinPowerRatio,
                    balance.LaunchAngleDegrees,
                    balance.PerfectMin,
                    balance.PerfectMax,
                    balance.PerfectMultiplier);

                if (_game.Launcher != null)
                {
                    _game.Launcher.PlayLaunch(power01);
                    if (_game.Ball != null)
                    {
                        _game.Ball.SetAimingPosition(_game.StartPosition);
                    }
                }
                else if (_game.Striker != null)
                {
                    _game.Striker.PlayKick();
                }
                _game.Ball.Launch(new Vector2(calc.Velocity.X, calc.Velocity.Y), calc.IsPerfect);
                _game.NotifyRunStarted();
                _game.TransitionToFlying();
            }
        }

        public void FixedTick(float fixedDeltaTime)
        {
        }

        public void Exit()
        {
            _game.PowerMeter.SetVisible(false);
            if (_game.Hud != null)
            {
                _game.Hud.SetSkinsButtonVisible(false);
            }
        }
    }
}
