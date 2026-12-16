using UnityEngine;

namespace Radial
{
    /// <summary>Which level of the sequence is being played; persisted between scene loads and sessions.</summary>
    public class LevelProgress
    {
        public const string PrefsKey = "Radial.LevelIndex";

        readonly LevelSequence _sequence;

        public LevelProgress(LevelSequence sequence)
        {
            _sequence = sequence;
            Index = Mathf.Clamp(PlayerPrefs.GetInt(PrefsKey, 0), 0, Mathf.Max(0, sequence.levels.Count - 1));
        }

        public int Index { get; private set; }
        public int Count => _sequence.levels.Count;
        public int Number => Index + 1;
        public LevelLayout CurrentLayout => _sequence.levels[Index];

        /// <summary>Select the next level (after the last one the sequence starts over) and remember it.</summary>
        public void SelectNext()
        {
            Index = (Index + 1) % Count;
            PlayerPrefs.SetInt(PrefsKey, Index);
            PlayerPrefs.Save();
        }
    }
}
