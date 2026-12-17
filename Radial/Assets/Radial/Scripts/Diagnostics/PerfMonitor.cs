using System;
using Unity.Profiling;
using Radial.Radial.Scripts.Infrastructure.Services.Updater;
using UnityEngine;
using Zenject;

namespace Radial.Radial.Scripts.Diagnostics
{
    public class PerfMonitor : IInitializable, ILateUpdatable, IDisposable
    {
        private readonly IJuggler _juggler;
        private readonly FrameTiming[] _timing = new FrameTiming[1];
        private ProfilerRecorder _gc;
        private ProfilerRecorder _memory;
        private ProfilerRecorder _batches;
        private ProfilerRecorder _setPass;
        private ProfilerRecorder _draws;
        private ProfilerRecorder _physics;

        public PerfMonitor(IJuggler juggler) => _juggler = juggler;

        public PerfSample Last { get; private set; }
        public string PhysicsMarker { get; private set; } = "n/a";

        public void Initialize()
        {
            _juggler.AddLateUpdateHandler(this);
            _gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _memory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            _batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            _setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            _draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            _physics = PhysicsRecorder.Start(out var marker);
            PhysicsMarker = marker;
        }

        public void OnLateUpdate()
        {
            FrameTimingManager.CaptureFrameTimings();
            bool timed = FrameTimingManager.GetLatestTimings(1, _timing) > 0;
            var sample = ReadRecorders();
            sample.FrameMs = Time.unscaledDeltaTime * 1000f;
            sample.CpuMs = timed ? (float)_timing[0].cpuMainThreadFrameTime : -1f;
            sample.GpuMs = timed ? (float)_timing[0].gpuFrameTime : -1f;
            Last = sample;
        }

        public void Dispose()
        {
            _juggler.RemoveLateUpdateHandler(this);
            _gc.Dispose();
            _memory.Dispose();
            _batches.Dispose();
            _setPass.Dispose();
            _draws.Dispose();
            _physics.Dispose();
        }

        private PerfSample ReadRecorders() => new PerfSample
        {
            PhysicsMs = _physics.Valid ? _physics.LastValue * 1e-6f : -1f,
            GcBytes = Value(_gc),
            UsedMemory = Value(_memory),
            Batches = (int)Value(_batches),
            SetPass = (int)Value(_setPass),
            DrawCalls = (int)Value(_draws),
        };

        private static long Value(ProfilerRecorder recorder) => recorder.Valid ? recorder.LastValue : -1;
    }
}
