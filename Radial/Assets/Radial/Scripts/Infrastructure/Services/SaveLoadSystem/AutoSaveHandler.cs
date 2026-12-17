using Radial.Radial.Scripts.Utils;
using UnityEngine;
using Zenject;

namespace Radial.Radial.Scripts.Infrastructure.Services.SaveLoadSystem
{
    public class AutoSaveHandler : MonoBehaviour
    {
        private ISaveSystem _saveSystem;

        [Inject]
        public void Construct(ISaveSystem saveSystem) => _saveSystem = saveSystem;

        private void OnApplicationQuit() => Save("quitting");

        private void OnApplicationPause(bool pause)
        {
            if (pause) Save("paused");
        }

        private void Save(string reason)
        {
            DebugLogger.DebugLog($"[AutoSave] Application {reason}. Saving data...");
            _saveSystem.SaveAll();
        }
    }
}
