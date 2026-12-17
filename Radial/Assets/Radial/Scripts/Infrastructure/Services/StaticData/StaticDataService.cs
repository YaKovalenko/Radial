using Radial.Radial.Scripts.Config;
using Radial.Radial.Scripts.Data.DataTypes;
using Radial.Radial.Scripts.StaticData;

namespace Radial.Radial.Scripts.Infrastructure.Services.StaticData
{
    public class StaticDataService : IStaticDataService
    {
        private readonly StaticDataStorage _storage;

        public StaticDataService(StaticDataStorage storage) => _storage = storage;

        public GameSettings ForGameSettings() => _storage.GetData<GameSettingsHolder>().GameSettings;

        public GameplayTuning ForTuning() => _storage.GetData<GameplayTuning>();

        public LevelSequence ForLevelSequence() => _storage.GetData<LevelSequence>();

        public LevelGeneratorConfig ForLevelGenerator() => _storage.GetData<LevelGeneratorConfig>();
    }
}
