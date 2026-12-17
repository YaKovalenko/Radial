using UnityEngine;

namespace Radial
{
    /// <summary>
    /// The whole, uncut look of one <see cref="Piece"/>: a single sprite. The cells' renderers stay off until the
    /// first capture in this piece, but their colliders are live from the start, so contact is always checked against
    /// the real cells. On the first capture, in the same step, the whole sprite is hidden and the remaining cells are
    /// shown where they are, so the cut is visible at once. Other pieces stay whole.
    /// </summary>
    public class IntactView : MonoBehaviour
    {
        [SerializeField] Fragment[] fragments;

        Renderer _renderer;
        Renderer[] _views;
        bool _ready, _broken;

        public bool IsIntact => !_broken;
        public Fragment[] Fragments => fragments;
        public Renderer WholeRenderer { get { Prepare(); return _renderer; } }

        public void Setup(Fragment[] pieceCells) => fragments = pieceCells;

        void Awake() => Prepare();

        void Prepare()
        {
            if (_ready) return;
            _ready = true;
            _renderer = GetComponent<Renderer>();
            _views = new Renderer[fragments.Length];
            for (int i = 0; i < fragments.Length; i++)
            {
                fragments[i].Initialize();
                _views[i] = fragments[i].View;
                fragments[i].SetIntactView(this);
            }
            Show(true);
        }

        /// <summary>Called by a cell of this piece when it is captured.</summary>
        public void OnFragmentCaptured()
        {
            if (_broken) return;
            _broken = true;
            Show(false);
        }

        public void ResetState()
        {
            Prepare();
            _broken = false;
            Show(true);
        }

        void Show(bool intact)
        {
            _renderer.enabled = intact;
            for (int i = 0; i < _views.Length; i++) if (_views[i]) _views[i].enabled = !intact;
        }
    }
}
