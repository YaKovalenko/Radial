using System;
using System.Collections.Generic;

namespace Radial.Radial.Scripts.Config
{
    [Serializable]
    public class LevelTemplate
    {
        public string name;
        public List<BlockCategory> slots = new List<BlockCategory>();
    }
}
