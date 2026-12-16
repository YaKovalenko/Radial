using System;
using System.Collections.Generic;
using UnityEngine;

namespace Radial
{
    /// <summary>
    /// Level = ordered list of block prefabs with a gap before each one. Edit order and gaps in the Inspector;
    /// the blocks are stacked upward from <see cref="startOffset"/> and the finish is placed after the last one.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class Level : MonoBehaviour
    {
        [Serializable]
        public class Entry
        {
            public Block block;
            [Tooltip("Empty space before this block, world units.")]
            public float gapBefore = 6f;
        }

        [SerializeField] float startOffset = 4f;
        [SerializeField] List<Entry> blocks = new List<Entry>();
        [SerializeField] float finishGap = 5f;
        [SerializeField] Transform finish;

        public List<Entry> Blocks => blocks;
        public float FinishY { get; private set; }

        void Awake() => Build();

        void Build()
        {
            float y = transform.position.y + startOffset;
            foreach (var e in blocks)
            {
                if (!e.block) continue;
                y += e.gapBefore;
                var b = Instantiate(e.block, new Vector3(0f, y, 0f), Quaternion.identity, transform);
                b.name = e.block.name;
                y += b.Length;
            }
            FinishY = y + finishGap;
            if (finish) finish.position = new Vector3(0f, FinishY, 0f);
        }

        void OnDrawGizmos()
        {
            if (Application.isPlaying) return;
            float y = transform.position.y + startOffset;
            foreach (var e in blocks)
            {
                if (!e.block) continue;
                y += e.gapBefore;
                Gizmos.color = new Color(0.3f, 0.9f, 0.8f, 0.6f);
                Gizmos.DrawWireCube(new Vector3(0f, y + e.block.Length * 0.5f, 0f), new Vector3(9f, e.block.Length, 0.2f));
                y += e.block.Length;
            }
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(new Vector3(-4.5f, y + finishGap, 0f), new Vector3(4.5f, y + finishGap, 0f));
        }
    }
}
