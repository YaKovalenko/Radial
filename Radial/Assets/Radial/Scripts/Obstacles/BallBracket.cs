using Radial.Radial.Scripts.Destruction;
using UnityEngine;

namespace Radial.Radial.Scripts.Obstacles
{
    public class BallBracket : Obstacle, IZoneActivated
    {
        [Tooltip("Ordered from the exit: the first is released first.")]
        [SerializeField] private Piece[] _balls;
        [Tooltip("-1: bracket on the left of the path, +1: on the right.")]
        [SerializeField] private int _side = -1;
        [Header("Activation")]
        [Tooltip("The _balls start moving when the balloon is this far below the bracket, world units.")]
        [SerializeField] private float _activationDistance = 6.5f;
        [Tooltip("Delay between releasing consecutive _balls, seconds.")]
        [SerializeField] private float _releaseInterval = 0.35f;
        [Header("Motion")]
        [Tooltip("Direction of the push: x toward the centre, y up (negative = down).")]
        [SerializeField] private Vector2 _pushDirection = new Vector2(1f, -0.35f);
        [Tooltip("Acceleration of the push, units/s².")]
        [SerializeField] private float _pushAcceleration = 9f;
        [Tooltip("The push stops adding speed above this, units/s.")]
        [SerializeField] private float _maxPushSpeed = 3.2f;

        private float _activeTime = -1f;

        public Piece[] Balls => _balls;
        public int Side => _side;
        public bool IsActivated => _activeTime >= 0f;
        public float ActivationDistance => _activationDistance;
        public float ReleaseInterval => _releaseInterval;

        private Vector3 PushDirection => new Vector3(-_side * _pushDirection.x, _pushDirection.y, 0f).normalized;

        public void Setup(Piece[] orderedBalls, int bracketSide)
        {
            _balls = orderedBalls;
            _side = bracketSide;
        }

        public bool IsReleased(int index) => _activeTime >= index * _releaseInterval;

        public void OnBalloonHeight(float y)
        {
            if (Running && !IsActivated && y >= transform.position.y - _activationDistance) _activeTime = 0f;
        }

        public override void ResetState()
        {
            base.ResetState();
            _activeTime = -1f;
        }

        private void FixedUpdate()
        {
            if (!Running || !IsActivated) return;
            _activeTime += Time.fixedDeltaTime;
            var direction = PushDirection;
            for (int i = 0; i < _balls.Length; i++)
                if (IsReleased(i) && _balls[i].IsDangerous) Push(_balls[i], direction);
        }

        private void Push(Piece ball, Vector3 direction)
        {
            ball.Release();
            var body = ball.Body;
            if (Vector3.Dot(body.linearVelocity, direction) < _maxPushSpeed)
                body.AddForce(direction * _pushAcceleration, ForceMode.Acceleration);
        }
    }
}
