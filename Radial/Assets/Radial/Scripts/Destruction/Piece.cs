using UnityEngine;

namespace Radial.Radial.Scripts.Destruction
{
    public class Piece : MonoBehaviour
    {
        [SerializeField] private Fragment[] _cells;
        [SerializeField] private IntactView _whole;
        [SerializeField] private LooseBody _loose;

        private Vector3 _localPosition;
        private Quaternion _localRotation;
        private bool _broken;

        public Fragment[] Cells => _cells;
        public IntactView Whole => _whole;
        public bool IsLoose => _loose;
        public Rigidbody Body => _loose.Body;
        public bool IsIntact => !_broken;
        public bool IsReleased => IsLoose && _loose.IsReleased;
        public bool IsBitten => CapturedCount > 0;

        public int CapturedCount
        {
            get
            {
                int count = 0;
                foreach (var cell in _cells)
                    if (cell.IsCaptured) count++;
                return count;
            }
        }

        public bool IsDangerous
        {
            get
            {
                if (!gameObject.activeInHierarchy) return false;
                foreach (var cell in _cells)
                    if (!cell.IsCaptured) return true;
                return false;
            }
        }

        public void Setup(Fragment[] pieceCells, IntactView wholeView, LooseBody looseBody)
        {
            _cells = pieceCells;
            _whole = wholeView;
            _loose = looseBody;
        }

        public void Initialize()
        {
            _localPosition = transform.localPosition;
            _localRotation = transform.localRotation;
            foreach (var cell in _cells) cell.Initialize(this);
            _whole.Show(true, _cells);
        }

        public void Release()
        {
            if (IsLoose && IsDangerous) _loose.Release();
        }

        public void ResetState()
        {
            foreach (var cell in _cells) cell.ResetState();
            gameObject.SetActive(true);
            transform.localPosition = _localPosition;
            transform.localRotation = _localRotation;
            _broken = false;
            _whole.Show(true, _cells);
            if (IsLoose) _loose.ResetBody();
        }

        internal void OnCellCaptured()
        {
            if (_broken) return;
            _broken = true;
            _whole.Show(false, _cells);
        }
    }
}
