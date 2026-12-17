using Radial.Radial.Scripts.Config;
using UnityEngine;

namespace Radial.Radial.Scripts.Vortex
{
    public class VortexBounds
    {
        private readonly GameplayTuning _tuning;
        private readonly Camera _camera;

        public VortexBounds(GameplayTuning tuning, Camera camera)
        {
            _tuning = tuning;
            _camera = camera;
        }

        public Vector3 Anchor => new Vector3(0f, _camera.transform.position.y, 0f);

        public Vector3 Clamp(Vector3 offset)
        {
            float halfHeight = _camera.orthographicSize - _tuning.verticalMargin;
            offset.x = Mathf.Clamp(offset.x, -_tuning.horizontalLimit, _tuning.horizontalLimit);
            offset.y = Mathf.Clamp(offset.y, -halfHeight, halfHeight);
            offset.z = 0f;
            return offset;
        }
    }
}
