using Radial.Radial.Scripts.Utils;

namespace Radial.Radial.Scripts.Infrastructure.GameMachine
{
    public class GameStateMachine : IGameStateMachine
    {
        private const string ServiceName = "[Game State Machine]:";

        private readonly IStateFactory _stateFactory;
        private IExitableState _activeState;

        public GameStateMachine(IStateFactory stateFactory) => _stateFactory = stateFactory;

        public void Enter<TState>() where TState : class, IState
        {
            var state = GetState<TState>();
            if (Activate(state)) state.Enter();
        }

        public void Enter<TState, TPayload>(TPayload payload) where TState : class, IPayloadedState<TPayload>
        {
            var state = GetState<TState>();
            if (Activate(state)) state.Enter(payload);
        }

        public TState GetState<TState>() where TState : class, IExitableState => _stateFactory.GetState<TState>();

        public bool IsActive<TState>() where TState : class, IExitableState => _activeState is TState;

        private bool Activate(IExitableState state)
        {
            if (state == _activeState)
            {
                DebugLogger.DebugWarning($"{ServiceName} Try to enter active state {state.GetType().Name}");
                return false;
            }
            _activeState?.Exit();
            _activeState = state;
            DebugLogger.DebugLog($"{ServiceName} Enter {state.GetType().Name}");
            return true;
        }
    }
}
