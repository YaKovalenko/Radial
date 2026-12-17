using Radial.Radial.Scripts.Config;
using Radial.Radial.Scripts.Data.DataTypes;

namespace Radial.Radial.Scripts.Infrastructure.Services.StaticData
{
    public interface IStaticDataService
    {
        GameSettings ForGameSettings();
        GameplayTuning ForTuning();
        LevelSequence ForLevelSequence();
        LevelGeneratorConfig ForLevelGenerator();
    }
}
