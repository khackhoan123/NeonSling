using NeonSling.Core;
using NeonSling.Runtime.Config;
using NeonSling.Runtime.Gameplay;
using UnityEngine;

namespace NeonSling.Runtime.States
{
    public sealed class FlyingState : IState
    {
        private readonly GameManager _game;
        private float _lowVelocityTimer;
        private float _elapsedFlightTime;

        public FlyingState(GameManager game)
        {
            _game = game;
        }

        public void Enter()
        {
            _lowVelocityTimer = 0f;
            _elapsedFlightTime = 0f;
        }

        public void Tick(float deltaTime)
        {
            _elapsedFlightTime += deltaTime;

            float ballX = _game.Ball.transform.position.x;
            float distance = Mathf.Max(0f, ballX - _game.StartPosition.x);
            _game.UpdateRunDistance(distance);

            _game.Ground.UpdateGround(ballX);
            _game.Spawner.UpdateSpawning(ballX);

            if (_elapsedFlightTime < 0.25f)
            {
                return;
            }

            SlingBalanceSO balance = _game.Balance;
            if (_game.Ball.CurrentSpeed < balance.StopVelocityThreshold)
            {
                _lowVelocityTimer += deltaTime;
                if (_lowVelocityTimer >= balance.StopConfirmDuration)
                {
                    _game.Ball.StopBall();
                    _game.TransitionToResult();
                }
            }
            else
            {
                _lowVelocityTimer = 0f;
            }
        }

        public void FixedTick(float fixedDeltaTime)
        {
        }

        public void Exit()
        {
        }
    }
}
