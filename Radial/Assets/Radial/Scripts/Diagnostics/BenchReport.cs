#if RADIAL_BENCH
using System;
using System.Text;
using UnityEngine;

namespace Radial.Radial.Scripts.Diagnostics
{
    public static class BenchReport
    {
        public static string Summary(PerfSample[] samples, int count)
        {
            if (count == 0) return "no frames";
            var values = new float[count];
            var text = new StringBuilder().Append($"{count} frames");
            AppendFrames(text, Fill(values, samples, s => s.FrameMs));
            AppendCosts(text, values, samples);
            return text.Append($" | used memory max {Max(Fill(values, samples, s => s.UsedMemory / 1048576f)):F0} MB").ToString();
        }

        private static void AppendCosts(StringBuilder text, float[] values, PerfSample[] samples)
        {
            text.Append($" | cpu {Stats(Fill(values, samples, s => s.CpuMs))}");
            text.Append($" | gpu {Stats(Fill(values, samples, s => s.GpuMs))}");
            text.Append($" | physics {Stats(Fill(values, samples, s => s.PhysicsMs))}");
            text.Append($" | batches {Stats(Fill(values, samples, s => s.Batches), "F0")}");
            text.Append($" | setpass {Stats(Fill(values, samples, s => s.SetPass), "F0")}");
            text.Append($" | gc KB/frame {Stats(Fill(values, samples, s => s.GcBytes / 1024f))}");
        }

        private static void AppendFrames(StringBuilder text, float[] frames)
        {
            float fps = 1000f * frames.Length / Sum(frames);
            text.Append($" | frame ms {Stats(frames)} -> {fps:F1} fps, >20ms: {Count(frames, 20f)}, >33ms: {Count(frames, 33.4f)}");
        }

        private static float[] Fill(float[] values, PerfSample[] samples, Func<PerfSample, float> read)
        {
            for (int i = 0; i < values.Length; i++) values[i] = read(samples[i]);
            return values;
        }

        private static float Sum(float[] values)
        {
            float total = 0f;
            foreach (var value in values) total += value;
            return total;
        }

        private static float Max(float[] values)
        {
            float max = 0f;
            foreach (var value in values) max = Mathf.Max(max, value);
            return max;
        }

        private static int Count(float[] values, float over)
        {
            int count = 0;
            foreach (var value in values)
                if (value > over) count++;
            return count;
        }

        private static string Stats(float[] values, string format = "F2")
        {
            var sorted = (float[])values.Clone();
            Array.Sort(sorted);
            int n = sorted.Length;
            return $"avg {(Sum(sorted) / n).ToString(format)} p50 {sorted[n / 2].ToString(format)} p95 {sorted[(int)(n * 0.95f)].ToString(format)} max {sorted[n - 1].ToString(format)}";
        }
    }
}
#endif
