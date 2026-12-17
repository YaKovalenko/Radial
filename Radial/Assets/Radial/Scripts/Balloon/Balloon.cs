using Radial.Radial.Scripts.Config;
using UnityEngine;
using Zenject;

namespace Radial.Radial.Scripts.Balloon
{
    public class Balloon : MonoBehaviour
    {
        [SerializeField] private Rigidbody _body;

        private GameplayTuning _tuning;
        private Vector3 _startPosition;

        public bool Rising { get; set; }
        public Vector3 StartPosition => _startPosition;
        public Vector3 Position => transform.position;

        [Inject]
        public void Construct(GameplayTuning tuning)
        {
            _tuning = tuning;
            _startPosition = transform.position;
        }

        public void ResetToStart()
        {
            Rising = false;
            _body.position = _startPosition;
            transform.position = _startPosition;
        }

        private void FixedUpdate()
        {
            if (!Rising) return;
            _body.MovePosition(_body.position + Vector3.up * (_tuning.riseSpeed * Time.fixedDeltaTime));
        }
    }
}
