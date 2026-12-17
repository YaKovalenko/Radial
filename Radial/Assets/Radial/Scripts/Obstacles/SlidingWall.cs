using UnityEngine;

namespace Radial.Radial.Scripts.Obstacles
{
    public class SlidingWall : TimedObstacle
    {
        [Tooltip("-1: wall on the left (moves right), +1: wall on the right (moves left).")]
        [SerializeField] private int _side = -1;
        [Tooltip("How far the wall moves toward the centre at its deepest point, world units.")]
        [SerializeField] private float _travel = 1.7f;
        [Min(0.1f)] [SerializeField] private float _period = 3.2f;
        [Range(0f, 360f)] [SerializeField] private float _phaseDegrees;

        public int Side => _side;
        public float Period => _period;
        public float Inset => InsetAt(Elapsed);

        public void Setup(int wallSide, float inwardTravel, float movePeriod, float phase)
        {
            _side = wallSide;
            _travel = inwardTravel;
            _period = movePeriod;
            _phaseDegrees = phase;
        }

        public float InsetAt(float t) => _travel * (0.5f - 0.5f * Mathf.Cos(Oscillation.Phase(_phaseDegrees, t, _period)));

        public Vector3 LocalPositionAt(float t) => BaseLocal + Vector3.right * (-_side * InsetAt(t));

        protected override Pose PoseAt(float t) => InParent(LocalPositionAt(t), BaseRotation);
    }
}
