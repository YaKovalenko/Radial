using Radial.Radial.Scripts.Infrastructure.Services.LevelManagement;
using Radial.Radial.Scripts.Utils;
using UnityEngine;

namespace Radial.Radial.Scripts.Infrastructure.Services.SaveLoadSystem
{
    public class LegacyPrefsSaveMigration
    {
        private const string MigrationDoneValue = "1";
        private const string LegacyLevelIndexKey = "Radial.LevelIndex";

        private readonly ISaveStorage _storage;

        public LegacyPrefsSaveMigration(ISaveStorage storage) => _storage = storage;

        public void TryMigrate()
        {
            _storage.Load();
            if (_storage.Get(SaveConstants.PrefsMigrationDone) == MigrationDoneValue) return;
            MigrateLevelIndex();
            _storage.Set(SaveConstants.PrefsMigrationDone, MigrationDoneValue);
            DebugLogger.DebugLog("[LegacyPrefsSaveMigration] Prefs data migrated into save system.");
        }

        private void MigrateLevelIndex()
        {
            if (!PlayerPrefs.HasKey(LegacyLevelIndexKey) || !string.IsNullOrEmpty(_storage.Get(SaveConstants.LevelProgress))) return;
            var data = new LevelSaveData { LevelIndex = PlayerPrefs.GetInt(LegacyLevelIndexKey) };
            _storage.Set(SaveConstants.LevelProgress, data.ToJson(), false);
        }
    }
}
