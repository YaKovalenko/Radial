using System;
using Radial.Radial.Scripts.Infrastructure.GameMachine;
using Radial.Radial.Scripts.Infrastructure.GameMachine.States;
using Zenject;

namespace Radial.Radial.Scripts.Core
{
    public class GameStateRouter : IInitializable, IDisposable
    {
        private readonly AttemptFlow _flow;
        private readonly IGameStateMachine _stateMachine;

        public GameStateRouter(AttemptFlow flow, IGameStateMachine stateMachine)
        {
            _flow = flow;
            _stateMachine = stateMachine;
        }

        public void Initialize()
        {
            _flow.StateChanged += Route;
            Route(_flow.State);
        }

        public void Dispose() => _flow.StateChanged -= Route;

        private void Route(GameState state)
        {
            switch (state)
            {
                case GameState.Ready: _stateMachine.Enter<MainMenuState>(); break;
                case GameState.Playing: _stateMachine.Enter<GameLoopState>(); break;
                case GameState.Won: _stateMachine.Enter<GameWinState>(); break;
                case GameState.Lost: _stateMachine.Enter<GameLoseState>(); break;
            }
        }
    }
}
