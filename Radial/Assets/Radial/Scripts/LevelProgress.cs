using UnityEngine;

namespace Radial
{
    /// <summary>
    /// Which level is being played; persisted between scene loads and sessions. The authored static levels come first,
    /// in their fixed order; after them every level is generated from its number.
    /// </summary>
    public class LevelProgress
    {
        public const string PrefsKey = "Radial.LevelIndex";

        readonly LevelSequence _sequence;
        readonly LevelGenerator _generator;
        LevelLayout _current;

        public LevelProgress(LevelSequence sequence, LevelGenerator generator)
        {
            _sequence = sequence;
            _generator = generator;
            Index = Mathf.Max(0, PlayerPrefs.GetInt(PrefsKey, 0));
        }

        public int Index { get; private set; }
        public int Number => Index + 1;
        public int StaticCount => _sequence.levels.Count;
        public bool IsGenerated => Index >= StaticCount;

        /// <summary>The layout of this level; a generated one is made once and kept, so Retry replays the same combination.</summary>
        public LevelLayout CurrentLayout => _current ? _current : (_current = IsGenerated ? _generator.Generate(Number) : _sequence.levels[Index]);

        /// <summary>Select the next level and remember it.</summary>
        public void SelectNext()
        {
            Index++;
            _current = null;
            PlayerPrefs.SetInt(PrefsKey, Index);
            PlayerPrefs.Save();
        }
    }
}
