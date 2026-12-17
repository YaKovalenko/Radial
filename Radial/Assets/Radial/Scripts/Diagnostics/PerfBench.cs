#if RADIAL_BENCH
using Radial.Radial.Scripts.Core;
using Radial.Radial.Scripts.Levels;
using Radial.Radial.Scripts.Vortex;
using UnityEngine;
using Radial.Radial.Scripts.Infrastructure.Services.LevelManagement;
using Radial.Radial.Scripts.Infrastructure.Services.Updater;
using System;
using Zenject;

namespace Radial.Radial.Scripts.Diagnostics
{
    public class PerfBench : IInitializable, IUpdatable, IDisposable
    {
        private const int Levels = 3;
        private const float IdleSeconds = 1f;
        private const float WarmUp = 0.25f;
        private const float Timeout = 45f;
        private const int Capacity = 8192;

        private static bool s_started;
        private static int s_level;
        private static float s_loadStart = -1f;

        private readonly GameLoop _loop;
        private readonly Level _level;
        private readonly VortexController _vortex;
        private readonly Autopilot _autopilot;
        private readonly PerfMonitor _monitor;
        private readonly ILevelService _levels;
        private readonly IJuggler _juggler;
        private readonly PerfSample[] _idle = new PerfSample[Capacity];
        private readonly PerfSample[] _play = new PerfSample[Capacity];
        private int _idleCount;
        private int _playCount;
        private int _phase;
        private float _clock;
        private float _loadMs;
        private bool _skip;

        public PerfBench(GameLoop loop, Level level, VortexController vortex, Autopilot autopilot, PerfMonitor monitor, ILevelService levels, IJuggler juggler)
        {
            _levels = levels;
            _juggler = juggler;
            _loop = loop;
            _level = level;
            _vortex = vortex;
            _autopilot = autopilot;
            _monitor = monitor;
        }

        public void Initialize()
        {
            _juggler.AddUpdateHandler(this);
            if (!s_started && StartRun()) return;
            float since = s_loadStart < 0f ? 0f : s_loadStart;
            _loadMs = (Time.realtimeSinceStartup - since) * 1000f;
            _vortex.AcceptInput = false;
        }

        public void Dispose() => _juggler.RemoveUpdateHandler(this);

        public void OnUpdate()
        {
            if (_skip || _phase == 2) return;
            _clock += Time.unscaledDeltaTime;
            if (_phase == 0) TickIdle();
            else TickPlay();
        }

        private bool StartRun()
        {
            s_started = true;
            s_level = 0;
            Debug.Log($"[RadialBench] device {SystemInfo.deviceModel}, {SystemInfo.graphicsDeviceType}, {Screen.width}x{Screen.height} @ {Screen.currentResolution.refreshRateRatio.value:F0} Hz, target {Application.targetFrameRate} fps, physics marker {_monitor.PhysicsMarker}");
            if (_levels.LevelIndex.Value == 0) return false;
            Load(0);
            _skip = true;
            return true;
        }

        private void TickIdle()
        {
            if (_clock > WarmUp && _idleCount < Capacity) _idle[_idleCount++] = _monitor.Last;
            if (_clock < IdleSeconds) return;
            _phase = 1;
            _clock = 0f;
            _loop.StartAttempt();
        }

        private void TickPlay()
        {
            if (_playCount < Capacity) _play[_playCount++] = _monitor.Last;
            if (_loop.State == GameState.Playing && _clock < Timeout) { _autopilot.Step(Time.deltaTime); return; }
            _phase = 2;
            Report();
            if (++s_level < Levels) Load(s_level);
            else Quit();
        }

        private void Report()
        {
            int captured = 0;
            foreach (var cell in _level.Fragments)
                if (cell.IsCaptured) captured++;
            Debug.Log($"[RadialBench] level {s_level + 1}: {_loop.State} in {_clock:F1}s, scene load {_loadMs:F0} ms, cells {_level.Fragments.Count}, pieces {_level.Pieces.Count}, captured {captured}");
            Debug.Log($"[RadialBench] level {s_level + 1} idle: {BenchReport.Summary(_idle, _idleCount)}");
            Debug.Log($"[RadialBench] level {s_level + 1} play: {BenchReport.Summary(_play, _playCount)}");
        }

        private static void Quit()
        {
            Debug.Log("[RadialBench] done");
            Application.Quit();
        }

        private void Load(int level)
        {
            _levels.SetLevelIndex(level);
            s_loadStart = Time.realtimeSinceStartup;
            _levels.LoadCurrentLevel();
        }
    }
}
#endif
