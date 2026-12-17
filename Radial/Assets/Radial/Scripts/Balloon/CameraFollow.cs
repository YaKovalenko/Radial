using UnityEngine;

namespace Radial.Radial.Scripts.Balloon
{
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private float _verticalOffset = 4.5f;

        public void Follow(Vector3 target)
        {
            var position = transform.position;
            position.y = target.y + _verticalOffset;
            transform.position = position;
        }
    }
}
