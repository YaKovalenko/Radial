using UnityEngine;

namespace Radial
{
    /// <summary>Vertical-only follow that keeps the balloon in the lower part of the portrait screen. Driven by the game loop.</summary>
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] float verticalOffset = 4.5f;

        public void Follow(Vector3 target)
        {
            var p = transform.position;
            p.y = target.y + verticalOffset;
            transform.position = p;
        }
    }
}
