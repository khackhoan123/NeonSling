namespace NeonSling.Core
{
    /// <summary>
    /// Contract for finite state machine states.
    /// </summary>
    public interface IState
    {
        void Enter();
        void Tick(float deltaTime);
        void FixedTick(float fixedDeltaTime);
        void Exit();
    }
}
