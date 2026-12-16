using UnityEngine;

namespace Radial
{
    /// <summary>
    /// A figure of fragments turning around its centre at a constant speed, so different pieces sweep the
    /// balloon's path over time. Angle = phase + speed * t; t advances only while running and restarts on Retry.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class RotatingCluster : Obstacle
    {
        [Tooltip("Degrees per second; negative turns clockwise.")]
        [SerializeField] float angularSpeed = 45f;
        [Range(0f, 360f)] [SerializeField] float phaseDegrees;

        Rigidbody _body;
        Quaternion _baseRot;
        float _t;

        public float CurrentAngle => phaseDegrees + angularSpeed * _t;

        public void Setup(float speed, float phase)
        {
            angularSpeed = speed;
            phaseDegrees = phase;
        }

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.isKinematic = true;
            _baseRot = transform.localRotation;
            Apply(true);
        }

        Quaternion Rotation()
        {
            var local = _baseRot * Quaternion.Euler(0f, 0f, CurrentAngle);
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
            var rot = Rotation();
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
