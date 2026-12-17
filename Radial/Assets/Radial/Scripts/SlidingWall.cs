using UnityEngine;

namespace Radial
{
    /// <summary>
    /// Side wall with wedge fragments that slides across the corridor and back, changing the free width of the passage.
    /// Inset = travel * (1 - cos(phase + 2π t / period)) / 2: 0 at rest, <see cref="travel"/> at the deepest point.
    /// Captured wedges leave their place empty while the wall keeps moving; Retry restarts from the initial phase.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class SlidingWall : Obstacle
    {
        [Tooltip("-1: wall on the left (moves right), +1: wall on the right (moves left).")]
        [SerializeField] int side = -1;
        [Tooltip("How far the wall moves toward the centre at its deepest point, world units.")]
        [SerializeField] float travel = 1.7f;
        [Min(0.1f)] [SerializeField] float period = 3.2f;
        [Range(0f, 360f)] [SerializeField] float phaseDegrees;

        Rigidbody _body;
        Vector3 _baseLocal;
        float _t;

        public int Side => side;
        public float Period => period;
        public float Elapsed => _t;
        public float Inset => InsetAt(_t);

        public void Setup(int wallSide, float inwardTravel, float movePeriod, float phase)
        {
            side = wallSide;
            travel = inwardTravel;
            period = movePeriod;
            phaseDegrees = phase;
        }

        public float InsetAt(float t) =>
            travel * (0.5f - 0.5f * Mathf.Cos(phaseDegrees * Mathf.Deg2Rad + t * 2f * Mathf.PI / period));

        public Vector3 LocalPositionAt(float t) => _baseLocal + Vector3.right * (-side * InsetAt(t));

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.isKinematic = true;
            _baseLocal = transform.localPosition;
            Apply(true);
        }

        void FixedUpdate()
        {
            if (!Running) return;
            _t += Time.fixedDeltaTime;
            Apply(false);
        }

        void Apply(bool teleport)
        {
            var local = LocalPositionAt(_t);
            var world = transform.parent ? transform.parent.TransformPoint(local) : local;
            if (teleport) { transform.localPosition = local; _body.position = world; }
            else _body.MovePosition(world);
        }

        public override void ResetState()
        {
            base.ResetState();
            _t = 0f;
            Apply(true);
        }
    }
}
