using UnityEngine;

namespace Radial
{
    /// <summary>
    /// A U-shaped container of breakable beams holding several balls.
    /// Balls are kinematic while the attempt is not running (identical start every attempt) and become
    /// ordinary rigidbodies when it starts: they rest on the container's bottom and fall under gravity
    /// as soon as the hole swallows the pieces holding them. A falling ball stays dangerous until captured.
    /// </summary>
    public class BallContainer : Obstacle
    {
        [SerializeField] Fragment[] balls;
        [Tooltip("A ball that fell this far below its start can no longer reach the balloon and is switched off.")]
        [SerializeField] float despawnDrop = 30f;

        float[] _startY;

        public Fragment[] Balls => balls;

        public void Setup(Fragment[] ballFragments) => balls = ballFragments;

        void Awake() => RecordStart();

        void RecordStart()
        {
            if (_startY == null || _startY.Length != balls.Length) _startY = new float[balls.Length];
            for (int i = 0; i < balls.Length; i++) _startY[i] = balls[i].transform.position.y;
        }

        public override void SetRunning(bool running)
        {
            base.SetRunning(running);
            if (!running) return; // on a result the world is frozen by the time scale; Retry restores kinematic balls
            for (int i = 0; i < balls.Length; i++)
            {
                var b = balls[i];
                if (b.IsCaptured || !b.gameObject.activeSelf) continue;
                b.Body.isKinematic = false;
                b.Body.WakeUp();
            }
        }

        void FixedUpdate()
        {
            if (!Running) return;
            for (int i = 0; i < balls.Length; i++)
            {
                var b = balls[i];
                if (!b.IsCaptured && b.gameObject.activeSelf && b.transform.position.y < _startY[i] - despawnDrop)
                    b.gameObject.SetActive(false);
            }
        }

        public override void ResetState()
        {
            base.ResetState(); // fragments (balls back in place, kinematic again) are reset by the level before this
            RecordStart();
        }
    }
}
