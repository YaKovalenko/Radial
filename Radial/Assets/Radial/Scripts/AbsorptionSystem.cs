using UnityEngine;

namespace Radial
{
    /// <summary>
    /// Decides which cells the hole captures this frame: a swept test along the hole's actual path since the previous
    /// frame, in each cell's own moving frame, against the exact collider shape. Every cell whose collider comes within
    /// the capture radius of that path is taken — none farther — so a fast swipe leaves a continuous channel with a
    /// crisp edge. No allocations per frame: fixed hit buffer, prepared cells, no LINQ.
    /// </summary>
    public class AbsorptionSystem
    {
        // a wide one-frame swipe over a tile wall touches hundreds of cells: the buffer must never truncate the query
        const int MaxHits = 2048;
        // broad phase padding for cells that moved this frame (sliding walls, swinging blades, rolling balls)
        const float MotionPad = 1.5f;
        const int ProjectionIterations = 12;

        readonly GameplayTuning _tuning;
        readonly VortexView _view;
        readonly Level _level;
        readonly Collider[] _hits = new Collider[MaxHits];

        Vector3 _prev;
        bool _hasPrev;

        public AbsorptionSystem(GameplayTuning tuning, VortexView view, Level level)
        {
            _tuning = tuning;
            _view = view;
            _level = level;
        }

        public int LastCaptureCount { get; private set; }
        /// <summary>Candidates returned by the broad phase in the last pass (diagnostics).</summary>
        public int LastCandidateCount { get; private set; }

        public void Reset()
        {
            _hasPrev = false;
            LastCaptureCount = 0;
            StorePositions();
        }

        /// <returns>Number of cells captured this frame.</returns>
        public int Capture()
        {
            Vector3 cur = _view.Position;
            Vector3 prev = _hasPrev ? _prev : cur;
            float r = _tuning.captureRadius;
            int n = Physics.OverlapCapsuleNonAlloc(prev, cur, r + MotionPad, _hits, ~0, QueryTriggerInteraction.Ignore);
            LastCandidateCount = n;
            int captured = 0;
            for (int i = 0; i < n; i++)
            {
                if (!_hits[i].TryGetComponent<Fragment>(out var f) || f.IsCaptured) continue;
                if (SweptHit(prev, cur, f.PrevPosition, f.transform.position, f.Collider, r))
                {
                    f.Capture(_view.transform, _tuning);
                    captured++;
                }
            }
            LastCaptureCount = captured;
            return captured;
        }

        /// <summary>Remember this frame's hole and cell positions for the next swept test.</summary>
        public void StorePositions()
        {
            var fragments = _level.Fragments;
            for (int i = 0; i < fragments.Count; i++) fragments[i].StorePosition();
            _prev = _view.Position;
            _hasPrev = true;
        }

        /// <summary>
        /// Did the hole (radius r) touch the collider at any moment between the frames?
        /// Relative to the cell the hole moves along the segment (holePrev - fragPrev) → (holeCur - fragCur), so a cell
        /// moving with the hole is not over-captured and one moving against it is not skipped. The exact distance between
        /// that segment and the (convex) collider is found by alternating projections: closest point on the segment,
        /// closest point on the collider, repeat — no sampling, so nothing between samples can be missed.
        /// </summary>
        public static bool SweptHit(Vector3 holePrev, Vector3 holeCur, Vector3 fragPrev, Vector3 fragCur, Collider col, float r, float unusedStep = 0f)
        {
            float z = col.bounds.center.z; // the hole is a disc on the gameplay plane
            Vector3 a = fragCur + (holePrev - fragPrev); a.z = z;
            Vector3 b = fragCur + (holeCur - fragCur); b.z = z;
            float r2 = r * r;
            Vector3 p = ClosestOnSegment(a, b, col.bounds.center);
            for (int k = 0; k < ProjectionIterations; k++)
            {
                Vector3 q = col.ClosestPoint(p);
                q.z = z;
                if ((q - p).sqrMagnitude <= r2) return true;
                Vector3 np = ClosestOnSegment(a, b, q);
                if ((np - p).sqrMagnitude < 1e-10f) break; // converged: this is the closest pair
                p = np;
            }
            return false;
        }

        static Vector3 ClosestOnSegment(Vector3 a, Vector3 b, Vector3 p)
        {
            Vector3 ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 1e-12f) return a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / len2);
            return a + ab * t;
        }
    }
}
