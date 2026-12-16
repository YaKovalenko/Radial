using UnityEngine;

namespace Radial
{
    /// <summary>
    /// Smallest destructible piece. Dangerous to the balloon until captured by the vortex;
    /// once captured it stops colliding, gets pulled into the vortex centre, shrinks and disappears.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Fragment : MonoBehaviour, IResettable
    {
        [SerializeField] float pullDuration = 0.25f;

        public bool IsCaptured { get; private set; }
        public bool IsDangerous => !IsCaptured && gameObject.activeInHierarchy;
        public Collider Collider { get; private set; }
        public Rigidbody Body { get; private set; }

        Vector3 _localPos, _localScale;
        Quaternion _localRot;
        bool _initialKinematic;
        Transform _pullTarget;
        Vector3 _pullStart;
        float _pullT;

        void Awake()
        {
            Collider = GetComponent<Collider>();
            Body = GetComponent<Rigidbody>();
            _localPos = transform.localPosition;
            _localRot = transform.localRotation;
            _localScale = transform.localScale;
            if (Body) _initialKinematic = Body.isKinematic;
        }

        public void Capture(Transform vortex)
        {
            if (IsCaptured) return;
            IsCaptured = true;
            Collider.enabled = false;
            if (Body)
            {
                if (!Body.isKinematic) { Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero; }
                Body.isKinematic = true;
            }
            _pullTarget = vortex;
            _pullStart = transform.position;
            _pullT = 0f;
        }

        void Update()
        {
            if (!IsCaptured) return;
            _pullT += Time.deltaTime / pullDuration;
            float k = Mathf.Clamp01(_pullT);
            Vector3 target = _pullTarget ? _pullTarget.position : _pullStart;
            transform.position = Vector3.Lerp(_pullStart, target, k * k);
            transform.localScale = _localScale * (1f - k);
            transform.Rotate(0f, 0f, -720f * Time.deltaTime, Space.World);
            if (k >= 1f) gameObject.SetActive(false);
        }

        public void ResetState()
        {
            IsCaptured = false;
            _pullTarget = null;
            gameObject.SetActive(true);
            transform.localPosition = _localPos;
            transform.localRotation = _localRot;
            transform.localScale = _localScale;
            Collider.enabled = true;
            if (Body)
            {
                Body.isKinematic = false; // velocities can only be written on dynamic bodies
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
                Body.isKinematic = _initialKinematic;
            }
        }
    }
}
