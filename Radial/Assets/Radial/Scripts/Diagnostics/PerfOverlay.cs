using Radial.Radial.Scripts.Levels;
using UnityEngine;
using Zenject;

namespace Radial.Radial.Scripts.Diagnostics
{
    public class PerfOverlay : MonoBehaviour
    {
        private const float RefreshInterval = 0.5f;

        private readonly PerfAverager _averager = new PerfAverager();
        private PerfMonitor _monitor;
        private Level _level;
        private string _text = "";
        private float _next;
        private bool _visible = true;
        private GUIStyle _style;

        [Inject]
        public void Construct(PerfMonitor monitor, Level level)
        {
            _monitor = monitor;
            _level = level;
        }

        private void Awake() => enabled = Debug.isDebugBuild && !Application.isEditor;

        private void LateUpdate()
        {
            _averager.Add(_monitor.Last);
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + RefreshInterval;
            _text = _averager.Flush(_monitor.Last, _level.Fragments.Count);
        }

        private void OnGUI()
        {
            ToggleOnTap(Event.current);
            if (_visible) Draw();
        }

        private void ToggleOnTap(Event e)
        {
            if (e.type == EventType.MouseDown && e.mousePosition.x < Screen.width * 0.3f && e.mousePosition.y < Screen.height * 0.1f)
                _visible = !_visible;
        }

        private void Draw()
        {
            _style ??= new GUIStyle(GUI.skin.label) { fontSize = Mathf.RoundToInt(Screen.height / 70f) };
            float height = _style.fontSize * 5.2f;
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width * 0.75f, height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(8, 4, Screen.width, height), _text, _style);
        }
    }
}
