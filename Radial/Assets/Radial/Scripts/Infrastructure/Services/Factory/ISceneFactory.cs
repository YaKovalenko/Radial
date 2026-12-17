using UnityEngine;

namespace Radial.Radial.Scripts.Infrastructure.Services.Factory
{
    public interface ISceneFactory
    {
        T CreateInstance<T>() where T : class;
        T Create<T>(T prefab, Vector3 position, Quaternion rotation, Transform parent) where T : Component;
    }
}
