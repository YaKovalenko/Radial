using System;
using UnityEngine.SceneManagement;

namespace Radial.Radial.Scripts.Infrastructure.Services.SceneManagement
{
    public class SceneLoadService : ISceneLoadService
    {
        public event Action BeforeLevelUnload;

        public void LoadLevel(ScenesEnum scene, Action onLoaded = null)
        {
            BeforeLevelUnload?.Invoke();
            var operation = SceneManager.LoadSceneAsync((int)scene, LoadSceneMode.Single);
            if (onLoaded != null) operation.completed += _ => onLoaded();
        }
    }
}
