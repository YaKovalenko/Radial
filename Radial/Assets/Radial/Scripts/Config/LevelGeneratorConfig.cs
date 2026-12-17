using System;
using System.Collections.Generic;
using UnityEngine;

namespace Radial
{
    /// <summary>A difficulty pattern, e.g. Easy → Medium → Easy. Each slot is filled with a random block of that category.</summary>
    [Serializable]
    public class LevelTemplate
    {
        public string name;
        public List<BlockCategory> slots = new List<BlockCategory>();
    }

    /// <summary>Settings of generated levels, which follow the static ones.</summary>
    [CreateAssetMenu(menuName = "Radial/Level Generator Config", fileName = "LevelGeneratorConfig")]
    public class LevelGeneratorConfig : ScriptableObject
    {
        public BlockLibrary library;
        public List<LevelTemplate> templates = new List<LevelTemplate>();
        [Tooltip("Blocks and gaps are added until the level is at least this long, world units (rise speed 2.1/s).")]
        public float minLength = 33f;
        public float startOffset = 4f;
        public float finishGap = 5f;
        [Tooltip("Mixed into the level number to get the seed: change it to reshuffle every generated level.")]
        public int seedSalt = 1337;
    }
}
