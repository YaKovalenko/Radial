using Radial.Radial.Scripts.StaticData;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Radial.Radial.Scripts.Config
{
    [CreateAssetMenu(menuName = "Radial/Level Generator Config", fileName = "LevelGeneratorConfig")]
    public class LevelGeneratorConfig : StaticDataObject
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
