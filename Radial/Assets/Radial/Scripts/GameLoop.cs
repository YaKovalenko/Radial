using System;
using UnityEngine;
using Zenject;

namespace Radial
{
    /// <summary>
    /// Owns the attempt: Ready → Playing → Won/Lost, commands Start and Retry, and the order of the per-frame steps.
    /// The result of an attempt is decided exactly once.
    /// </summary>
    public class GameLoop : ITickable, ILateTickable, IDisposable
    {
        readonly Level _level;
        readonly Balloon _balloon;
        readonly CameraFollow _camera;
        readonly VortexController _vortex;
        readonly AbsorptionSystem _absorption;
        readonly IPointerInput _input;
        readonly AttemptState _attempt;

        public GameLoop(Level level, Balloon balloon, CameraFollow camera, VortexController vortex,
            AbsorptionSystem absorption, IPointerInput input, AttemptState attempt)
        {
            _level = level;
            _balloon = balloon;
            _camera = camera;
            _vortex = vortex;
            _absorption = absorption;
            _input = input;
            _attempt = attempt;
        }

        public GameState State { get; private set; } = GameState.Ready;
        public AttemptState Attempt => _attempt;
        public event Action<GameState> StateChanged;
        public int StateChangedListenerCount => StateChanged?.GetInvocationList().Length ?? 0;

        /// <summary>Entry from the bootstrapper: build the level once and prepare the first attempt.</summary>
        public void Initialize()
        {
            _level.Build();
            PrepareAttempt();
        }

        /// <summary>Begin the prepared attempt (first touch). Ignored unless Ready.</summary>
        public void StartAttempt()
        {
            if (State != GameState.Ready) return;
            _level.SetRunning(true);
            _balloon.Rising = true;
            SetState(GameState.Playing);
        }

        /// <summary>Restart the level. Uses the same preparation as the first attempt.</summary>
        public void Retry() => PrepareAttempt();

        void PrepareAttempt()
        {
            Time.timeScale = 1f;
            // order matters: the level and balloon first, then the camera that follows the balloon,
            // then the hole placed relative to the camera, then the capture history that remembers the hole
            _level.ResetState();       // fragments (cancels swallow animations), obstacle phases, stops motion
            _balloon.ResetToStart();   // also drops contacts recorded by the previous attempt
            _camera.Follow(_balloon.StartPosition);
            _vortex.Reset();
            _input.Reset();            // the finger that pressed Retry must be lifted first
            Physics.SyncTransforms();
            _absorption.Reset();
            _attempt.Begin();
            SetState(GameState.Ready);
        }

        public void Tick()
        {
            _input.Poll();
            var sample = _input.Current;
            if (State == GameState.Ready && sample.Phase == PointerPhase.Began) StartAttempt();
            if (State == GameState.Playing) _vortex.HandleInput(sample);
        }

        public void LateTick()
        {
            if (State != GameState.Playing) return;
            float dt = Time.deltaTime;
            _camera.Follow(_balloon.transform.position);
            _vortex.ApplyPosition(dt);

            // Capture BEFORE resolving contacts. Physics reported the balloon's contacts earlier this frame; a fragment
            // the hole swallows in this same frame is already safe, so it must not cost the attempt.
            _level.NotifyBalloonHeight(_balloon.transform.position.y); // blocks entering the working zone
            _attempt.CapturedFragments += _absorption.Capture();
            ResolveContacts();
            _absorption.StorePositions();

            _attempt.Elapsed += dt;
            float span = Mathf.Max(1f, _level.FinishY - _balloon.StartPosition.y);
            _attempt.Progress = Mathf.Clamp01((_balloon.transform.position.y - _balloon.StartPosition.y) / span);
        }

        void ResolveContacts()
        {
            // an intact fragment wins over the finish touched in the same frame
            var contacts = _balloon.Contacts;
            for (int i = 0; i < contacts.Count; i++)
            {
                if (contacts[i].IsDangerous) { Finish(GameState.Lost); return; }
            }
            if (_balloon.TouchedFinish) { Finish(GameState.Won); return; }
            _balloon.ClearContacts();
        }

        void Finish(GameState result)
        {
            if (State != GameState.Playing) return; // decided once
            _balloon.Rising = false;
            _balloon.ClearContacts();
            _level.SetRunning(false);
            _attempt.Result = result;
            Time.timeScale = 0f; // freeze falling spheres and effects under the result screen
            SetState(result);
        }

        void SetState(GameState s)
        {
            State = s;
            _attempt.Result = s;
            StateChanged?.Invoke(s);
        }

        public void Dispose()
        {
            StateChanged = null;
            Time.timeScale = 1f; // never leak a frozen time scale into the next scene
        }
    }
}
