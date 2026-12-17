using System;
using Radial.Radial.Scripts.Data.Properties;
using Radial.Radial.Scripts.Infrastructure.Services.SaveLoadSystem;
using Radial.Radial.Scripts.Infrastructure.Services.SceneManagement;
using Radial.Radial.Scripts.Infrastructure.Services.StaticData;
using Radial.Radial.Scripts.Utils;

namespace Radial.Radial.Scripts.Infrastructure.Services.LevelManagement
{
    public class LevelService : ILevelService, ISaveable
    {
        private readonly ISceneLoadService _sceneLoadService;
        private readonly IStaticDataService _staticData;
        private readonly ISaveStorage _saveStorage;

        public LevelService(ISceneLoadService sceneLoadService, IStaticDataService staticData, ISaveStorage saveStorage)
        {
            _sceneLoadService = sceneLoadService;
            _staticData = staticData;
            _saveStorage = saveStorage;
        }

        public event Action LevelCompleted;

        public IntProperty LevelIndex { get; } = new IntProperty(0);

        public LevelDataInfo GetCurrentLevelInfo() => new LevelDataInfo(LevelIndex.Value);

        public void LoadCurrentLevel() => _sceneLoadService.LoadLevel(ScenesEnum.Radial_Prototype);

        public void LevelUp()
        {
            SetLevelIndex(LevelIndex.Value + 1);
            LevelCompleted?.Invoke();
            Save();
        }

        public void SetLevelIndex(int index) => LevelIndex.Value = index;

        public void Save()
        {
            var data = new LevelSaveData { LevelIndex = LevelIndex.Value };
            _saveStorage.Set(SaveConstants.LevelProgress, data.ToJson());
        }

        public void Load()
        {
            string json = _saveStorage.Get(SaveConstants.LevelProgress);
            SetLevelIndex(string.IsNullOrEmpty(json)
                ? _staticData.ForGameSettings().DefaultLevelIndex
                : json.Deserialize<LevelSaveData>().LevelIndex);
        }
    }
}
