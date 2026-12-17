using System;
using System.Collections.Generic;
using UnityEngine;

namespace Radial
{
    public enum BlockCategory { Easy, Medium, Hard }

    /// <summary>
    /// The one library of blocks shared by static and generated levels. Each entry is a block prefab with its
    /// difficulty category and the empty space the generator puts before it. Plain data: easy to edit by hand or by a tool.
    /// </summary>
    [CreateAssetMenu(menuName = "Radial/Block Library", fileName = "BlockLibrary")]
    public class BlockLibrary : ScriptableObject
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
