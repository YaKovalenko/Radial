using Radial.Radial.Scripts.Infrastructure.GameMachine;
using Zenject;

namespace Radial.Radial.Scripts.UI
{
    public class StateScreenBase<TState> : ScreenBase where TState : class, IState
    {
        private TState _state;

        protected IGameStateMachine GameStateMachine { get; private set; }

        [Inject]
        public void ConstructState(IGameStateMachine gameStateMachine)
        {
            GameStateMachine = gameStateMachine;
            _state = gameStateMachine.GetState<TState>();
            _state.Entered += HandleStateEnter;
            _state.Exited += HandleStateExit;
            HideInstantly();
            if (gameStateMachine.IsActive<TState>()) HandleStateEnter();
        }

        protected virtual void OnStateEnter()
        {
        }

        protected virtual void OnStateExit()
        {
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _state.Entered -= HandleStateEnter;
            _state.Exited -= HandleStateExit;
        }

        private void HandleStateEnter()
        {
            Show();
            OnStateEnter();
        }

        private void HandleStateExit()
        {
            Hide();
            Trash.Dispose();
            OnStateExit();
        }
    }
}
