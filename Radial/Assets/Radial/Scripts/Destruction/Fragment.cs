using UnityEngine;

namespace Radial.Radial.Scripts.Destruction
{
    public class Fragment : MonoBehaviour
    {
        [SerializeField] private Collider _cellCollider;
        [SerializeField] private Renderer _view;
        [SerializeField] private bool _canMove;

        private Vector3 _localPosition;
        private Vector3 _localScale;
        private Quaternion _localRotation;
        private int _viewOrder;

        public bool IsCaptured { get; private set; }
        public bool IsDangerous => !IsCaptured && gameObject.activeInHierarchy;
        public Collider Collider => _cellCollider;
        public Renderer View => _view;
        public Vector3 PrevPosition { get; private set; }
        public float SwallowProgress { get; internal set; }
        public bool CanMove => _canMove;
        public Piece Piece { get; private set; }
        public Vector3 BaseScale => _localScale;
        public string PieceName => Piece.name;

        public void Setup(Collider cell, Renderer cellView, bool movable)
        {
            _canMove = movable;
            _cellCollider = cell;
            _view = cellView;
        }

        public void Initialize(Piece owner)
        {
            Piece = owner;
            _localPosition = transform.localPosition;
            _localRotation = transform.localRotation;
            _localScale = transform.localScale;
            _viewOrder = _view.sortingOrder;
            PrevPosition = transform.position;
        }

        public void StorePosition() => PrevPosition = transform.position;

        public void Capture()
        {
            if (IsCaptured) return;
            IsCaptured = true;
            _cellCollider.enabled = false;
            Piece.OnCellCaptured();
        }

        public void ResetState()
        {
            IsCaptured = false;
            SwallowProgress = 0f;
            gameObject.SetActive(true);
            RestorePose();
            _cellCollider.enabled = true;
            _view.sortingOrder = _viewOrder;
            PrevPosition = transform.position;
        }

        internal void SetViewVisible(bool visible) => _view.enabled = visible;

        private void RestorePose()
        {
            transform.localPosition = _localPosition;
            transform.localRotation = _localRotation;
            transform.localScale = _localScale;
        }
    }
}
