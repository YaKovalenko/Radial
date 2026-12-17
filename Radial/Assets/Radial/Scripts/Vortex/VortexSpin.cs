using UnityEngine;

namespace Radial.Radial.Scripts.Vortex
{
    public class VortexSpin : MonoBehaviour
    {
        [SerializeField] private float _spinSpeed = -240f;

        private void Update() => transform.Rotate(0f, 0f, _spinSpeed * Time.deltaTime, Space.Self);
    }
}
