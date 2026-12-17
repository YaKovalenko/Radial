using System;
using Radial.Radial.Scripts.Balloon;
using Radial.Radial.Scripts.Levels;
using UnityEngine;

namespace Radial.Radial.Scripts.Core
{
    public class AttemptFlow : IDisposable
    {
        private readonly AttemptState _attempt;
        private readonly WorldReset _reset;
        private readonly Level _level;
        private readonly Balloon.Balloon _balloon;
        private readonly BalloonSensor _sensor;

        public AttemptFlow(AttemptState attempt, WorldReset reset, Level level, Balloon.Balloon balloon, BalloonSensor sensor)
        {
            _attempt = attempt;
            _reset = reset;
            _level = level;
            _balloon = balloon;
            _sensor = sensor;
        }

        public GameState State { get; private set; } = GameState.Ready;
        public event Action<GameState> StateChanged;
        public int ListenerCount => StateChanged?.GetInvocationList().Length ?? 0;

        public void Prepare()
        {
            Time.timeScale = 1f;
            _reset.Run();
            _attempt.Begin();
            SetState(GameState.Ready);
        }

        public void Start()
        {
            if (State != GameState.Ready) return;
            _level.SetRunning(true);
            _balloon.Rising = true;
            SetState(GameState.Playing);
        }

        public void Finish(GameState result)
        {
            if (State != GameState.Playing) return;
            _balloon.Rising = false;
            _sensor.Clear();
            _level.SetRunning(false);
            Time.timeScale = 0f;
            SetState(result);
        }

        public void Dispose()
        {
            StateChanged = null;
            Time.timeScale = 1f;
        }

        private void SetState(GameState state)
        {
            State = state;
            _attempt.Result = state;
            StateChanged?.Invoke(state);
        }
    }
}
