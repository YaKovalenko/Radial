using System;
using Radial.Radial.Scripts.Core;
using Radial.Radial.Scripts.Destruction;
using Radial.Radial.Scripts.Infrastructure.Services.Updater;
using Zenject;

namespace Radial.Radial.Scripts.Infrastructure
{
    public class GameplayBootstrapper : IInitializable, IDisposable
    {
        private readonly GameLoop _gameLoop;
        private readonly SwallowAnimator _swallow;
        private readonly IJuggler _juggler;

        public GameplayBootstrapper(GameLoop gameLoop, SwallowAnimator swallow, IJuggler juggler)
        {
            _gameLoop = gameLoop;
            _swallow = swallow;
            _juggler = juggler;
        }

        public void Initialize()
        {
            _gameLoop.Initialize();
            _juggler.AddUpdateHandler(_gameLoop);
            _juggler.AddUpdateHandler(_swallow);
            _juggler.AddLateUpdateHandler(_gameLoop);
        }

        public void Dispose()
        {
            _juggler.RemoveUpdateHandler(_gameLoop);
            _juggler.RemoveUpdateHandler(_swallow);
            _juggler.RemoveLateUpdateHandler(_gameLoop);
        }
    }
}
