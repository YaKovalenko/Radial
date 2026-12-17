using Radial.Radial.Scripts.Infrastructure.GameMachine;
using Radial.Radial.Scripts.Infrastructure.GameMachine.States;
using UnityEngine;
using Zenject;

namespace Radial.Radial.Scripts.Infrastructure
{
    public class GameBootstrapper : MonoBehaviour
    {
        private IGameStateMachine _stateMachine;

        [Inject]
        public void Construct(IGameStateMachine stateMachine) => _stateMachine = stateMachine;

        private void Start() => _stateMachine.Enter<BootstrapState>();
    }
}
