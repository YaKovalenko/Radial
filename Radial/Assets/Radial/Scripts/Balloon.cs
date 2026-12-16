using UnityEngine;

namespace Radial
{
    /// <summary>Rises automatically. Touching any uncaptured fragment ends the attempt; the finish trigger wins.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Balloon : MonoBehaviour, IResettable
    {
        [SerializeField] float riseSpeed = 2.1f;

        Rigidbody _body;
        Vector3 _startPos;

        public float RiseSpeed => riseSpeed;

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.isKinematic = true;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _startPos = transform.position;
        }

        void FixedUpdate()
        {
            var gm = GameManager.Instance;
            if (gm && gm.State != GameState.Playing) return;
            _body.MovePosition(_body.position + Vector3.up * (riseSpeed * Time.fixedDeltaTime));
        }

        void OnTriggerEnter(Collider other) => Check(other);
        void OnTriggerStay(Collider other) => Check(other);

        void Check(Collider other)
        {
            var gm = GameManager.Instance;
            if (!gm || gm.State != GameState.Playing) return;
            if (other.GetComponentInParent<FinishLine>()) { gm.Win(); return; }
            var f = other.GetComponent<Fragment>();
            if (f && f.IsDangerous) gm.Lose();
        }

        public void ResetState()
        {
            transform.position = _startPos;
            _body.position = _startPos;
        }
    }
}
