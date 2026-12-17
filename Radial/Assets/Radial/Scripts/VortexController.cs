using UnityEngine;

namespace Radial
{
    /// <summary>
    /// Drag of the black hole. Relative drag: a new touch only sets the anchor (no jump, position kept between touches);
    /// every frame the hole moves by the finger's movement since the previous frame times the sensitivity, clamped to
    /// the visible play area and optionally smoothed. Incremental deltas mean the clamp never builds a dead zone and a
    /// sensitivity edit in the Inspector never makes the hole jump.
    /// All positions are kept relative to the camera so the scroll never leaks into the drag.
    /// </summary>
    public class VortexController
    {
        readonly GameplayTuning _tuning;
        readonly Camera _camera;
        readonly VortexView _view;
        readonly Vector3 _startOffset;

        Vector3 _offset, _targetOffset;
        bool _dragging;
        Vector3 _lastPoint; // camera-relative finger position on the previous frame
        Vector3 _fingerVelocity; // camera-relative, units per second, lightly filtered

        /// <summary>Upper bound of the predicted lead, world units: a fling never throws the hole far ahead of the finger.</summary>
        const float MaxLead = 0.9f;

        public VortexController(GameplayTuning tuning, Camera camera, VortexView view)
        {
            _tuning = tuning;
            _camera = camera;
            _view = view;
            _startOffset = view.Position - CameraAnchor();
            _startOffset.z = 0f;
        }

        /// <summary>When false pointer input is ignored (automated tests drive the hole with <see cref="MoveTo"/>).</summary>
        public bool AcceptInput { get; set; } = true;
        public Vector3 Position => _view.Position;

        Vector3 CameraAnchor() => new Vector3(0f, _camera.transform.position.y, 0f);

        public void Reset()
        {
            _dragging = false;
            _offset = _targetOffset = _startOffset;
            _view.SetPosition(CameraAnchor() + _offset);
        }

        public void HandleInput(PointerSample sample)
        {
            if (!AcceptInput || !sample.IsDown) { _dragging = false; _fingerVelocity = Vector3.zero; return; }
            if (!TryScreenToPlane(sample.ScreenPosition, out var world)) return;
            Vector3 point = world - CameraAnchor();
            if (sample.Phase == PointerPhase.Began || !_dragging)
            {
                _dragging = true;
                _lastPoint = point;
                _fingerVelocity = Vector3.zero;
                return;
            }
            // incremental: at the edge the excess is dropped, so reversing direction responds immediately
            _targetOffset = Clamp(_targetOffset + (point - _lastPoint) * _tuning.dragSensitivity);
            float dt = Time.unscaledDeltaTime;
            if (dt > 0f) _fingerVelocity = Vector3.Lerp(_fingerVelocity, (point - _lastPoint) / dt, 0.7f);
            _lastPoint = point;
        }

        /// <summary>Applies smoothing and places the hole. Call after the camera has moved this frame.</summary>
        public void ApplyPosition(float deltaTime)
        {
            float s = _tuning.dragSmoothing;
            _offset = s > 0f ? Vector3.Lerp(_offset, _targetOffset, 1f - Mathf.Exp(-deltaTime / s)) : _targetOffset;
            _view.SetPosition(CameraAnchor() + Clamp(_offset + Lead()));
        }

        /// <summary>
        /// Prediction of where the finger is by the time this frame reaches the screen. Only shifts what is shown and
        /// captured this frame; the drag itself stays exact, and a stopped finger leaves no lead.
        /// </summary>
        Vector3 Lead()
        {
            if (!_dragging || _tuning.dragPrediction <= 0f) return Vector3.zero;
            return Vector3.ClampMagnitude(_fingerVelocity * (_tuning.dragPrediction * _tuning.dragSensitivity), MaxLead);
        }

        /// <summary>Immediately place the hole at a world point on the gameplay plane (clamped, no smoothing).</summary>
        public void MoveTo(Vector3 world)
        {
            world.z = 0f;
            _offset = _targetOffset = Clamp(world - CameraAnchor());
            _view.SetPosition(CameraAnchor() + _offset);
        }

        Vector3 Clamp(Vector3 o)
        {
            float halfH = _camera.orthographic ? _camera.orthographicSize
                : Mathf.Abs(_camera.transform.position.z) * Mathf.Tan(_camera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            o.x = Mathf.Clamp(o.x, -_tuning.horizontalLimit, _tuning.horizontalLimit);
            o.y = Mathf.Clamp(o.y, -halfH + _tuning.verticalMargin, halfH - _tuning.verticalMargin);
            o.z = 0f;
            return o;
        }

        bool TryScreenToPlane(Vector2 screen, out Vector3 world)
        {
            var ray = _camera.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.forward, Vector3.zero);
            if (plane.Raycast(ray, out float d)) { world = ray.GetPoint(d); return true; }
            world = default;
            return false;
        }
    }
}
