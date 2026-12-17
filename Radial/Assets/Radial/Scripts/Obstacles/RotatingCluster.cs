using UnityEngine;

namespace Radial.Radial.Scripts.Obstacles
{
    public class RotatingCluster : TimedObstacle
    {
        [Tooltip("Degrees per second; negative turns clockwise.")]
        [SerializeField] private float _angularSpeed = 45f;
        [Range(0f, 360f)] [SerializeField] private float _phaseDegrees;

        public float CurrentAngle => AngleAt(Elapsed);

        public void Setup(float speed, float phase)
        {
            _angularSpeed = speed;
            _phaseDegrees = phase;
        }

        protected override Pose PoseAt(float t) =>
            InParent(BaseLocal, BaseRotation * Quaternion.Euler(0f, 0f, AngleAt(t)));

        private float AngleAt(float t) => _phaseDegrees + _angularSpeed * t;
    }
}
