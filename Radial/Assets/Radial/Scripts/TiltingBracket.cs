using UnityEngine;

namespace Radial
{
    /// <summary>
    /// Open bracket at the side of the path: a tilting frame of beam fragments (floor, back wall, top arm and an inner lip)
    /// with a physical sphere inside. The frame always slopes toward the inner lip, so while the lip and the floor are
    /// intact the sphere rests against them. Nothing is scripted after that: once the lip is captured the sphere rolls
    /// off the floor onto the balloon's path, once the floor under it is captured it falls. Dangerous until captured.
    /// Tilt = side * (tiltBase + tiltAmplitude * sin(phase + 2π t / tiltPeriod)); t advances only while running.
    /// </summary>
    public class TiltingBracket : Obstacle
    {
        [SerializeField] Rigidbody frame;
        [SerializeField] Fragment sphere;
        [Tooltip("Where the sphere rests, in the frame's local space (set by the builder).")]
        [SerializeField] Vector3 sphereInFrame;
        [Tooltip("-1: bracket on the left of the path, +1: on the right.")]
        [SerializeField] int side = -1;
        [Tooltip("Mean slope of the floor toward the inner lip, degrees. Keep above the amplitude so the sphere never rolls out by itself.")]
        [SerializeField] float tiltBase = 8f;
        [SerializeField] float tiltAmplitude = 5f;
        [Min(0.1f)] [SerializeField] float tiltPeriod = 2.6f;
        [Range(0f, 360f)] [SerializeField] float phaseDegrees;
        [Tooltip("A sphere that fell this far below its rest point can no longer reach the balloon and is switched off.")]
        [SerializeField] float despawnDrop = 30f;

        Quaternion _baseRot;
        float _t, _startY;
        bool _ready;

        public Fragment Sphere => sphere;
        public Transform Frame => frame.transform;
        public int Side => side;
        public float Elapsed => _t;
        public float CurrentTilt => TiltAt(_t);
        public Vector3 SphereRestWorld => frame.transform.TransformPoint(sphereInFrame);

        public void Setup(Rigidbody frameBody, Fragment sphereFragment, Vector3 restInFrame, int bracketSide)
        {
            frame = frameBody;
            sphere = sphereFragment;
            sphereInFrame = restInFrame;
            side = bracketSide;
        }

        public float TiltAt(float t) =>
            tiltBase + tiltAmplitude * Mathf.Sin(phaseDegrees * Mathf.Deg2Rad + t * 2f * Mathf.PI / tiltPeriod);

        void Awake()
        {
            frame.isKinematic = true;
            _baseRot = frame.transform.localRotation;
            _ready = true;
            Apply(true);
        }

        Quaternion WorldRotation()
        {
            // floor raised at the outer end: clockwise for the left bracket, counter-clockwise for the right one
            var local = _baseRot * Quaternion.Euler(0f, 0f, side * CurrentTilt);
            var parent = frame.transform.parent;
            return parent ? parent.rotation * local : local;
        }

        void Apply(bool teleport)
        {
            var rot = WorldRotation();
            if (!teleport) { frame.MoveRotation(rot); return; }
            frame.transform.rotation = rot;
            frame.rotation = rot;
            // sphere at rest on the tilted floor, against the lip
            Vector3 p = SphereRestWorld;
            sphere.transform.position = p;
            if (sphere.Body) sphere.Body.position = p;
            sphere.StorePosition();
            _startY = p.y;
        }

        public override void SetRunning(bool running)
        {
            base.SetRunning(running);
            if (!running || sphere.IsCaptured || !sphere.Body) return;
            sphere.Body.isKinematic = false;
            sphere.Body.WakeUp();
        }

        void FixedUpdate()
        {
            if (!Running) return;
            _t += Time.fixedDeltaTime;
            Apply(false);
            if (!sphere.IsCaptured && sphere.gameObject.activeSelf && sphere.transform.position.y < _startY - despawnDrop)
                sphere.gameObject.SetActive(false);
        }

        /// <summary>Frame back to its initial angle; the sphere (already reset by the level) back on the floor.</summary>
        public override void ResetState()
        {
            base.ResetState();
            _t = 0f;
            if (_ready) Apply(true);
        }
    }
}
