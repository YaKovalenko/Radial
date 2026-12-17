using Radial.Radial.Scripts.Infrastructure.Services.LevelManagement;

namespace Radial.Radial.Scripts.Infrastructure.GameMachine.States
{
    public class BootstrapState : SimpleState
    {
        private readonly ILevelService _levelService;

        public BootstrapState(ILevelService levelService) => _levelService = levelService;

        public override void Enter()
        {
            base.Enter();
            _levelService.LoadCurrentLevel();
        }
    }
}
