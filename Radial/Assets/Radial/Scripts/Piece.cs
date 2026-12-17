using UnityEngine;

namespace Radial
{
    /// <summary>
    /// An authored shape (tile, ball, beam, wedge…) cut in the editor into small cells, each its own
    /// <see cref="Fragment"/> with its own collider. The hole takes only the cells it touches; the rest keeps its place
    /// and stays dangerous. A loose piece (ball, sphere) is one rigidbody made of its cells' colliders: taking cells
    /// changes its shape but never resets its velocity.
    /// </summary>
    public class Piece : MonoBehaviour
    {
        [SerializeField] Fragment[] cells;

        Rigidbody _body;
        Vector3 _localPos;
        Quaternion _localRot;
        bool _initialKinematic, _ready;

        public Fragment[] Cells => cells;
        public Rigidbody Body { get { Initialize(); return _body; } }

        public void Setup(Fragment[] pieceCells) => cells = pieceCells;

        void Awake() => Initialize();

        public void Initialize()
        {
            if (_ready) return;
            _ready = true;
            _body = GetComponent<Rigidbody>();
            _localPos = transform.localPosition;
            _localRot = transform.localRotation;
            if (_body) _initialKinematic = _body.isKinematic;
        }

        /// <summary>Number of cells already taken by the hole.</summary>
        public int CapturedCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < cells.Length; i++) if (cells[i].IsCaptured) n++;
                return n;
            }
        }

        public bool IsBitten => CapturedCount > 0;

        /// <summary>Something of it is left that can still hit the balloon.</summary>
        public bool IsDangerous
        {
            get
            {
                if (!gameObject.activeInHierarchy) return false;
                for (int i = 0; i < cells.Length; i++) if (!cells[i].IsCaptured) return true;
                return false;
            }
        }

        /// <summary>Back to the authored pose, at rest. Cells are reset by the level before this.</summary>
        public void ResetState()
        {
            Initialize();
            gameObject.SetActive(true);
            transform.localPosition = _localPos;
            transform.localRotation = _localRot;
            if (!_body) return;
            _body.isKinematic = false; // velocities can only be written on dynamic bodies
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.isKinematic = _initialKinematic;
            _body.position = transform.position;
            _body.rotation = transform.rotation;
        }
    }
}
