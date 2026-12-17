using Radial.Radial.Scripts.StaticData;
using System;
using System.Collections.Generic;
using Radial.Radial.Scripts.Levels;
using UnityEngine;

namespace Radial.Radial.Scripts.Config
{
    [CreateAssetMenu(menuName = "Radial/Level Layout", fileName = "LevelLayout")]
    public class LevelLayout : StaticDataObject
    {
        [Serializable]
        public class Entry
        {
            public Block block;
            [Tooltip("Empty space before this block, world units.")]
            public float gapBefore = 5f;
            [Tooltip("Horizontal shift of the block, world units.")]
            public float offsetX;
        }

        [Tooltip("Distance from the balloon start to the first gap.")]
        public float startOffset = 4f;
        public List<Entry> blocks = new List<Entry>();
        [Tooltip("Distance from the last block to the finish line.")]
        public float finishGap = 5f;
    }
}
