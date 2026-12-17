using Radial.Radial.Scripts.StaticData;
using System.Collections.Generic;
using UnityEngine;

namespace Radial.Radial.Scripts.Config
{
    [CreateAssetMenu(menuName = "Radial/Level Sequence", fileName = "LevelSequence")]
    public class LevelSequence : StaticDataObject
    {
        public List<LevelLayout> levels = new List<LevelLayout>();
    }
}
