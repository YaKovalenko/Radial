using System;

namespace Radial.Radial.Scripts.Infrastructure.GameMachine
{
    public interface IState : IExitableState
    {
        event Action Entered;
        event Action Exited;
        void Enter();
    }
}
