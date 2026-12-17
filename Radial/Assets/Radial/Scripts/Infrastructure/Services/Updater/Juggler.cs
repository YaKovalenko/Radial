using System.Collections.Generic;
using UnityEngine;

namespace Radial.Radial.Scripts.Infrastructure.Services.Updater
{
    public class Juggler : MonoBehaviour, IJuggler
    {
        private readonly List<IUpdatable> _update = new List<IUpdatable>();
        private readonly List<IFixedUpdatable> _fixedUpdate = new List<IFixedUpdatable>();
        private readonly List<ILateUpdatable> _lateUpdate = new List<ILateUpdatable>();

        public void AddUpdateHandler(IUpdatable updatable) => _update.Add(updatable);

        public void AddFixedUpdateHandler(IFixedUpdatable fixedUpdatable) => _fixedUpdate.Add(fixedUpdatable);

        public void AddLateUpdateHandler(ILateUpdatable lateUpdatable) => _lateUpdate.Add(lateUpdatable);

        public void RemoveUpdateHandler(IUpdatable updatable) => _update.Remove(updatable);

        public void RemoveFixedUpdateHandler(IFixedUpdatable fixedUpdatable) => _fixedUpdate.Remove(fixedUpdatable);

        public void RemoveLateUpdateHandler(ILateUpdatable lateUpdatable) => _lateUpdate.Remove(lateUpdatable);

        private void Update()
        {
            for (int i = 0; i < _update.Count; i++) _update[i].OnUpdate();
        }

        private void FixedUpdate()
        {
            for (int i = 0; i < _fixedUpdate.Count; i++) _fixedUpdate[i].OnFixedUpdate();
        }

        private void LateUpdate()
        {
            for (int i = 0; i < _lateUpdate.Count; i++) _lateUpdate[i].OnLateUpdate();
        }
    }
}
