using UnityEngine;

namespace Radial.Radial.Scripts.Levels
{
    public class LevelRoot : MonoBehaviour
    {
        [SerializeField] private Transform _finish;

        public Transform Finish => _finish;

        public void Setup(Transform finishLine) => _finish = finishLine;
    }
}
