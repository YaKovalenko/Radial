using UnityEngine;

namespace Radial.Radial.Scripts.Obstacles
{
    public class SwingingBlade : TimedObstacle
    {
        [SerializeField] private float _centreAngle = 45f;
        [SerializeField] private float _amplitude = 45f;
        [SerializeField] private float _period = 3f;
        [Range(0f, 360f)] [SerializeField] private float _phaseDegrees;
        [Tooltip("+1: hinge on the left wall, blade points right. -1: hinge on the right wall.")]
        [SerializeField] private int _side = 1;

        public float CurrentAngle => AngleAt(Elapsed);

        public void Setup(int hingeSide, float phase, float swingPeriod)
        {
            _side = hingeSide;
            _phaseDegrees = phase;
            _period = swingPeriod;
        }

        protected override Pose PoseAt(float t) =>
            InParent(BaseLocal, BaseRotation * Quaternion.Euler(0f, 0f, _side * AngleAt(t)));

        private float AngleAt(float t) => _centreAngle + _amplitude * Mathf.Sin(Oscillation.Phase(_phaseDegrees, t, _period));
    }
}
