using System;
using Radial.Radial.Scripts.Input;
using Radial.Radial.Scripts.Levels;
using Radial.Radial.Scripts.Vortex;
using UnityEngine;
using Radial.Radial.Scripts.Infrastructure.Services.Updater;

namespace Radial.Radial.Scripts.Core
{
    public class GameLoop : IUpdatable, ILateUpdatable
    {
        private readonly AttemptFlow _flow;
        private readonly PlayFrame _frame;
        private readonly Level _level;
        private readonly IPointerInput _input;
        private readonly VortexController _vortex;
        private readonly AttemptState _attempt;

        public GameLoop(AttemptFlow flow, PlayFrame frame, Level level, IPointerInput input, VortexController vortex, AttemptState attempt)
        {
            _flow = flow;
            _frame = frame;
            _level = level;
            _input = input;
            _vortex = vortex;
            _attempt = attempt;
        }

        public GameState State => _flow.State;
        public AttemptState Attempt => _attempt;
        public int StateChangedListenerCount => _flow.ListenerCount;

        public event Action<GameState> StateChanged
        {
            add => _flow.StateChanged += value;
            remove => _flow.StateChanged -= value;
        }

        public void Initialize()
        {
            _level.Build();
            _flow.Prepare();
        }

        public void StartAttempt() => _flow.Start();

        public void Retry() => _flow.Prepare();

        public void OnUpdate()
        {
            _input.Poll();
            var sample = _input.Current;
            if (State == GameState.Ready && sample.Phase == PointerPhase.Began) _flow.Start();
            if (State == GameState.Playing) _vortex.HandleInput(sample);
        }

        public void OnLateUpdate()
        {
            if (State != GameState.Playing) return;
            var verdict = _frame.Run(Time.deltaTime);
            if (verdict != GameState.Playing) _flow.Finish(verdict);
        }
    }
}
