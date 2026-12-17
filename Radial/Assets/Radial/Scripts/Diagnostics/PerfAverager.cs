using UnityEngine;

namespace Radial.Radial.Scripts.Diagnostics
{
    public class PerfAverager
    {
        private float _frames;
        private float _frameMs;
        private float _cpu;
        private float _gpu;
        private float _physics;
        private float _maxFrame;

        public void Add(PerfSample sample)
        {
            _frames++;
            _frameMs += sample.FrameMs;
            _cpu += sample.CpuMs;
            _gpu += sample.GpuMs;
            _physics += sample.PhysicsMs;
            _maxFrame = Mathf.Max(_maxFrame, sample.FrameMs);
        }

        public string Flush(PerfSample last, int cells)
        {
            string text = Format(last, cells, Mathf.Max(1f, _frames));
            _frames = _frameMs = _cpu = _gpu = _physics = _maxFrame = 0f;
            return text;
        }

        private string Format(PerfSample last, int cells, float n) =>
            $"{1000f * n / Mathf.Max(1f, _frameMs):F0} fps  frame {_frameMs / n:F1} (max {_maxFrame:F1}) ms\n" +
            $"cpu {_cpu / n:F1}  gpu {_gpu / n:F1}  phys {_physics / n:F2} ms\n" +
            $"batches {last.Batches}  setpass {last.SetPass}  gc {last.GcBytes / 1024f:F1} KB  mem {last.UsedMemory / 1048576f:F0} MB\n" +
            $"cells {cells}";
    }
}
