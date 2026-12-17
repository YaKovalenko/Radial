using Radial.Radial.Scripts.Config;
using Radial.Radial.Scripts.Infrastructure.Services.LevelManagement;

namespace Radial.Radial.Scripts.Levels
{
    public class LevelProgress
    {
        private readonly LevelSequence _sequence;
        private readonly LevelGenerator _generator;
        private readonly ILevelService _levels;
        private LevelLayout _current;

        public LevelProgress(LevelSequence sequence, LevelGenerator generator, ILevelService levels)
        {
            _sequence = sequence;
            _generator = generator;
            _levels = levels;
        }

        public int Index => _levels.LevelIndex.Value;
        public int Number => Index + 1;
        public int StaticCount => _sequence.levels.Count;
        public bool IsGenerated => Index >= StaticCount;
        public LevelLayout CurrentLayout => _current ??= Load();

        private LevelLayout Load() => IsGenerated ? _generator.Generate(Number) : _sequence.levels[Index];
    }
}
