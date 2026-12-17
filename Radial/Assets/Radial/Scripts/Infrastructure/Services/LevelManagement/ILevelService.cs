using System;
using Radial.Radial.Scripts.Data.Properties;

namespace Radial.Radial.Scripts.Infrastructure.Services.LevelManagement
{
    public interface ILevelService
    {
        event Action LevelCompleted;
        IntProperty LevelIndex { get; }
        LevelDataInfo GetCurrentLevelInfo();
        void LoadCurrentLevel();
        void LevelUp();
        void SetLevelIndex(int index);
    }
}
