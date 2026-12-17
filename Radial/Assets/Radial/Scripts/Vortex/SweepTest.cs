using UnityEngine;

namespace Radial.Radial.Scripts.Vortex
{
    public static class SweepTest
    {
        private const int ProjectionIterations = 12;
        private const float Converged = 1e-10f;

        public static bool Hit(Vector3 holePrev, Vector3 holeCur, Vector3 cellPrev, Vector3 cellCur, Collider collider, float radius)
        {
            float z = collider.bounds.center.z;
            var a = Flatten(cellCur + (holePrev - cellPrev), z);
            var b = Flatten(holeCur, z);
            var start = ClosestOnSegment(a, b, collider.bounds.center);
            return Converges(a, b, start, collider, z, radius * radius);
        }

        private static bool Converges(Vector3 a, Vector3 b, Vector3 point, Collider collider, float z, float radiusSquared)
        {
            for (int i = 0; i < ProjectionIterations; i++)
            {
                var surface = Flatten(collider.ClosestPoint(point), z);
                if ((surface - point).sqrMagnitude <= radiusSquared) return true;
                var next = ClosestOnSegment(a, b, surface);
                if ((next - point).sqrMagnitude < Converged) return false;
                point = next;
            }
            return false;
        }

        private static Vector3 Flatten(Vector3 point, float z) => new Vector3(point.x, point.y, z);

        private static Vector3 ClosestOnSegment(Vector3 a, Vector3 b, Vector3 point)
        {
            var ab = b - a;
            float lengthSquared = ab.sqrMagnitude;
            if (lengthSquared < 1e-12f) return a;
            return a + ab * Mathf.Clamp01(Vector3.Dot(point - a, ab) / lengthSquared);
        }
    }
}
