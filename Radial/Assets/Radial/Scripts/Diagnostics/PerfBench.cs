#if RADIAL_BENCH
using System;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

namespace Radial
{
    /// <summary>
    /// Benchmark build only (scripting define RADIAL_BENCH): an autopilot plays levels 1-3 one after another and logs
    /// one summary line per level with the "[RadialBench]" prefix (read it with adb logcat), then quits.
    /// Each level: 1 s idle before the start (whole obstacles), then the attempt with the bot eating the corridor.
    /// </summary>
    public class PerfBench : IInitializable, ITickable
    {
        const int Levels = 3;
        const float IdleSeconds = 1f, Timeout = 45f, BotSpeed = 35f;
        const int Capacity = 8192;

        static bool s_started;
        static int s_level;
        static float s_loadStart = -1f;

        readonly GameLoop _loop;
        readonly Level _level;
        readonly VortexController _vortex;
        readonly VortexView _view;
        readonly Balloon _balloon;
        readonly PerfMonitor _monitor;

        readonly PerfMonitor.Sample[] _idle = new PerfMonitor.Sample[Capacity];
        readonly PerfMonitor.Sample[] _play = new PerfMonitor.Sample[Capacity];
        int _idleCount, _playCount, _phase; // 0 idle, 1 playing, 2 done
        float _clock, _loadMs;
        bool _skip;

        public PerfBench(GameLoop loop, Level level, VortexController vortex, VortexView view, Balloon balloon, PerfMonitor monitor)
        {
            _loop = loop; _level = level; _vortex = vortex; _view = view; _balloon = balloon; _monitor = monitor;
        }

        public void Initialize()
        {
            if (!s_started)
            {
                s_started = true;
                s_level = 0;
                Debug.Log($"[RadialBench] device {SystemInfo.deviceModel}, {SystemInfo.graphicsDeviceType}, {Screen.width}x{Screen.height} @ {Screen.currentResolution.refreshRateRatio.value:F0} Hz, target {Application.targetFrameRate} fps, physics marker {_monitor.PhysicsMarker}");
                if (PlayerPrefs.GetInt(LevelProgress.PrefsKey, 0) != 0) { Load(0); _skip = true; return; }
            }
            _loadMs = s_loadStart < 0f ? Time.realtimeSinceStartup * 1000f : (Time.realtimeSinceStartup - s_loadStart) * 1000f;
            _vortex.AcceptInput = false;
        }

        public void Tick()
        {
            if (_skip || _phase == 2) return;
            _clock += Time.unscaledDeltaTime;
            if (_phase == 0)
            {
                if (_clock > 0.25f && _idleCount < Capacity) _idle[_idleCount++] = _monitor.Last; // skip the load hitch
                if (_clock < IdleSeconds) return;
                _phase = 1; _clock = 0f;
                _loop.StartAttempt();
                return;
            }
            if (_playCount < Capacity) _play[_playCount++] = _monitor.Last;
            if (_loop.State == GameState.Playing && _clock < Timeout) { BotStep(); return; }

            _phase = 2;
            int captured = 0;
            for (int i = 0; i < _level.Fragments.Count; i++) if (_level.Fragments[i].IsCaptured) captured++;
            Debug.Log($"[RadialBench] level {s_level + 1}: {_loop.State} in {_clock:F1}s, scene load {_loadMs:F0} ms, cells {_level.Fragments.Count}, pieces {_level.Pieces.Count}, captured {captured}");
            Debug.Log($"[RadialBench] level {s_level + 1} idle: {Summary(_idle, _idleCount)}");
            Debug.Log($"[RadialBench] level {s_level + 1} play: {Summary(_play, _playCount)}");
            if (++s_level < Levels) Load(s_level);
            else { Debug.Log("[RadialBench] done"); Application.Quit(); }
        }

        static void Load(int level)
        {
            PlayerPrefs.SetInt(LevelProgress.PrefsKey, level);
            s_loadStart = Time.realtimeSinceStartup;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void BotStep()
        {
            float by = _balloon.transform.position.y;
            Fragment best = null;
            float bestY = float.MaxValue;
            var fragments = _level.Fragments;
            for (int i = 0; i < fragments.Count; i++)
            {
                var f = fragments[i];
                if (!f.IsDangerous) continue;
                var b = f.Collider.bounds;
                if (b.max.x < -1.3f || b.min.x > 1.3f) continue;
                if (b.max.y < by - 0.9f || b.min.y > by + 7f) continue;
                if (b.min.y < bestY) { bestY = b.min.y; best = f; }
            }
            Vector3 target = best
                ? new Vector3(Mathf.Clamp(best.Collider.bounds.center.x, -1.2f, 1.2f), best.Collider.bounds.center.y, 0f)
                : new Vector3(0f, by + 3f, 0f);
            _vortex.MoveTo(Vector3.MoveTowards(_view.Position, target, BotSpeed * Time.deltaTime));
        }

        static string Summary(PerfMonitor.Sample[] s, int n)
        {
            if (n == 0) return "no frames";
            var v = new float[n];
            var sb = new StringBuilder();
            sb.Append($"{n} frames");
            for (int i = 0; i < n; i++) v[i] = s[i].FrameMs;
            sb.Append($" | frame ms {Stats(v)} -> {1000f * n / Sum(v):F1} fps, >20ms: {Count(v, 20f)}, >33ms: {Count(v, 33.4f)}");
            for (int i = 0; i < n; i++) v[i] = s[i].CpuMs;
            sb.Append($" | cpu {Stats(v)}");
            for (int i = 0; i < n; i++) v[i] = s[i].GpuMs;
            sb.Append($" | gpu {Stats(v)}");
            for (int i = 0; i < n; i++) v[i] = s[i].PhysicsMs;
            sb.Append($" | physics {Stats(v)}");
            for (int i = 0; i < n; i++) v[i] = s[i].Batches;
            sb.Append($" | batches {Stats(v, "F0")}");
            for (int i = 0; i < n; i++) v[i] = s[i].SetPass;
            sb.Append($" | setpass {Stats(v, "F0")}");
            for (int i = 0; i < n; i++) v[i] = s[i].GcBytes / 1024f;
            sb.Append($" | gc KB/frame {Stats(v)}");
            float mem = 0f;
            for (int i = 0; i < n; i++) mem = Mathf.Max(mem, s[i].UsedMemory / 1048576f);
            sb.Append($" | used memory max {mem:F0} MB");
            return sb.ToString();
        }

        static float Sum(float[] v) { float t = 0f; foreach (var x in v) t += x; return t; }
        static int Count(float[] v, float over) { int c = 0; foreach (var x in v) if (x > over) c++; return c; }

        static string Stats(float[] v, string f = "F2")
        {
            var c = (float[])v.Clone();
            Array.Sort(c);
            return $"avg {(Sum(c) / c.Length).ToString(f)} p50 {c[c.Length / 2].ToString(f)} p95 {c[(int)(c.Length * 0.95f)].ToString(f)} max {c[c.Length - 1].ToString(f)}";
        }
    }
}
#endif
