using UnityEngine;
using Zenject;

namespace Radial.Radial.Scripts.Infrastructure.Services.Factory
{
    public class SceneFactory : ISceneFactory
    {
        private readonly DiContainer _container;

        public SceneFactory(DiContainer container) => _container = container;

        public T CreateInstance<T>() where T : class => _container.Instantiate<T>();

        public T Create<T>(T prefab, Vector3 position, Quaternion rotation, Transform parent) where T : Component =>
            _container.InstantiatePrefabForComponent<T>(prefab, position, rotation, parent);
    }
}
