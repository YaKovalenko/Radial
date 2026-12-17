using System.Collections.Generic;
using Zenject;

namespace Radial.Radial.Scripts.Infrastructure.Services
{
    public class ServicesInitializer : IInitializable
    {
        private readonly List<IInitializableService> _services;

        public ServicesInitializer(List<IInitializableService> services)
        {
            _services = services;
            _services.Sort((a, b) => b.InitializationOrder.CompareTo(a.InitializationOrder));
        }

        public void Initialize()
        {
            foreach (var service in _services) service.Initialize();
        }
    }
}
