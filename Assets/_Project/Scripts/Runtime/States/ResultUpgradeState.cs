using NeonSling.Core;
using NeonSling.Runtime.Feedback;
using NeonSling.Runtime.Gameplay;

namespace NeonSling.Runtime.States
{
    public sealed class ResultUpgradeState : IState
    {
        private readonly GameManager _game;

        public ResultUpgradeState(GameManager game)
        {
            _game = game;
        }

        public void Enter()
        {
            _game.CompleteRunAndSave(out int earnedCoins, out bool isNewBest);
            GameEvents.RaiseRunFinished(_game.CurrentDistance, isNewBest);

            _game.UpgradePanel.SetVisible(true);
            _game.UpgradePanel.RefreshSummary(
                _game.CurrentDistance,
                _game.SaveData.BestDistance,
                earnedCoins,
                isNewBest);
            _game.RefreshUpgradeUI();
        }

        public void Tick(float deltaTime)
        {
        }

        public void FixedTick(float fixedDeltaTime)
        {
        }

        public void Exit()
        {
            _game.UpgradePanel.SetVisible(false);
        }
    }
}
