using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Radial
{
    /// <summary>
    /// The black hole.
    /// Control: offset from the touch start (no jump on press, keeps its place between touches), optional smoothing.
    /// Capture: swept test between the previous and current hole positions, in each fragment's own moving frame,
    /// against the exact collider shape, so fast swipes and moving blades leave no skipped fragments.
    /// The visible rim is scaled to match the capture radius exactly.
    /// </summary>
    [DefaultExecutionOrder(100)] // after CameraFollow, so the hole tracks the final camera position
    public class Vortex : MonoBehaviour, IResettable
    {
        [Header("References")]
        [SerializeField] Camera cam;
        [SerializeField] Transform spinVisual;
        [Tooltip("Root of the hole sprites. Scaled so the visible rim equals the capture radius.")]
        [SerializeField] Transform visualRoot;
        [Tooltip("Radius of the visible rim in world units at visualRoot scale 1 (measured from the sprite by the builder).")]
        [SerializeField] float visualRadiusAtScale1 = 1.84f;

        [Header("Control")]
        [Tooltip("Hole movement per unit of finger movement (1 = moves exactly with the finger).")]
        [SerializeField, Range(0.5f, 2f)] float dragSensitivity = 1f;
        [Tooltip("Time to catch up with the finger, seconds. 0 = no smoothing.")]
        [SerializeField, Range(0f, 0.15f)] float smoothing = 0.025f;
        [SerializeField] float horizontalLimit = 4.2f;
        [SerializeField] float verticalMargin = 0.8f;

        [Header("Capture")]
        [SerializeField, Range(0.5f, 2f)] float captureRadius = 1.05f;
        [Tooltip("Max distance between swept samples, as a fraction of the capture radius.")]
        [SerializeField, Range(0.05f, 0.5f)] float sweepStep = 0.2f;

        [Header("Swallow animation")]
        [Tooltip("How fast a captured fragment is pulled to the centre (1/s, exponential).")]
        [SerializeField] float pullSpeed = 14f;
        [Tooltip("Swirl around the centre and own spin, degrees per second.")]
        [SerializeField] float swirlSpeed = 600f;
        [Tooltip("Total time from capture to disappearing in the centre, seconds.")]
        [SerializeField, Range(0.05f, 1f)] float swallowDuration = 0.28f;

        [Header("Look")]
        [SerializeField] float spinSpeed = -240f;

        const int MaxHits = 128;
        static readonly Collider[] Hits = new Collider[MaxHits];

        Vector3 _offsetFromCamera, _startOffset, _targetOffset;
        Vector3 _prevPos;
        bool _hasPrev;
        bool _dragging;
        Vector3 _pressWorld, _pressOffset;

        public float CaptureRadius => captureRadius;
        public float PullSpeed => pullSpeed;
        public float SwirlSpeed => swirlSpeed;
        public float SwallowDuration => swallowDuration;
        public float Smoothing { get => smoothing; set => smoothing = value; }
        public float DragSensitivity { get => dragSensitivity; set => dragSensitivity = value; }
        public Camera Cam { get => cam; set => cam = value; }
        /// <summary>When false the vortex ignores pointer input (used by automated tests).</summary>
        public bool AcceptInput { get; set; } = true;
        /// <summary>Fragments captured during the last capture pass.</summary>
        public int LastCaptureCount { get; private set; }
        /// <summary>Radius of the visible rim in world units (should equal <see cref="CaptureRadius"/>).</summary>
        public float VisibleRimRadius => visualRoot ? visualRoot.lossyScale.x * visualRadiusAtScale1 : 0f;

        void Awake()
        {
            if (!cam) cam = Camera.main;
            _offsetFromCamera = _targetOffset = _startOffset = transform.position - CamAnchor();
            ApplyVisualScale();
        }

        void OnValidate() => ApplyVisualScale();

        void ApplyVisualScale()
        {
            if (visualRoot && visualRadiusAtScale1 > 0f)
                visualRoot.localScale = Vector3.one * (captureRadius / visualRadiusAtScale1);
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
            // smoothing runs on the screen-space offset, so it is independent of the camera scroll
            if (smoothing > 0f)
            {
                float k = 1f - Mathf.Exp(-Time.deltaTime / smoothing);
                _offsetFromCamera = Vector3.Lerp(_offsetFromCamera, _targetOffset, k);
            }
            else _offsetFromCamera = _targetOffset;
            transform.position = CamAnchor() + _offsetFromCamera;

            var gm = GameManager.Instance;
            if (!gm || gm.State == GameState.Playing) CaptureSwept();
            Fragment.StorePositions();
            _prevPos = transform.position;
            _hasPrev = true;
        }

        void HandlePointer()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;
            if (!pointer.press.isPressed) { _dragging = false; return; }
            if (!TryPointerWorld(pointer.position.ReadValue(), out var world)) return;
            if (!_dragging)
            {
                // new touch anywhere: remember where it started; the hole does not jump to the finger
                _dragging = true;
                _pressWorld = world - CamAnchor(); // camera-relative: the scroll must not leak into the drag
                _pressOffset = _targetOffset;
                return;
            }
            // finger delta in camera-relative world units
            Vector3 wanted = _pressOffset + (world - CamAnchor() - _pressWorld) * dragSensitivity;
            Vector3 clamped = ClampOffset(wanted);
            // re-base at the edges: reversing direction responds immediately, no dead zone
            _pressOffset += clamped - wanted;
            _targetOffset = clamped;
        }

        Vector3 ClampOffset(Vector3 o)
        {
            float halfH = cam.orthographic ? cam.orthographicSize
                : Mathf.Abs(cam.transform.position.z) * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            o.x = Mathf.Clamp(o.x, -horizontalLimit, horizontalLimit);
            o.y = Mathf.Clamp(o.y, -halfH + verticalMargin, halfH - verticalMargin);
            o.z = 0f;
            return o;
        }

        bool TryPointerWorld(Vector2 screen, out Vector3 world)
        {
            var ray = cam.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.forward, Vector3.zero);
            if (plane.Raycast(ray, out float d)) { world = ray.GetPoint(d); return true; }
            world = default;
            return false;
        }

        /// <summary>Move the hole to a world position on the gameplay plane (clamped to the visible area). Immediate, no smoothing.</summary>
        public void MoveTo(Vector3 world)
        {
            world.z = 0f;
            _targetOffset = _offsetFromCamera = ClampOffset(world - CamAnchor());
            transform.position = CamAnchor() + _offsetFromCamera;
        }

        void CaptureSwept()
        {
            Vector3 cur = transform.position;
            Vector3 prev = _hasPrev ? _prevPos : cur;
            // broad phase: capsule along the hole's path, padded for fragments that moved this frame
            const float motionPad = 1.5f;
            int n = Physics.OverlapCapsuleNonAlloc(prev, cur, captureRadius + motionPad, Hits, ~0, QueryTriggerInteraction.Ignore);
            int captured = 0;
            for (int i = 0; i < n; i++)
            {
                if (!Hits[i].TryGetComponent<Fragment>(out var f)) continue; // TryGetComponent: no editor GC alloc on miss
                if (f.IsCaptured) continue;
                if (SweptHit(prev, cur, f.PrevPosition, f.transform.position, f.Collider, captureRadius, sweepStep))
                {
                    f.Capture(this);
                    captured++;
                }
            }
            LastCaptureCount = captured;
        }

        /// <summary>
        /// Did the hole (radius r) touch the collider at any moment between the frames?
        /// Works in the fragment's frame: the hole path relative to the fragment is sampled
        /// from (holePrev - fragPrev) to (holeCur - fragCur), so a fragment moving with the hole is not over-captured
        /// and one moving against it is not skipped.
        /// </summary>
        public static bool SweptHit(Vector3 holePrev, Vector3 holeCur, Vector3 fragPrev, Vector3 fragCur, Collider col, float r, float step = 0.2f)
        {
            Vector3 relPrev = holePrev - fragPrev;
            Vector3 relCur = holeCur - fragCur;
            float len = Vector3.Distance(relPrev, relCur);
            int samples = Mathf.Max(1, Mathf.CeilToInt(len / Mathf.Max(0.01f, r * step)));
            float r2 = r * r;
            for (int s = 0; s <= samples; s++)
            {
                Vector3 p = fragCur + Vector3.Lerp(relPrev, relCur, (float)s / samples);
                p.z = col.bounds.center.z; // hole is a disc on the gameplay plane
                Vector3 c = col.ClosestPoint(p);
                c.z = p.z;
                if ((c - p).sqrMagnitude <= r2) return true;
            }
            return false;
        }

        public void ResetState()
        {
            _dragging = false;
            _targetOffset = _offsetFromCamera = _startOffset;
            transform.position = CamAnchor() + _offsetFromCamera;
            _hasPrev = false;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, captureRadius);
        }
    }
}
