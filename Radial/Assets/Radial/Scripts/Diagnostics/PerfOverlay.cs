using UnityEngine;
using Zenject;

namespace Radial
{
    /// <summary>
    /// Small on-screen readout of <see cref="PerfMonitor"/> in Development builds on the device (never in release
    /// builds or the editor). Refreshed twice a second; tap the top-left corner area to hide or show it.
    /// </summary>
    public class PerfOverlay : MonoBehaviour
    {
        PerfMonitor _monitor;
        Level _level;
        string _text = "";
        float _next, _frames, _frameMs, _cpu, _gpu, _phys, _maxFrame;
        bool _visible = true;
        GUIStyle _style;

        [Inject]
        public void Construct(PerfMonitor monitor, Level level)
        {
            _monitor = monitor;
            _level = level;
        }

        void Awake()
        {
            if (!Debug.isDebugBuild || Application.isEditor) enabled = false;
        }

        void LateUpdate()
        {
            if (_monitor == null) return;
            var s = _monitor.Last;
            _frames++; _frameMs += s.FrameMs; _cpu += s.CpuMs; _gpu += s.GpuMs; _phys += s.PhysicsMs;
            _maxFrame = Mathf.Max(_maxFrame, s.FrameMs);
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.5f;
            float n = Mathf.Max(1f, _frames);
            _text = $"{1000f * n / Mathf.Max(1f, _frameMs):F0} fps  frame {_frameMs / n:F1} (max {_maxFrame:F1}) ms\n" +
                    $"cpu {_cpu / n:F1}  gpu {_gpu / n:F1}  phys {_phys / n:F2} ms\n" +
                    $"batches {s.Batches}  setpass {s.SetPass}  gc {s.GcBytes / 1024f:F1} KB  mem {s.UsedMemory / 1048576f:F0} MB\n" +
                    $"cells {_level.Fragments.Count}";
            _frames = _frameMs = _cpu = _gpu = _phys = _maxFrame = 0f;
        }

        void OnGUI()
        {
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.mousePosition.x < Screen.width * 0.3f && e.mousePosition.y < Screen.height * 0.1f) _visible = !_visible;
            if (!_visible) return;
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height / 70f) };
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width * 0.75f, _style.fontSize * 5.2f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(8, 4, Screen.width, _style.fontSize * 5.2f), _text, _style);
        }
    }
}
