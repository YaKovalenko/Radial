using UnityEngine;

namespace Radial
{
    public enum PointerPhase { None, Began, Held, Ended }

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

    /// <summary>One finger / mouse: screen position and phase for the current frame.</summary>
    public interface IPointerInput
    {
        PointerSample Current { get; }
        void Poll();
        /// <summary>Forget the current touch; a press that is still held must be released before it counts again.</summary>
        void Reset();
    }
}
