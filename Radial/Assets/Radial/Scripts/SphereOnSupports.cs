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
        [SerializeField] float despawnBelowCamera = 14f;

        public bool Released { get; private set; }
        public Fragment Sphere => sphere;

        public void Setup(Fragment sphereFragment, Fragment[] supportFragments)
        {
            sphere = sphereFragment;
            supports = supportFragments;
        }

        void FixedUpdate()
        {
            if (Released || !sphere || sphere.IsCaptured) { CheckDespawn(); return; }
            foreach (var s in supports)
            {
                if (s && s.IsCaptured) { Release(); break; }
            }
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

        void CheckDespawn()
        {
            // a sphere that fell far below the screen can no longer reach the balloon
            if (!Released || !sphere || sphere.IsCaptured || !sphere.gameObject.activeSelf) return;
            var cam = Camera.main;
            if (cam && sphere.transform.position.y < cam.transform.position.y - despawnBelowCamera)
                sphere.gameObject.SetActive(false);
        }

        public override void ResetState() => Released = false;
    }
}
