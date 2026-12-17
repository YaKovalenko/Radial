using System;
using UnityEngine;

namespace Radial.Radial.Scripts.Data.DataTypes
{
    [Serializable]
    public struct GameSettings
    {
        [Header("Levels settings")] public int DefaultLevelIndex;
    }
}
