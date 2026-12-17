using UnityEngine;

namespace Radial.Radial.Scripts.Input
{
    public readonly struct PointerSample
    {
        public readonly PointerPhase Phase;
        public readonly Vector2 ScreenPosition;

        public PointerSample(PointerPhase phase, Vector2 screenPosition)
        {
            Phase = phase;
            ScreenPosition = screenPosition;
        }

        public bool IsDown => Phase == PointerPhase.Began || Phase == PointerPhase.Held;
    }
}
