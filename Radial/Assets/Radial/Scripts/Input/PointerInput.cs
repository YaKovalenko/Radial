using UnityEngine;
using UnityEngine.InputSystem;

namespace Radial.Radial.Scripts.Input
{
    public class PointerInput : IPointerInput
    {
        private bool _wasDown;
        private bool _blockedUntilRelease;

        public PointerSample Current { get; private set; }

        public void Poll()
        {
            var pointer = Pointer.current;
            bool down = pointer != null && pointer.press.isPressed;
            var position = pointer != null ? pointer.position.ReadValue() : Vector2.zero;
            Current = _blockedUntilRelease ? Blocked(down, position) : Track(down, position);
        }

        public void Reset()
        {
            var pointer = Pointer.current;
            _blockedUntilRelease = pointer != null && pointer.press.isPressed;
            _wasDown = false;
            Current = default;
        }

        private PointerSample Blocked(bool down, Vector2 position)
        {
            if (!down) _blockedUntilRelease = false;
            _wasDown = false;
            return new PointerSample(PointerPhase.None, position);
        }

        private PointerSample Track(bool down, Vector2 position)
        {
            var phase = down
                ? (_wasDown ? PointerPhase.Held : PointerPhase.Began)
                : (_wasDown ? PointerPhase.Ended : PointerPhase.None);
            _wasDown = down;
            return new PointerSample(phase, position);
        }
    }
}
