using UnityEngine;
using Zenject;

namespace Radial
{
    /// <summary>
    /// Scene object of the black hole: transform, spinning sprite and a rim scaled to the capture radius.
    /// Movement is decided by <see cref="VortexController"/>; capture by <see cref="AbsorptionSystem"/>.
    /// </summary>
    public class VortexView : MonoBehaviour
    {
        [SerializeField] Transform spinVisual;
        [Tooltip("Root of the hole sprites. Scaled so the visible rim equals the capture radius.")]
        [SerializeField] Transform visualRoot;
        [Tooltip("Radius of the visible rim in world units at visualRoot scale 1 (measured from the sprite by the builder).")]
        [SerializeField] float visualRadiusAtScale1 = 1.84f;
        [SerializeField] float spinSpeed = -240f;

        GameplayTuning _tuning;

        public Vector3 Position => transform.position;
        /// <summary>Radius of the visible rim in world units (should equal the capture radius).</summary>
        public float VisibleRimRadius => visualRoot ? visualRoot.lossyScale.x * visualRadiusAtScale1 : 0f;

        [Inject]
        public void Construct(GameplayTuning tuning)
        {
            _tuning = tuning;
            FitRim();
        }

        public void SetPosition(Vector3 world) => transform.position = world;

        void Update()
        {
            if (spinVisual) spinVisual.Rotate(0f, 0f, spinSpeed * Time.deltaTime, Space.Self);
            FitRim(); // follows Inspector edits of the tuning asset
        }

        void FitRim()
        {
            if (_tuning && visualRoot && visualRadiusAtScale1 > 0f)
                visualRoot.localScale = Vector3.one * (_tuning.captureRadius / visualRadiusAtScale1);
        }
    }
}
