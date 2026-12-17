using Radial.Radial.Scripts.Config;
using Radial.Radial.Scripts.Destruction;
using Radial.Radial.Scripts.Levels;
using UnityEngine;

namespace Radial.Radial.Scripts.Vortex
{
    public class AbsorptionSystem
    {
        private const int MaxHits = 2048;
        private const float MotionPad = 1.5f;

        private readonly GameplayTuning _tuning;
        private readonly VortexView _view;
        private readonly Level _level;
        private readonly CellRegistry _cells;
        private readonly SwallowAnimator _swallow;
        private readonly Collider[] _hits = new Collider[MaxHits];
        private Vector3 _prev;

        public AbsorptionSystem(GameplayTuning tuning, VortexView view, Level level, CellRegistry cells, SwallowAnimator swallow)
        {
            _tuning = tuning;
            _view = view;
            _level = level;
            _cells = cells;
            _swallow = swallow;
        }

        public int LastCaptureCount { get; private set; }
        public int LastCandidateCount { get; private set; }

        public void Reset()
        {
            LastCaptureCount = 0;
            StorePositions();
        }

        public int Capture()
        {
            var current = _view.Position;
            float radius = _tuning.captureRadius;
            int count = Physics.OverlapCapsuleNonAlloc(_prev, current, radius + MotionPad, _hits, ~0, QueryTriggerInteraction.Ignore);
            LastCandidateCount = count;
            int captured = 0;
            for (int i = 0; i < count; i++)
                if (TryCapture(_hits[i], current, radius)) captured++;
            LastCaptureCount = captured;
            return captured;
        }

        public void StorePositions()
        {
            var moving = _level.MovingFragments;
            for (int i = 0; i < moving.Count; i++) moving[i].StorePosition();
            _prev = _view.Position;
        }

        private bool TryCapture(Collider hit, Vector3 current, float radius)
        {
            if (!_cells.TryGet(hit, out var cell) || cell.IsCaptured) return false;
            if (!SweepTest.Hit(_prev, current, cell.PrevPosition, cell.transform.position, cell.Collider, radius)) return false;
            cell.Capture();
            _swallow.Begin(cell);
            return true;
        }
    }
}
