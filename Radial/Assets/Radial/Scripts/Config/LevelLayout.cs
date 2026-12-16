using System;
using System.Collections.Generic;
using UnityEngine;

namespace Radial
{
    /// <summary>A static level: ordered block prefabs with the empty space before each one.</summary>
    [CreateAssetMenu(menuName = "Radial/Level Layout", fileName = "LevelLayout")]
    public class LevelLayout : ScriptableObject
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
