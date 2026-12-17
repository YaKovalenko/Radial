using System.Collections.Generic;

namespace Radial.Radial.Scripts.Infrastructure.Services.SaveLoadSystem
{
    public class SaveSystem : ISaveSystem
    {
        private readonly List<ISaveable> _saveables;
        private readonly List<ISaveHooks> _hooks;
        private readonly ISaveStorage _storage;

        public SaveSystem(List<ISaveable> saveables, List<ISaveHooks> hooks, ISaveStorage storage)
        {
            _saveables = saveables;
            _hooks = hooks;
            _storage = storage;
        }

        public void SaveAll()
        {
            foreach (var hook in _hooks) hook.OnBeforeSave();
            foreach (var saveable in _saveables) saveable.Save();
            _storage.Save();
            foreach (var hook in _hooks) hook.OnAfterSave();
        }

        public void LoadAll()
        {
            foreach (var hook in _hooks) hook.OnBeforeLoad();
            _storage.Load();
            foreach (var saveable in _saveables) saveable.Load();
            foreach (var hook in _hooks) hook.OnAfterLoad();
        }
    }
}
