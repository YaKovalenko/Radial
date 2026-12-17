using Radial.Radial.Scripts.Core;
using UnityEngine;

namespace Radial.Radial.Scripts.Destruction
{
    public class LooseBody : MonoBehaviour
    {
        [SerializeField] private Rigidbody _body;

        private bool _initialKinematic;
        private float _releaseY;

        public Rigidbody Body => _body;
        public bool IsReleased { get; private set; }

        public void Setup(Rigidbody looseBody) => _body = looseBody;

        public void Release()
        {
            if (IsReleased) return;
            IsReleased = true;
            _releaseY = transform.position.y;
            _body.isKinematic = false;
            _body.WakeUp();
            enabled = true;
        }

        public void ResetBody()
        {
            IsReleased = false;
            enabled = false;
            _body.isKinematic = false;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.isKinematic = _initialKinematic;
            _body.position = transform.position;
            _body.rotation = transform.rotation;
        }

        private void Awake()
        {
            _initialKinematic = _body.isKinematic;
            enabled = false;
        }

        private void FixedUpdate()
        {
            if (transform.position.y < _releaseY - GameplayConstants.DespawnDrop) gameObject.SetActive(false);
        }
    }
}
