using UnityEngine;

namespace Radial.Radial.Scripts.Obstacles
{
    public abstract class TimedObstacle : Obstacle
    {
        [SerializeField] private Rigidbody _body;

        private Vector3 _baseLocal;
        private Quaternion _baseRotation;

        public float Elapsed { get; private set; }
        protected Rigidbody Body => _body;
        protected Vector3 BaseLocal => _baseLocal;
        protected Quaternion BaseRotation => _baseRotation;

        public void SetBody(Rigidbody movingBody) => _body = movingBody;

        public override void ResetState()
        {
            base.ResetState();
            Elapsed = 0f;
            Teleport();
        }

        protected abstract Pose PoseAt(float t);

        protected virtual void OnTeleported()
        {
        }

        protected Pose InParent(Vector3 localPosition, Quaternion localRotation)
        {
            var parent = _body.transform.parent;
            return new Pose(parent.TransformPoint(localPosition), parent.rotation * localRotation);
        }

        private void Awake()
        {
            _body.isKinematic = true;
            _baseLocal = _body.transform.localPosition;
            _baseRotation = _body.transform.localRotation;
            Teleport();
        }

        private void FixedUpdate()
        {
            if (!Running) return;
            Elapsed += Time.fixedDeltaTime;
            var pose = PoseAt(Elapsed);
            _body.MovePosition(pose.position);
            _body.MoveRotation(pose.rotation);
        }

        private void Teleport()
        {
            var pose = PoseAt(Elapsed);
            _body.transform.SetPositionAndRotation(pose.position, pose.rotation);
            _body.position = pose.position;
            _body.rotation = pose.rotation;
            OnTeleported();
        }
    }
}
