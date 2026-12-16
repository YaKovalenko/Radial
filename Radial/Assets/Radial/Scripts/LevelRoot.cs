using UnityEngine;

namespace Radial
{
    /// <summary>Scene anchor of the level: blocks are spawned under this transform; the finish line is placed by the level.</summary>
    public class LevelRoot : MonoBehaviour
    {
        [SerializeField] Transform finish;

        public Transform Finish => finish;

        public void Setup(Transform finishLine) => finish = finishLine;
    }
}
