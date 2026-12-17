using UnityEngine;

namespace Radial
{
    /// <summary>
    /// Smallest destructible piece, prepared in the prefab (shared mesh and material).
    /// Dangerous to the balloon until captured. On capture the collider is disabled immediately; visually the piece is
    /// pulled toward the hole's current position, swirls, shrinks and disappears in the centre.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Fragment : MonoBehaviour
    {
        public bool IsCaptured { get; private set; }
        public bool IsDangerous => !IsCaptured && gameObject.activeInHierarchy;
        public Collider Collider { get; private set; }
        public Rigidbody Body { get; private set; }
        public Vector3 PrevPosition { get; private set; }

        Vector3 _localPos, _localScale;
        Quaternion _localRot;
        bool _initialKinematic;
        bool _initialized;
        IntactView _intact; // whole-model view of this fragment's group, until the first capture in the group
        SpriteRenderer _view; // flat front view; follows the transform, the collider stays the source of truth
        int _viewOrder;

        /// <summary>Swallowed pieces are drawn over the hole so they stay readable while they are pulled in.</summary>
        public const int CapturedSortingOrder = 30;

        Transform _target;
        GameplayTuning _tuning;
        Vector3 _offset; // from the hole centre at the moment of capture
        float _age;

        void Awake() => Initialize();

        /// <summary>Records the authored pose. Safe to call more than once.</summary>
        public void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            Collider = GetComponent<Collider>();
            Body = GetComponent<Rigidbody>();
            _localPos = transform.localPosition;
            _localRot = transform.localRotation;
            _localScale = transform.localScale;
            if (Body) _initialKinematic = Body.isKinematic;
            _view = GetComponentInChildren<SpriteRenderer>(true);
            if (_view) _viewOrder = _view.sortingOrder;
            PrevPosition = transform.position;
        }

        public void SetIntactView(IntactView view) => _intact = view;

        /// <summary>Flat front view (null for pieces without one).</summary>
        public SpriteRenderer View => _view;
        /// <summary>Round silhouette (sphere collider): breaks into chips inside the circle only.</summary>
        public bool IsRound => Collider is SphereCollider;

        public void StorePosition() => PrevPosition = transform.position;

        public void Capture(Transform hole, GameplayTuning tuning)
        {
            if (IsCaptured) return;
            IsCaptured = true;
            Collider.enabled = false; // harmless from this very moment, even while the swallow is still visible
            if (Body)
            {
                if (!Body.isKinematic) { Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero; }
                Body.isKinematic = true;
                Body.interpolation = RigidbodyInterpolation.None;
            }
            if (_intact) _intact.OnFragmentCaptured(); // switch the group to separate pieces before this one is drawn on top
            if (_view) _view.sortingOrder = CapturedSortingOrder;
            _target = hole;
            _tuning = tuning;
            _offset = transform.position - hole.position;
            _offset.z = 0f;
            _age = 0f;
        }

        void Update()
        {
            if (!IsCaptured || !_target) return;
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / _tuning.swallowDuration);
            // pull: exponential approach, forced to zero at the end of the duration
            float pull = Mathf.Exp(-_tuning.pullSpeed * _age) * (1f - t);
            Vector3 o = Quaternion.Euler(0f, 0f, -_tuning.swirlSpeed * _age) * _offset * pull;
            Vector3 c = _target.position;
            // in front of the hole sprite, so the swallowed bits stay readable inside the rim
            transform.position = new Vector3(c.x + o.x, c.y + o.y, Mathf.Lerp(0f, -1.3f, Mathf.Min(1f, t * 4f)));
            transform.Rotate(0f, 0f, -_tuning.swirlSpeed * Time.deltaTime, Space.World);
            float s = 1f - t;
            transform.localScale = _localScale * (s * (0.35f + 0.65f * s));
            if (t >= 1f) gameObject.SetActive(false);
        }

        /// <summary>Back to the authored state; also cancels a running swallow animation.</summary>
        public void ResetState()
        {
            IsCaptured = false;
            _target = null;
            gameObject.SetActive(true);
            transform.localPosition = _localPos;
            transform.localRotation = _localRot;
            transform.localScale = _localScale;
            PrevPosition = transform.position;
            Collider.enabled = true;
            if (_view) _view.sortingOrder = _viewOrder;
            if (_view) _view.enabled = true; // a burst hid it; a whole-model view hides it again right after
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
