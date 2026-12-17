using Radial.Radial.Scripts.Infrastructure.Services;

namespace Radial.Radial.Scripts.Infrastructure.Services.SaveLoadSystem
{
    public class SaveSystemInitializer : IInitializableService
    {
        private readonly LegacyPrefsSaveMigration _migration;
        private readonly ISaveSystem _saveSystem;

        public SaveSystemInitializer(LegacyPrefsSaveMigration migration, ISaveSystem saveSystem)
        {
            _migration = migration;
            _saveSystem = saveSystem;
        }

        public int InitializationOrder => ServiceInitializationOrder.Save;

        public void Initialize()
        {
            _migration.TryMigrate();
            _saveSystem.LoadAll();
        }
    }
}
