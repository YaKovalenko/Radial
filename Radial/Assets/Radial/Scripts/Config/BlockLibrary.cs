using Radial.Radial.Scripts.StaticData;
using System;
using System.Collections.Generic;
using Radial.Radial.Scripts.Levels;
using UnityEngine;

namespace Radial.Radial.Scripts.Config
{
    [CreateAssetMenu(menuName = "Radial/Block Library", fileName = "BlockLibrary")]
    public class BlockLibrary : StaticDataObject
    {
        [Serializable]
        public class Entry
        {
            public Block block;
            public BlockCategory category;
            [Tooltip("Empty space before this block in generated levels, world units.")]
            public float gapBefore = 4f;
        }

        public List<Entry> blocks = new List<Entry>();
    }
}
