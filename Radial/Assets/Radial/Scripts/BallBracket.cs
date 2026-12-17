using UnityEngine;

namespace Radial
{
    /// <summary>
    /// A side bracket (indestructible walls, open toward the centre) holding round balls near its outer side.
    /// When the block enters the working zone (the balloon comes within <see cref="activationDistance"/> below it)
    /// the balls are released one after another, the one nearest the exit first, and a smooth force moves them down
    /// and inward along the sloped floor to the central passage, where the hole can intercept them. Only the balls are
    /// destructible: the hole takes the cells it touches, the rest keeps rolling with its velocity.
    /// </summary>
    public class BallBracket : Obstacle
    {
        [Tooltip("Ordered from the exit: the first is released first.")]
        [SerializeField] Piece[] balls;
        [Tooltip("-1: bracket on the left of the path, +1: on the right.")]
        [SerializeField] int side = -1;

        [Header("Activation")]
        [Tooltip("The balls start moving when the balloon is this far below the bracket, world units.")]
        [SerializeField] float activationDistance = 6.5f;
        [Tooltip("Delay between releasing consecutive balls, seconds.")]
        [SerializeField] float releaseInterval = 0.35f;

        [Header("Motion")]
        [Tooltip("Direction of the push: x toward the centre, y up (negative = down).")]
        [SerializeField] Vector2 pushDirection = new Vector2(1f, -0.35f);
        [Tooltip("Acceleration of the push, units/s².")]
        [SerializeField] float pushAcceleration = 9f;
        [Tooltip("The push stops adding speed above this, units/s.")]
        [SerializeField] float maxPushSpeed = 3.2f;
        [Tooltip("A ball that fell this far below its start can no longer reach the balloon and is switched off.")]
        [SerializeField] float despawnDrop = 30f;

        float _activeTime = -1f;
        float[] _startY;

        public Piece[] Balls => balls;
        public int Side => side;
        public bool IsActivated => _activeTime >= 0f;
        public float ActivationDistance => activationDistance;
        public float ReleaseInterval => releaseInterval;

        public void Setup(Piece[] orderedBalls, int bracketSide)
        {
            balls = orderedBalls;
            side = bracketSide;
        }

        void Awake() => RecordStart();

        void RecordStart()
        {
            if (_startY == null || _startY.Length != balls.Length) _startY = new float[balls.Length];
            for (int i = 0; i < balls.Length; i++) _startY[i] = balls[i].transform.position.y;
        }

        public bool IsReleased(int i) => _activeTime >= i * releaseInterval;

        public override void OnBalloonHeight(float y)
        {
            if (Running && _activeTime < 0f && y >= transform.position.y - activationDistance) _activeTime = 0f;
        }

        void FixedUpdate()
        {
            if (!Running || _activeTime < 0f) return;
            _activeTime += Time.fixedDeltaTime;
            Vector3 dir = new Vector3(-side * pushDirection.x, pushDirection.y, 0f).normalized;
            for (int i = 0; i < balls.Length; i++)
            {
                var b = balls[i];
                if (!IsReleased(i) || !b.IsDangerous) continue;
                var rb = b.Body;
                if (rb.isKinematic) { rb.isKinematic = false; rb.WakeUp(); }
                if (Vector3.Dot(rb.linearVelocity, dir) < maxPushSpeed) rb.AddForce(dir * pushAcceleration, ForceMode.Acceleration);
                if (b.transform.position.y < _startY[i] - despawnDrop) b.gameObject.SetActive(false);
            }
        }

        public override void ResetState()
        {
            base.ResetState(); // balls (pose, kinematic, zero velocity) are reset by the level before this
            _activeTime = -1f;
            RecordStart();
        }
    }
}
