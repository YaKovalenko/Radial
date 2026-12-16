using UnityEngine;

namespace Radial
{
    /// <summary>Vertical-only follow that keeps the balloon in the lower part of the portrait screen.</summary>
    public class CameraFollow : MonoBehaviour, IResettable
    {
        [SerializeField] Transform target;
        [SerializeField] float verticalOffset = 4.5f;

        public Transform Target { get => target; set => target = value; }

        void LateUpdate() => Snap();

        public void Snap()
        {
            if (!target) return;
            var p = transform.position;
            p.y = target.position.y + verticalOffset;
            transform.position = p;
        }

        public void ResetState() => Snap();
    }
}
