using System.Collections.Generic;
using Radial.Radial.Scripts.Config;

namespace Radial.Radial.Scripts.Levels
{
    public class BlockPicker
    {
        private readonly LevelGeneratorConfig _config;
        private readonly List<BlockLibrary.Entry> _candidates = new List<BlockLibrary.Entry>(16);

        public BlockPicker(LevelGeneratorConfig config) => _config = config;

        public BlockLibrary.Entry Pick(BlockCategory category, Block previous, System.Random random)
        {
            Collect(category, previous);
            if (_candidates.Count == 0) Collect(category, null);
            return _candidates.Count > 0 ? _candidates[random.Next(_candidates.Count)] : null;
        }

        public BlockCategory? CategoryOf(Block block)
        {
            foreach (var entry in _config.library.blocks)
                if (entry.block == block) return entry.category;
            return null;
        }

        private void Collect(BlockCategory category, Block excluded)
        {
            _candidates.Clear();
            foreach (var entry in _config.library.blocks)
                if (entry.category == category && entry.block != excluded) _candidates.Add(entry);
        }
    }
}
