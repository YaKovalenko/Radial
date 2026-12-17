using System.Collections.Generic;
using Radial.Radial.Scripts.Config;
using UnityEngine;

namespace Radial.Radial.Scripts.Levels
{
    public class LevelGenerator
    {
        private const int MaxTemplates = 8;

        private readonly LevelGeneratorConfig _config;
        private readonly BlockPicker _picker;

        public LevelGenerator(LevelGeneratorConfig config, BlockPicker picker)
        {
            _config = config;
            _picker = picker;
        }

        public LevelGeneratorConfig Config => _config;

        public static int Seed(int levelNumber, int salt) => unchecked(levelNumber * 486187739 + salt);

        public LevelLayout Generate(int levelNumber, List<string> templatesUsed = null)
        {
            var random = new System.Random(Seed(levelNumber, _config.seedSalt));
            var layout = CreateLayout(levelNumber);
            var cursor = new Cursor();
            for (int t = 0; t < MaxTemplates && cursor.Length < _config.minLength; t++)
                FillTemplate(PickTemplate(random, templatesUsed), t == 0, layout, cursor, random);
            return layout;
        }

        public BlockCategory? CategoryOf(Block block) => _picker.CategoryOf(block);

        private LevelTemplate PickTemplate(System.Random random, List<string> templatesUsed)
        {
            var template = _config.templates[random.Next(_config.templates.Count)];
            templatesUsed?.Add(template.name);
            return template;
        }

        private LevelLayout CreateLayout(int levelNumber)
        {
            var layout = ScriptableObject.CreateInstance<LevelLayout>();
            layout.name = $"Generated_{levelNumber:000}";
            layout.startOffset = _config.startOffset;
            layout.finishGap = _config.finishGap;
            return layout;
        }

        private void FillTemplate(LevelTemplate template, bool first, LevelLayout layout, Cursor cursor, System.Random random)
        {
            foreach (var slot in template.slots)
            {
                if (!first && cursor.Length >= _config.minLength) return;
                var entry = _picker.Pick(slot, cursor.Previous, random);
                if (entry == null) continue;
                layout.blocks.Add(new LevelLayout.Entry { block = entry.block, gapBefore = entry.gapBefore });
                cursor.Advance(entry);
            }
        }

        private class Cursor
        {
            public float Length { get; private set; }
            public Block Previous { get; private set; }

            public void Advance(BlockLibrary.Entry entry)
            {
                Length += entry.gapBefore + entry.block.Length;
                Previous = entry.block;
            }
        }
    }
}
