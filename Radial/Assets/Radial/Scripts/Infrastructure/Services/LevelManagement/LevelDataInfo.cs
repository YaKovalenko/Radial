namespace Radial.Radial.Scripts.Infrastructure.Services.LevelManagement
{
    public readonly struct LevelDataInfo
    {
        public readonly int LevelNumber;
        public readonly int LevelIndex;

        public LevelDataInfo(int levelIndex)
        {
            LevelIndex = levelIndex;
            LevelNumber = levelIndex + 1;
        }
    }
}
