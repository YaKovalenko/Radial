using UnityEngine;
using UnityEngine.InputSystem;

namespace Radial
{
    /// <summary>
    /// The black hole. Dragged with one finger / the mouse (relative drag, so the finger never covers it).
    /// While idle it keeps its place on screen as the camera scrolls. Captures every fragment inside its radius.
    /// </summary>
    [DefaultExecutionOrder(100)] // after CameraFollow, so the hole tracks the final camera position
    public class Vortex : MonoBehaviour, IResettable
    {
        [SerializeField] Camera cam;
        [SerializeField] float captureRadius = 1.05f;
        [SerializeField] float horizontalLimit = 4.2f;
        [SerializeField] Transform spinVisual;
        [SerializeField] float spinSpeed = -240f;

        static readonly Collider[] Hits = new Collider[64];

        Vector3 _offsetFromCamera, _startOffset;
        bool _dragging;
        Vector3 _grabDelta;

        public float CaptureRadius => captureRadius;
        public Camera Cam { get => cam; set => cam = value; }
        /// <summary>When false the vortex ignores pointer input (used by automated tests).</summary>
        public bool AcceptInput { get; set; } = true;

        void Awake()
        {
            if (!cam) cam = Camera.main;
            _offsetFromCamera = _startOffset = transform.position - CamAnchor();
        }

        Vector3 CamAnchor() => new Vector3(0f, cam.transform.position.y, 0f);

        void Update()
        {
            if (spinVisual) spinVisual.Rotate(0f, 0f, spinSpeed * Time.deltaTime, Space.Self);
            var gm = GameManager.Instance;
            bool playing = !gm || gm.State == GameState.Playing;
            if (AcceptInput && playing) HandlePointer();
            else _dragging = false;
        }

        void LateUpdate()
        {
            // follow the camera so the hole stays where the player left it on screen
            transform.position = CamAnchor() + _offsetFromCamera;
            var gm = GameManager.Instance;
            if (!gm || gm.State == GameState.Playing) CaptureInRange();
        }

        void HandlePointer()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;
            bool pressed = pointer.press.isPressed;
            if (!pressed) { _dragging = false; return; }
            if (!TryPointerWorld(pointer.position.ReadValue(), out var world)) return;
            if (!_dragging) { _dragging = true; _grabDelta = transform.position - world; }
            MoveTo(world + _grabDelta);
        }

        bool TryPointerWorld(Vector2 screen, out Vector3 world)
        {
            var ray = cam.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.forward, Vector3.zero);
            if (plane.Raycast(ray, out float d)) { world = ray.GetPoint(d); return true; }
            world = default;
            return false;
        }

        /// <summary>Move the hole to a world position on the gameplay plane (clamped to the visible play area).</summary>
        public void MoveTo(Vector3 world)
        {
            world.z = 0f;
            world.x = Mathf.Clamp(world.x, -horizontalLimit, horizontalLimit);
            float halfH = cam.orthographic ? cam.orthographicSize
                : Mathf.Abs(cam.transform.position.z) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            float cy = cam.transform.position.y;
            world.y = Mathf.Clamp(world.y, cy - halfH + 0.8f, cy + halfH - 0.8f);
            _offsetFromCamera = world - CamAnchor();
            transform.position = world;
        }

        void CaptureInRange()
        {
            int n = Physics.OverlapSphereNonAlloc(transform.position, captureRadius, Hits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var f = Hits[i].GetComponent<Fragment>();
                if (f && !f.IsCaptured) f.Capture(transform);
            }
        }

        public void ResetState()
        {
            _dragging = false;
            _offsetFromCamera = _startOffset;
            transform.position = CamAnchor() + _offsetFromCamera;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, captureRadius);
        }
    }
}
