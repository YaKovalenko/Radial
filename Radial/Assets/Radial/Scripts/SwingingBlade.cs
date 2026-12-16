using UnityEngine;

namespace Radial
{
    /// <summary>
    /// A blade hinged at the side wall that swings between lying flat across the corridor and standing up
    /// along the wall, so the free width of the passage changes over time.
    /// Angle = centre + amplitude * sin(phase + 2π t / period); t only advances while the obstacle is running,
    /// and Retry restarts it from the initial phase.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class SwingingBlade : Obstacle
    {
        [SerializeField] float centreAngle = 45f;
        [SerializeField] float amplitude = 45f;
        [SerializeField] float period = 3f;
        [Range(0f, 360f)] [SerializeField] float phaseDegrees;
        [Tooltip("+1: hinge on the left wall, blade points right. -1: hinge on the right wall.")]
        [SerializeField] int side = 1;

        Rigidbody _body;
        Quaternion _baseRot;
        float _t;

        public float Elapsed => _t;
        public float CurrentAngle => AngleAt(_t);

        public void Setup(int hingeSide, float phase, float swingPeriod)
        {
            side = hingeSide;
            phaseDegrees = phase;
            period = swingPeriod;
        }

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.isKinematic = true;
            _baseRot = transform.localRotation;
            Apply(true);
        }

        float AngleAt(float t) =>
            centreAngle + amplitude * Mathf.Sin(phaseDegrees * Mathf.Deg2Rad + t * 2f * Mathf.PI / period);

        Quaternion RotationAt(float t)
        {
            var local = _baseRot * Quaternion.Euler(0f, 0f, side * AngleAt(t));
            return transform.parent ? transform.parent.rotation * local : local;
        }

        void FixedUpdate()
        {
            if (!Running) return;
            _t += Time.fixedDeltaTime;
            Apply(false);
        }

        void Apply(bool teleport)
        {
            var rot = RotationAt(_t);
            if (teleport) { transform.rotation = rot; _body.rotation = rot; }
            else _body.MoveRotation(rot);
        }

        public override void ResetState()
        {
            base.ResetState();
            _t = 0f;
            Apply(true);
        }
    }
}
