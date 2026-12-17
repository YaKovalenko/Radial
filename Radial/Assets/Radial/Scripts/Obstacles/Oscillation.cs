using UnityEngine;

namespace Radial.Radial.Scripts.Obstacles
{
    public static class Oscillation
    {
        public static float Phase(float phaseDegrees, float t, float period) =>
            phaseDegrees * Mathf.Deg2Rad + t * 2f * Mathf.PI / period;
    }
}
