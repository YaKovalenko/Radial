using UnityEngine;

namespace Radial
{
    /// <summary>
    /// Smallest destructible cell, prepared in the editor (shared mesh and material). Dangerous to the balloon until
    /// captured. On capture the collider is disabled at once; visually the cell starts from where it was part of the
    /// obstacle, is pulled along a short arc toward the hole's CURRENT centre, shrinks and disappears there.
    /// The component is disabled while idle, so the hundreds of resting cells cost nothing per frame.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Fragment : MonoBehaviour
    {
        /// <summary>Captured cells are drawn over the hole's rim and disc while they are pulled in.</summary>
        public const int CapturedSortingOrder = 30;
        const float SwallowDepth = -1.3f; // in front of the hole sprites (they sit at about -0.9)

        public bool IsCaptured { get; private set; }
        public bool IsDangerous => !IsCaptured && gameObject.activeInHierarchy;
        public Collider Collider { get; private set; }
        public Rigidbody Body { get; private set; }
        public Vector3 PrevPosition { get; private set; }
        /// <summary>0 at capture, 1 when the cell has disappeared in the centre.</summary>
        public float SwallowProgress { get; private set; }

        Vector3 _localPos, _localScale;
        Quaternion _localRot;
        bool _initialKinematic;
        bool _initialized;
        Renderer _view;
        int _viewOrder;
        IntactView _intact;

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
            _view = GetComponent<Renderer>();
            if (!_view) _view = GetComponentInChildren<Renderer>(true);
            if (_view) _viewOrder = _view.sortingOrder;
            PrevPosition = transform.position;
            enabled = false; // no per-frame cost while idle: Update only runs during the swallow
        }

        public void SetIntactView(IntactView view) => _intact = view;

        /// <summary>The cell's own renderer (off while its piece is shown whole).</summary>
        public Renderer View { get { Initialize(); return _view; } }

        /// <summary>Name of the authored piece: the parent <see cref="Piece"/> for a cell, otherwise this fragment.</summary>
        public string PieceName => transform.parent && transform.parent.TryGetComponent<Piece>(out var p) ? p.name : name;

        public void StorePosition() => PrevPosition = transform.position;

        public void Capture(Transform hole, GameplayTuning tuning)
        {
            if (IsCaptured) return; // a second overlap never restarts the animation
            IsCaptured = true;
            enabled = true;
            Collider.enabled = false; // harmless from this very moment, even while it is still visible
            if (Body)
            {
                if (!Body.isKinematic) { Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero; }
                Body.isKinematic = true;
                Body.interpolation = RigidbodyInterpolation.None;
            }
            if (_intact) _intact.OnFragmentCaptured(); // same step: whole look off, surviving cells on
            if (_view) { _view.enabled = true; _view.sortingOrder = CapturedSortingOrder; }
            _target = hole;
            _tuning = tuning;
            _offset = transform.position - hole.position;
            _offset.z = 0f;
            _age = 0f;
            SwallowProgress = 0f;
            transform.position = new Vector3(transform.position.x, transform.position.y, SwallowDepth);
        }

        void Update()
        {
            if (!IsCaptured || !_target) return;
            _age += Time.deltaTime;
            float t = Mathf.Clamp01(_age / _tuning.swallowDuration);
            SwallowProgress = t;
            // strong pull to the centre (exponential, forced to zero at the end) + a weaker tangential swirl: short arc
            float pull = Mathf.Exp(-_tuning.pullSpeed * _age) * (1f - t);
            Vector3 o = Quaternion.Euler(0f, 0f, -_tuning.swirlSpeed * _age) * _offset * pull;
            Vector3 c = _target.position; // the CURRENT centre: the cell follows the hole when it changes direction
            transform.position = new Vector3(c.x + o.x, c.y + o.y, SwallowDepth);
            transform.Rotate(0f, 0f, -_tuning.swirlSpeed * Time.deltaTime, Space.World);
            float s = 1f - t;
            transform.localScale = _localScale * (s * (0.35f + 0.65f * s));
            if (t >= 1f) gameObject.SetActive(false);
        }

        /// <summary>Back to the authored state; also cancels a running swallow animation.</summary>
        public void ResetState()
        {
            IsCaptured = false;
            enabled = false;
            _target = null;
            SwallowProgress = 0f;
            gameObject.SetActive(true);
            transform.localPosition = _localPos;
            transform.localRotation = _localRot;
            transform.localScale = _localScale;
            PrevPosition = transform.position;
            Collider.enabled = true;
            if (_view) { _view.sortingOrder = _viewOrder; _view.enabled = !_intact; } // a whole view hides it again
            if (Body)
            {
                Body.isKinematic = false;
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
                Body.isKinematic = _initialKinematic;
            }
        }
    }
}
