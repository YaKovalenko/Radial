using Radial.Radial.Scripts.Infrastructure.GameMachine.States;
using Radial.Radial.Scripts.Infrastructure.Services.LevelManagement;
using Radial.Radial.Scripts.Utils.Disposables;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace Radial.Radial.Scripts.UI.Win
{
    public class WinScreen : StateScreenBase<GameWinState>
    {
        [SerializeField] private Button _continueButton;

        private ILevelService _levelService;

        public void Setup(Button continueButton) => _continueButton = continueButton;

        [Inject]
        public void Construct(ILevelService levelService) => _levelService = levelService;

        protected override void OnStateEnter() => Trash.Retain(_continueButton.onClick.Subscribe(Continue));

        private void Continue()
        {
            Trash.Dispose();
            _levelService.LevelUp();
            _levelService.LoadCurrentLevel();
        }
    }
}
