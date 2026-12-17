namespace Radial.Radial.Scripts.Diagnostics
{
    public struct PerfSample
    {
        public float FrameMs;
        public float CpuMs;
        public float GpuMs;
        public float PhysicsMs;
        public long GcBytes;
        public long UsedMemory;
        public int Batches;
        public int SetPass;
        public int DrawCalls;
    }
}
