using UnityEngine;

namespace Radial
{
    /// <summary>
    /// A heavy sphere resting on breakable supports. As soon as any support is captured the sphere is released,
    /// rolls toward the balloon's path and stays dangerous until it is captured itself.
    /// </summary>
    public class SphereOnSupports : Obstacle
    {
        [SerializeField] Fragment sphere;
        [SerializeField] Fragment[] supports;
        [SerializeField] float rollImpulse = 3f;
        [Tooltip("A released sphere that fell this far below its start can no longer reach the balloon.")]
        [SerializeField] float despawnDrop = 30f;

        float _startY;

        public bool Released { get; private set; }
        public Fragment Sphere => sphere;

        public void Setup(Fragment sphereFragment, Fragment[] supportFragments)
        {
            sphere = sphereFragment;
            supports = supportFragments;
        }

        void Awake() => _startY = sphere ? sphere.transform.position.y : 0f;

        void FixedUpdate()
        {
            if (!Running || !sphere) return;
            if (Released)
            {
                if (!sphere.IsCaptured && sphere.gameObject.activeSelf && sphere.transform.position.y < _startY - despawnDrop)
                    sphere.gameObject.SetActive(false);
                return;
            }
            if (sphere.IsCaptured) return;
            for (int i = 0; i < supports.Length; i++)
                if (supports[i] && supports[i].IsCaptured) { Release(); break; }
        }

        void Release()
        {
            Released = true;
            var rb = sphere.Body;
            rb.isKinematic = false;
            float dir = -Mathf.Sign(sphere.transform.position.x);
            if (Mathf.Approximately(dir, 0f)) dir = 1f;
            rb.AddForce(new Vector3(dir * rollImpulse, 0f, 0f), ForceMode.VelocityChange);
        }

        public override void ResetState()
        {
            base.ResetState();
            Released = false;
            _startY = sphere ? sphere.transform.position.y : _startY;
        }
    }
}
