using System;

namespace Radial.Radial.Scripts.Infrastructure.GameMachine.States
{
    public abstract class SimpleState : IState
    {
        public event Action Entered;
        public event Action Exited;

        public virtual void Enter() => Entered?.Invoke();

        public virtual void Exit() => Exited?.Invoke();
    }
}
