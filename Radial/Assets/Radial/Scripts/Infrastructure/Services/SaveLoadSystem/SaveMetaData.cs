using System;
using UnityEngine;

namespace Radial.Radial.Scripts.Infrastructure.Services.SaveLoadSystem
{
    [Serializable]
    public class SaveMetaData
    {
        public string SavedAtUtc;
        public string AppVersion;

        public static SaveMetaData Create() => new SaveMetaData
        {
            SavedAtUtc = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss"),
            AppVersion = Application.version,
        };
    }
}
