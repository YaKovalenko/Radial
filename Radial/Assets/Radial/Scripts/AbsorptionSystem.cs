using UnityEngine;

namespace Radial
{
    /// <summary>
    /// Decides which fragments the hole captures this frame: a swept test along the hole's path since the previous
    /// frame, evaluated in each fragment's own moving frame against the exact collider shape.
    /// No allocations per frame: fixed hit buffer, prepared fragments, no LINQ.
    /// </summary>
    public class AbsorptionSystem
    {
        const int MaxHits = 128;
        // broad phase padding for fragments that moved this frame (swinging blades, falling spheres)
        const float MotionPad = 1.5f;

        readonly GameplayTuning _tuning;
        readonly VortexView _view;
        readonly Level _level;
        readonly DebrisSwarm _debris;
        readonly Collider[] _hits = new Collider[MaxHits];

        Vector3 _prev;
        bool _hasPrev;

        public AbsorptionSystem(GameplayTuning tuning, VortexView view, Level level, DebrisSwarm debris)
        {
            _tuning = tuning;
            _view = view;
            _level = level;
            _debris = debris;
        }

        public int LastCaptureCount { get; private set; }

        public void Reset()
        {
            _hasPrev = false;
            _debris.Clear();
            LastCaptureCount = 0;
            StorePositions();
        }

        /// <returns>Number of fragments captured this frame.</returns>
        public int Capture()
        {
            Vector3 cur = _view.Position;
            Vector3 prev = _hasPrev ? _prev : cur;
            float r = _tuning.captureRadius;
            int n = Physics.OverlapCapsuleNonAlloc(prev, cur, r + MotionPad, _hits, ~0, QueryTriggerInteraction.Ignore);
            int captured = 0;
            for (int i = 0; i < n; i++)
            {
                if (!_hits[i].TryGetComponent<Fragment>(out var f) || f.IsCaptured) continue;
                if (SweptHit(prev, cur, f.PrevPosition, f.transform.position, f.Collider, r, _tuning.sweepStep))
                {
                    f.Capture(_view.transform, _tuning);
                    _debris.Burst(f); // the piece breaks into chips that swirl into the hole
                    captured++;
                }
            }
            LastCaptureCount = captured;
            return captured;
        }

        /// <summary>Remember this frame's hole and fragment positions for the next swept test.</summary>
        public void StorePositions()
        {
            var fragments = _level.Fragments;
            for (int i = 0; i < fragments.Count; i++) fragments[i].StorePosition();
            _prev = _view.Position;
            _hasPrev = true;
        }

        /// <summary>
        /// Did the hole (radius r) touch the collider at any moment between the frames?
        /// The hole path relative to the fragment is sampled from (holePrev - fragPrev) to (holeCur - fragCur),
        /// so a fragment moving with the hole is not over-captured and one moving against it is not skipped.
        /// </summary>
        public static bool SweptHit(Vector3 holePrev, Vector3 holeCur, Vector3 fragPrev, Vector3 fragCur, Collider col, float r, float step = 0.2f)
        {
            Vector3 relPrev = holePrev - fragPrev;
            Vector3 relCur = holeCur - fragCur;
            float len = Vector3.Distance(relPrev, relCur);
            int samples = Mathf.Max(1, Mathf.CeilToInt(len / Mathf.Max(0.01f, r * step)));
            float r2 = r * r;
            float z = col.bounds.center.z; // the hole is a disc on the gameplay plane
            for (int s = 0; s <= samples; s++)
            {
                Vector3 p = fragCur + Vector3.Lerp(relPrev, relCur, (float)s / samples);
                p.z = z;
                Vector3 c = col.ClosestPoint(p);
                c.z = z;
                if ((c - p).sqrMagnitude <= r2) return true;
            }
            return false;
        }
    }
}
