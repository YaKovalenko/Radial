using System.Collections.Generic;
using Radial.Radial.Scripts.Config;
using Radial.Radial.Scripts.Infrastructure.Services.Factory;
using UnityEngine;

namespace Radial.Radial.Scripts.Levels
{
    public class LevelAssembler
    {
        private readonly LevelRoot _root;
        private readonly ISceneFactory _factory;

        public LevelAssembler(LevelRoot root, ISceneFactory factory)
        {
            _root = root;
            _factory = factory;
        }

        public float StartY => _root.transform.position.y;

        public float Assemble(LevelLayout layout, List<Block> blocks)
        {
            float y = StartY + layout.startOffset;
            foreach (var entry in layout.blocks) y = Place(entry, y + entry.gapBefore, blocks);
            float finishY = y + layout.finishGap;
            _root.Finish.position = new Vector3(0f, finishY, 0f);
            return finishY;
        }

        private float Place(LevelLayout.Entry entry, float y, List<Block> blocks)
        {
            var block = Spawn(entry, y);
            blocks.Add(block);
            return y + block.Length;
        }

        private Block Spawn(LevelLayout.Entry entry, float y)
        {
            var position = new Vector3(entry.offsetX, y, 0f);
            var block = _factory.Create(entry.block, position, Quaternion.identity, _root.transform);
            block.name = entry.block.name;
            return block;
        }
    }
}
