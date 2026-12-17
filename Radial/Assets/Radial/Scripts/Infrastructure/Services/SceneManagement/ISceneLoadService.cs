using System;

namespace Radial.Radial.Scripts.Infrastructure.Services.SceneManagement
{
    public interface ISceneLoadService
    {
        event Action BeforeLevelUnload;
        void LoadLevel(ScenesEnum scene, Action onLoaded = null);
    }
}
