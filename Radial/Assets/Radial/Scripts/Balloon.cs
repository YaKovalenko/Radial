using System.Collections.Generic;
using UnityEngine;
using Zenject;

namespace Radial
{
    /// <summary>
    /// Rises while <see cref="Rising"/>. Only reports what it touched during physics; the game loop decides the result
    /// after the capture pass of the same frame (see <see cref="GameLoop.LateTick"/>).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Balloon : MonoBehaviour
    {
        readonly List<Fragment> _contacts = new List<Fragment>(16);

        GameplayTuning _tuning;
        Rigidbody _body;
        Vector3 _startPos;

        public bool Rising { get; set; }
        public bool TouchedFinish { get; private set; }
        public IReadOnlyList<Fragment> Contacts => _contacts;
        public Vector3 StartPosition => _startPos;

        [Inject]
        public void Construct(GameplayTuning tuning)
        {
            _tuning = tuning;
            _body = GetComponent<Rigidbody>();
            _body.isKinematic = true;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _startPos = transform.position;
        }

        void FixedUpdate()
        {
            if (!Rising) return;
            _body.MovePosition(_body.position + Vector3.up * (_tuning.riseSpeed * Time.fixedDeltaTime));
        }

        void OnTriggerEnter(Collider other) => Record(other);
        void OnTriggerStay(Collider other) => Record(other);

        void Record(Collider other)
        {
            if (!Rising) return;
            if (other.TryGetComponent<FinishLine>(out _)) { TouchedFinish = true; return; }
            if (other.TryGetComponent<Fragment>(out var f) && !_contacts.Contains(f)) _contacts.Add(f);
        }

        public void ClearContacts()
        {
            _contacts.Clear();
            TouchedFinish = false;
        }

        public void ResetToStart()
        {
            Rising = false;
            ClearContacts();
            _body.position = _startPos;
            transform.position = _startPos;
        }
    }
}
