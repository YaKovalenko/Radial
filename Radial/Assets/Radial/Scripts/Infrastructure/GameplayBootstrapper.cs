using UnityEngine;
using Zenject;

namespace Radial
{
    /// <summary>Single entry point of the gameplay scene: runs after all bindings and injections are done.</summary>
    public class GameplayBootstrapper : IInitializable
    {
        readonly GameLoop _gameLoop;

        public GameplayBootstrapper(GameLoop gameLoop) => _gameLoop = gameLoop;

        public void Initialize()
        {
            // Mobile players default to 30 fps: up to 33 ms between the finger and the hole. Run at the display rate.
            Application.targetFrameRate = TargetFrameRate();
            QualitySettings.maxQueuedFrames = 1; // the CPU may not run ahead of the GPU: the frame shows the latest touch
            _gameLoop.Initialize();
        }

        public static int TargetFrameRate() =>
            Mathf.Max(60, Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value));
    }
}
