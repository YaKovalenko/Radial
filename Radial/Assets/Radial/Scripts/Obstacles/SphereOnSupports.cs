using Radial.Radial.Scripts.Destruction;
using UnityEngine;

namespace Radial.Radial.Scripts.Obstacles
{
    public class SphereOnSupports : Obstacle
    {
        [SerializeField] private Piece _sphere;
        [SerializeField] private Fragment[] _supports;
        [SerializeField] private float _rollImpulse = 3f;

        public bool Released => _sphere.IsReleased;
        public Piece Sphere => _sphere;

        public void Setup(Piece supportedSphere, Fragment[] supportCells)
        {
            _sphere = supportedSphere;
            _supports = supportCells;
        }

        private void FixedUpdate()
        {
            if (Running && !Released && _sphere.IsDangerous && AnySupportCaptured()) Release();
        }

        private bool AnySupportCaptured()
        {
            foreach (var support in _supports)
                if (support.IsCaptured) return true;
            return false;
        }

        private void Release()
        {
            _sphere.Release();
            float direction = _sphere.transform.position.x > 0f ? -1f : 1f;
            _sphere.Body.AddForce(new Vector3(direction * _rollImpulse, 0f, 0f), ForceMode.VelocityChange);
        }
    }
}
