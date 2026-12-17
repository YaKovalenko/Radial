using UnityEngine;

namespace Radial
{
    /// <summary>
    /// A single obstacle: a group of prepared <see cref="Fragment"/>s plus optional behaviour.
    /// Moves only while <see cref="Running"/> (set by the game loop), so every attempt starts from the same phase.
    /// </summary>
    public class Obstacle : MonoBehaviour
    {
        public bool Running { get; private set; }

        public virtual void SetRunning(bool running) => Running = running;

        /// <summary>Restore the obstacle's own state. Fragments are reset by the level.</summary>
        public virtual void ResetState() => Running = false;

        /// <summary>Called every playing frame with the balloon height (for blocks activated by the working zone).</summary>
        public virtual void OnBalloonHeight(float y) { }
    }
}
