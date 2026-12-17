using System;
using System.Collections.Generic;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using Zenject;

namespace Radial
{
    /// <summary>
    /// Per-frame performance numbers for the overlay and the benchmark: frame time, CPU main thread and GPU time
    /// (FrameTimingManager), physics time, batches / SetPass / draw calls, GC allocated in the frame, used memory.
    /// Render counters and markers are only available in the editor and in Development builds; missing ones read -1.
    /// Reads cached recorders only: no allocations per frame.
    /// </summary>
    public class PerfMonitor : IInitializable, ILateTickable, IDisposable
    {
        public struct Sample
        {
            public float FrameMs, CpuMs, GpuMs, PhysicsMs;
            public long GcBytes, UsedMemory;
            public int Batches, SetPass, DrawCalls;
        }

        ProfilerRecorder _gc, _mem, _batches, _setPass, _draws, _physics;
        readonly FrameTiming[] _timing = new FrameTiming[1];

        public Sample Last { get; private set; }
        public string PhysicsMarker { get; private set; } = "n/a";

        public void Initialize()
        {
            _gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _mem = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            _batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            _setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            _draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            // the physics step marker: look it up by name (its category differs between versions)
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            foreach (var wanted in new[] { "FixedUpdate.PhysicsFixedUpdate", "Physics.Simulate", "Physics.Processing" })
            {
                foreach (var h in handles)
                {
                    var d = ProfilerRecorderHandle.GetDescription(h);
                    if (d.Name != wanted) continue;
                    _physics = new ProfilerRecorder(h, 1, ProfilerRecorderOptions.Default);
                    _physics.Start();
                    PhysicsMarker = wanted;
                    break;
                }
                if (_physics.Valid) break;
            }
        }

        public void LateTick()
        {
            FrameTimingManager.CaptureFrameTimings();
            bool timed = FrameTimingManager.GetLatestTimings(1, _timing) > 0;
            Last = new Sample
            {
                FrameMs = Time.unscaledDeltaTime * 1000f,
                CpuMs = timed ? (float)_timing[0].cpuMainThreadFrameTime : -1f,
                GpuMs = timed ? (float)_timing[0].gpuFrameTime : -1f,
                PhysicsMs = _physics.Valid ? _physics.LastValue * 1e-6f : -1f,
                GcBytes = _gc.Valid ? _gc.LastValue : -1,
                UsedMemory = _mem.Valid ? _mem.LastValue : -1,
                Batches = _batches.Valid ? (int)_batches.LastValue : -1,
                SetPass = _setPass.Valid ? (int)_setPass.LastValue : -1,
                DrawCalls = _draws.Valid ? (int)_draws.LastValue : -1,
            };
        }

        public void Dispose()
        {
            _gc.Dispose(); _mem.Dispose(); _batches.Dispose(); _setPass.Dispose(); _draws.Dispose(); _physics.Dispose();
        }
    }
}
