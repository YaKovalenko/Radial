using Zenject;

namespace Radial
{
    /// <summary>Single entry point of the gameplay scene: runs after all bindings and injections are done.</summary>
    public class GameplayBootstrapper : IInitializable
    {
        readonly GameLoop _gameLoop;

        public GameplayBootstrapper(GameLoop gameLoop) => _gameLoop = gameLoop;

        public void Initialize() => _gameLoop.Initialize();
    }
}
