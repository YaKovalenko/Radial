using System.Collections.Generic;
using UnityEngine;

namespace Radial
{
    /// <summary>
    /// Builds a level from the block library: the seed comes from the level number, so the same level always gets the
    /// same combination (Retry and reloading repeat it; the next level gets a new one). A template is chosen by the seed,
    /// each slot gets a random block of its category; when the level is still too short the next template continues it.
    /// </summary>
    public class LevelGenerator
    {
        const int MaxTemplates = 8;

        readonly LevelGeneratorConfig _config;
        readonly List<BlockLibrary.Entry> _candidates = new List<BlockLibrary.Entry>(16);

        public LevelGenerator(LevelGeneratorConfig config) => _config = config;

        public LevelGeneratorConfig Config => _config;

        public static int Seed(int levelNumber, int salt) => unchecked(levelNumber * 486187739 + salt);

        /// <param name="levelNumber">1-based level number.</param>
        /// <param name="templatesUsed">Optional: receives the names of the templates in order.</param>
        public LevelLayout Generate(int levelNumber, List<string> templatesUsed = null)
        {
            var rng = new System.Random(Seed(levelNumber, _config.seedSalt));
            var layout = ScriptableObject.CreateInstance<LevelLayout>();
            layout.name = $"Generated_{levelNumber:000}";
            layout.startOffset = _config.startOffset;
            layout.finishGap = _config.finishGap;

            float length = 0f;
            Block previous = null;
            for (int t = 0; t < MaxTemplates && length < _config.minLength && _config.templates.Count > 0; t++)
            {
                var template = _config.templates[rng.Next(_config.templates.Count)];
                templatesUsed?.Add(template.name);
                for (int s = 0; s < template.slots.Count; s++)
                {
                    // the first template is always used whole; later ones only as far as the length needs
                    if (t > 0 && length >= _config.minLength) break;
                    var entry = Pick(template.slots[s], previous, rng);
                    if (entry == null) continue;
                    layout.blocks.Add(new LevelLayout.Entry { block = entry.block, gapBefore = entry.gapBefore });
                    length += entry.gapBefore + entry.block.Length;
                    previous = entry.block;
                }
            }
            return layout;
        }

        BlockLibrary.Entry Pick(BlockCategory category, Block previous, System.Random rng)
        {
            _candidates.Clear();
            foreach (var e in _config.library.blocks)
                if (e.block && e.category == category && e.block != previous) _candidates.Add(e);
            if (_candidates.Count == 0) // only the previous block fits: allow a repeat rather than an empty slot
                foreach (var e in _config.library.blocks)
                    if (e.block && e.category == category) _candidates.Add(e);
            return _candidates.Count > 0 ? _candidates[rng.Next(_candidates.Count)] : null;
        }

        public BlockCategory? CategoryOf(Block block)
        {
            foreach (var e in _config.library.blocks) if (e.block == block) return e.category;
            return null;
        }
    }
}
