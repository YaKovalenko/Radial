using UnityEngine;

namespace Radial
{
    /// <summary>
    /// The whole, uncut look of a group of fragments that move together: one mesh baked in the editor from their
    /// views (one draw call; the mesh asset is shared by every instance of the obstacle prefab).
    /// Until the first capture only this mesh is drawn; on the first capture the group switches to the separate
    /// fragment views. Colliders are always the fragments' own, so the switch never changes what the balloon hits.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public class IntactView : MonoBehaviour
    {
        [SerializeField] Fragment[] fragments;

        Renderer _renderer;
        SpriteRenderer[] _views;
        bool _ready, _broken;

        public bool IsIntact => !_broken;
        public Fragment[] Fragments => fragments;

        public void Setup(Fragment[] groupFragments) => fragments = groupFragments;

        void Awake() => Prepare();

        void Prepare()
        {
            if (_ready) return;
            _ready = true;
            _renderer = GetComponent<MeshRenderer>();
            _views = new SpriteRenderer[fragments.Length];
            for (int i = 0; i < fragments.Length; i++)
            {
                _views[i] = fragments[i].GetComponentInChildren<SpriteRenderer>(true);
                fragments[i].SetIntactView(this);
            }
            Show(true);
        }

        /// <summary>Called by a fragment of the group when it is captured: from now on the pieces are drawn separately.</summary>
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
