using System.Collections.Generic;
using UnityEngine;

namespace Radial
{
    /// <summary>
    /// Smallest destructible piece. Dangerous to the balloon until captured by the vortex.
    /// On capture the collider is disabled immediately; visually the piece is pulled toward the vortex's
    /// current position, swirls, shrinks and disappears in the centre (parameters live on the Vortex).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Fragment : MonoBehaviour, IResettable
    {
        static readonly List<Fragment> Active = new List<Fragment>(256);

        /// <summary>Remember this frame's positions; used by the vortex for relative swept capture next frame.</summary>
        public static void StorePositions()
        {
            for (int i = 0; i < Active.Count; i++) Active[i].PrevPosition = Active[i].transform.position;
        }

        public bool IsCaptured { get; private set; }
        public bool IsDangerous => !IsCaptured && gameObject.activeInHierarchy;
        public Collider Collider { get; private set; }
        public Rigidbody Body { get; private set; }
        public Vector3 PrevPosition { get; private set; }
        /// <summary>0..1 progress of the swallow animation.</summary>
        public float SwallowProgress => _t;

        Vector3 _localPos, _localScale;
        Quaternion _localRot;
        bool _initialKinematic;
        Vortex _vortex;
        Vector3 _offset;       // from the vortex centre, captured at the moment of capture
        float _t, _age;

        void Awake()
        {
            Collider = GetComponent<Collider>();
            Body = GetComponent<Rigidbody>();
            _localPos = transform.localPosition;
            _localRot = transform.localRotation;
            _localScale = transform.localScale;
            if (Body) _initialKinematic = Body.isKinematic;
            PrevPosition = transform.position;
        }

        void OnEnable() { Active.Add(this); PrevPosition = transform.position; }
        void OnDisable() => Active.Remove(this);

        public void Capture(Vortex vortex)
        {
            if (IsCaptured) return;
            IsCaptured = true;
            Collider.enabled = false; // harmless from this very moment
            if (Body)
            {
                if (!Body.isKinematic) { Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero; }
                Body.isKinematic = true;
                Body.interpolation = RigidbodyInterpolation.None;
            }
            _vortex = vortex;
            _offset = transform.position - vortex.transform.position;
            _offset.z = 0f;
            _t = 0f;
            _age = 0f;
        }

        void Update()
        {
            if (!IsCaptured) return;
            float dur = _vortex.SwallowDuration;
            _age += Time.deltaTime;
            _t = Mathf.Clamp01(_age / dur);
            // pull: exponential approach, forced to zero at the end of the duration
            float pull = Mathf.Exp(-_vortex.PullSpeed * _age) * (1f - _t);
            float swirl = _vortex.SwirlSpeed * _age;
            Vector3 o = Quaternion.Euler(0f, 0f, -swirl) * _offset * pull;
            Vector3 c = _vortex.transform.position;
            // come in front of the hole sprite so the swallowed bits stay readable inside the rim
            transform.position = new Vector3(c.x + o.x, c.y + o.y, Mathf.Lerp(0f, -1.3f, Mathf.Min(1f, _t * 4f)));
            transform.Rotate(0f, 0f, -_vortex.SwirlSpeed * Time.deltaTime, Space.World);
            float s = 1f - _t;
            transform.localScale = _localScale * (s * (0.35f + 0.65f * s));
            if (_t >= 1f) gameObject.SetActive(false);
        }

        public void ResetState()
        {
            IsCaptured = false;
            _vortex = null;
            gameObject.SetActive(true);
            transform.localPosition = _localPos;
            transform.localRotation = _localRot;
            transform.localScale = _localScale;
            PrevPosition = transform.position;
            Collider.enabled = true;
            if (Body)
            {
                Body.isKinematic = false; // velocities can only be written on dynamic bodies
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
                Body.isKinematic = _initialKinematic;
            }
        }
    }
}
