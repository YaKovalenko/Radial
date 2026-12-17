using System;
using System.Collections.Generic;
using Radial.Radial.Scripts.Infrastructure.Services.SaveMigration;
using Radial.Radial.Scripts.Utils;

namespace Radial.Radial.Scripts.Infrastructure.Services.SaveLoadSystem
{
    public class JsonSaveStorage : ISaveStorage
    {
        private readonly ISaveBackend _backend;
        private readonly ISaveMigrator _migrator;
        private Dictionary<string, string> _data = new Dictionary<string, string>();

        public JsonSaveStorage(ISaveBackend backend, ISaveMigrator migrator)
        {
            _backend = backend;
            _migrator = migrator;
        }

        public void Load()
        {
            try
            {
                _data = Read();
            }
            catch (Exception exception)
            {
                DebugLogger.DebugError("Failed to load save data: " + exception.Message);
                _data = new Dictionary<string, string>();
            }
        }

        public void Save()
        {
            try
            {
                _backend.Write(SaveFile.From(_data).ToJson());
            }
            catch (Exception exception)
            {
                DebugLogger.DebugError("Failed to save data: " + exception.Message);
            }
        }

        public void Set(string key, string value, bool saveImmediately = true)
        {
            _data[key] = value;
            if (saveImmediately) Save();
        }

        public string Get(string key, string fallback = null) => _data.TryGetValue(key, out string value) ? value : fallback;

        public void Clear()
        {
            _backend.Delete();
            _data = new Dictionary<string, string>();
        }

        private Dictionary<string, string> Read()
        {
            string json = _backend.Read();
            if (string.IsNullOrEmpty(json)) return new Dictionary<string, string>();
            var file = json.Deserialize<SaveFile>();
            if (file.Version == SaveConstants.SaveVersion) return file.ToDictionary();
            var migrated = _migrator.Migrate(file.ToDictionary(), file.Version, SaveConstants.SaveVersion);
            _backend.Write(SaveFile.From(migrated).ToJson());
            return migrated;
        }
    }
}
