using System.Collections.Generic;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;

namespace Radial.Radial.Scripts.Diagnostics
{
    public static class PhysicsRecorder
    {
        private static readonly string[] Markers = { "FixedUpdate.PhysicsFixedUpdate", "Physics.Simulate", "Physics.Processing" };

        public static ProfilerRecorder Start(out string marker)
        {
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            foreach (var wanted in Markers)
                if (TryStart(handles, wanted, out var recorder)) { marker = wanted; return recorder; }
            marker = "n/a";
            return default;
        }

        private static bool TryStart(List<ProfilerRecorderHandle> handles, string wanted, out ProfilerRecorder recorder)
        {
            recorder = default;
            foreach (var handle in handles)
            {
                if (ProfilerRecorderHandle.GetDescription(handle).Name != wanted) continue;
                recorder = new ProfilerRecorder(handle, 1, ProfilerRecorderOptions.Default);
                recorder.Start();
                return true;
            }
            return false;
        }
    }
}
