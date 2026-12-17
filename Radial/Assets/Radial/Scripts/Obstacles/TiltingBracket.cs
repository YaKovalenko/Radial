using Radial.Radial.Scripts.Destruction;
using UnityEngine;

namespace Radial.Radial.Scripts.Obstacles
{
    public class TiltingBracket : TimedObstacle
    {
        [SerializeField] private Piece _sphere;
        [Tooltip("Where the _sphere rests, in the frame's local space (set by the builder).")]
        [SerializeField] private Vector3 _sphereInFrame;
        [Tooltip("-1: bracket on the left of the path, +1: on the right.")]
        [SerializeField] private int _side = -1;
        [Tooltip("Mean slope of the floor toward the inner lip, degrees. Keep above the amplitude so the _sphere never rolls out by itself.")]
        [SerializeField] private float _tiltBase = 8f;
        [SerializeField] private float _tiltAmplitude = 5f;
        [Min(0.1f)] [SerializeField] private float _tiltPeriod = 2.6f;
        [Range(0f, 360f)] [SerializeField] private float _phaseDegrees;

        public Piece Sphere => _sphere;
        public Transform Frame => Body.transform;
        public int Side => _side;
        public float CurrentTilt => TiltAt(Elapsed);
        public Vector3 SphereRestWorld => Frame.TransformPoint(_sphereInFrame);

        public void Setup(Rigidbody frameBody, Piece restingSphere, Vector3 restInFrame, int bracketSide)
        {
            SetBody(frameBody);
            _sphere = restingSphere;
            _sphereInFrame = restInFrame;
            _side = bracketSide;
        }

        public float TiltAt(float t) => _tiltBase + _tiltAmplitude * Mathf.Sin(Oscillation.Phase(_phaseDegrees, t, _tiltPeriod));

        public override void SetRunning(bool running)
        {
            base.SetRunning(running);
            if (running) _sphere.Release();
        }

        protected override Pose PoseAt(float t) =>
            InParent(BaseLocal, BaseRotation * Quaternion.Euler(0f, 0f, _side * TiltAt(t)));

        protected override void OnTeleported()
        {
            var rest = SphereRestWorld;
            _sphere.transform.position = rest;
            _sphere.Body.position = rest;
        }
    }
}
