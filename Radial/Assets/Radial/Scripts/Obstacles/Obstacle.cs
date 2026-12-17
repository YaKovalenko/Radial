using UnityEngine;

namespace Radial.Radial.Scripts.Obstacles
{
    public class Obstacle : MonoBehaviour
    {
        public bool Running { get; private set; }

        public virtual void SetRunning(bool running) => Running = running;

        public virtual void ResetState() => Running = false;
    }
}
