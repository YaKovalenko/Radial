using UnityEngine;
using UnityEngine.InputSystem;

namespace Radial
{
    /// <summary>Input System implementation: the most recently used pointer (touchscreen primary touch or mouse).</summary>
    public class PointerInput : IPointerInput
    {
        bool _wasDown;
        bool _blockedUntilRelease;

        public PointerSample Current { get; private set; }

        public void Poll()
        {
            var pointer = Pointer.current;
            bool down = pointer != null && pointer.press.isPressed;
            Vector2 pos = pointer != null ? pointer.position.ReadValue() : Vector2.zero;

            if (_blockedUntilRelease)
            {
                if (!down) _blockedUntilRelease = false;
                _wasDown = false;
                Current = new PointerSample(PointerPhase.None, pos);
                return;
            }

            PointerPhase phase = down
                ? (_wasDown ? PointerPhase.Held : PointerPhase.Began)
                : (_wasDown ? PointerPhase.Ended : PointerPhase.None);
            _wasDown = down;
            Current = new PointerSample(phase, pos);
        }

        public void Reset()
        {
            // e.g. the finger that pressed Retry is still on the screen: it must not start or drag the new attempt
            var pointer = Pointer.current;
            _blockedUntilRelease = pointer != null && pointer.press.isPressed;
            _wasDown = false;
            Current = default;
        }
    }
}
