using System.Collections.Generic;
using UnityEngine;

namespace Radial
{
    /// <summary>Ordered list of levels played one after another.</summary>
    [CreateAssetMenu(menuName = "Radial/Level Sequence", fileName = "LevelSequence")]
    public class LevelSequence : ScriptableObject
    {
        public List<LevelLayout> levels = new List<LevelLayout>();
    }
}
