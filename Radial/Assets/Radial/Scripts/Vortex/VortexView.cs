using Radial.Radial.Scripts.Config;
using UnityEngine;
using Zenject;

namespace Radial.Radial.Scripts.Vortex
{
    public class VortexView : MonoBehaviour
    {
        [Tooltip("Root of the hole sprites. Scaled so the visible rim equals the capture radius.")]
        [SerializeField] private Transform _visualRoot;
        [Tooltip("Radius of the visible rim in world units at _visualRoot scale 1 (measured from the sprite by the builder).")]
        [SerializeField] private float _visualRadiusAtScale1 = 1.84f;

        private GameplayTuning _tuning;

        public Vector3 Position => transform.position;
        public float VisibleRimRadius => _visualRoot.lossyScale.x * _visualRadiusAtScale1;

        public void Setup(Transform root, float radiusAtScale1)
        {
            _visualRoot = root;
            _visualRadiusAtScale1 = radiusAtScale1;
        }

        [Inject]
        public void Construct(GameplayTuning tuning)
        {
            _tuning = tuning;
            FitRim();
        }

        public void SetPosition(Vector3 world) => transform.position = world;

#if UNITY_EDITOR
        private void Update() => FitRim();
#endif

        private void FitRim() => _visualRoot.localScale = Vector3.one * (_tuning.captureRadius / _visualRadiusAtScale1);
    }
}
