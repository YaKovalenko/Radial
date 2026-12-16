using UnityEngine;

namespace Radial
{
    /// <summary>
    /// Base for a single obstacle: a group of prebuilt <see cref="Fragment"/>s plus optional behaviour.
    /// Fragments reset themselves; subclasses reset their own motion/state.
    /// </summary>
    public class Obstacle : MonoBehaviour, IResettable
    {
        public Fragment[] Fragments { get; private set; }

        protected virtual void Awake() => Fragments = GetComponentsInChildren<Fragment>(true);

        public virtual void ResetState() { }
    }
}
