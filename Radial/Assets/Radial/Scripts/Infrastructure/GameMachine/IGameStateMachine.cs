namespace Radial.Radial.Scripts.Infrastructure.GameMachine
{
    public interface IGameStateMachine
    {
        void Enter<TState>() where TState : class, IState;
        void Enter<TState, TPayload>(TPayload payload) where TState : class, IPayloadedState<TPayload>;
        TState GetState<TState>() where TState : class, IExitableState;
        bool IsActive<TState>() where TState : class, IExitableState;
    }
}
