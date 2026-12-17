using UnityEngine;

namespace Radial.Radial.Scripts.Vortex
{
    public class ScreenPlane
    {
        private static readonly Plane Ground = new Plane(Vector3.forward, Vector3.zero);
        private readonly Camera _camera;

        public ScreenPlane(Camera camera) => _camera = camera;

        public bool TryProject(Vector2 screen, out Vector3 world)
        {
            world = default;
            if (!float.IsFinite(screen.x) || !float.IsFinite(screen.y)) return false;
            var ray = _camera.ScreenPointToRay(screen);
            if (!Ground.Raycast(ray, out float distance)) return false;
            world = ray.GetPoint(distance);
            return true;
        }
    }
}
