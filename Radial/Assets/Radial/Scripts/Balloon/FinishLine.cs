using UnityEngine;

namespace Radial.Radial.Scripts.Balloon
{
    public class FinishLine : MonoBehaviour
    {
        [SerializeField] private Collider _trigger;

        public Collider Trigger => _trigger;
    }
}
