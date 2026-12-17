using Radial.Radial.Scripts.Config;
using Radial.Radial.Scripts.Input;
using UnityEngine;

namespace Radial.Radial.Scripts.Vortex
{
    public class VortexController
    {
        private const float MaxLead = 0.9f;
        private const float VelocityBlend = 0.7f;

        private readonly GameplayTuning _tuning;
        private readonly VortexView _view;
        private readonly VortexBounds _bounds;
        private readonly ScreenPlane _plane;
        private readonly Vector3 _startOffset;
        private Vector3 _offset;
        private Vector3 _targetOffset;
        private Vector3 _lastPoint;
        private Vector3 _fingerVelocity;
        private bool _dragging;

        public VortexController(GameplayTuning tuning, VortexView view, VortexBounds bounds, ScreenPlane plane)
        {
            _tuning = tuning;
            _view = view;
            _bounds = bounds;
            _plane = plane;
            _startOffset = view.Position - bounds.Anchor;
            _startOffset.z = 0f;
        }

        public bool AcceptInput { get; set; } = true;
        public Vector3 Position => _view.Position;

        public void Reset()
        {
            _dragging = false;
            Place(_startOffset);
        }

        public void HandleInput(PointerSample sample)
        {
            if (!AcceptInput || !sample.IsDown) { StopDrag(); return; }
            if (!_plane.TryProject(sample.ScreenPosition, out var world)) return;
            var point = world - _bounds.Anchor;
            if (sample.Phase == PointerPhase.Began || !_dragging) BeginDrag(point);
            else Drag(point);
        }

        public void ApplyPosition(float deltaTime)
        {
            float smoothing = _tuning.dragSmoothing;
            _offset = smoothing > 0f
                ? Vector3.Lerp(_offset, _targetOffset, 1f - Mathf.Exp(-deltaTime / smoothing))
                : _targetOffset;
            _view.SetPosition(_bounds.Anchor + _bounds.Clamp(_offset + Lead()));
        }

        public void MoveTo(Vector3 world)
        {
            world.z = 0f;
            Place(_bounds.Clamp(world - _bounds.Anchor));
        }

        private void Place(Vector3 offset)
        {
            _offset = _targetOffset = offset;
            _view.SetPosition(_bounds.Anchor + offset);
        }

        private void StopDrag()
        {
            _dragging = false;
            _fingerVelocity = Vector3.zero;
        }

        private void BeginDrag(Vector3 point)
        {
            _dragging = true;
            _lastPoint = point;
            _fingerVelocity = Vector3.zero;
        }

        private void Drag(Vector3 point)
        {
            var delta = point - _lastPoint;
            _targetOffset = _bounds.Clamp(_targetOffset + delta * _tuning.dragSensitivity);
            float deltaTime = Time.unscaledDeltaTime;
            if (deltaTime > 0f) _fingerVelocity = Vector3.Lerp(_fingerVelocity, delta / deltaTime, VelocityBlend);
            _lastPoint = point;
        }

        private Vector3 Lead()
        {
            if (!_dragging || _tuning.dragPrediction <= 0f) return Vector3.zero;
            var lead = _fingerVelocity * (_tuning.dragPrediction * _tuning.dragSensitivity);
            return Vector3.ClampMagnitude(lead, MaxLead);
        }
    }
}
