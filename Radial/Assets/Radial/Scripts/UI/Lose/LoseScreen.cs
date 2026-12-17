using Radial.Radial.Scripts.Infrastructure.GameMachine.States;
using Radial.Radial.Scripts.Infrastructure.Services.LevelManagement;
using Radial.Radial.Scripts.Utils.Disposables;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace Radial.Radial.Scripts.UI.Lose
{
    public class LoseScreen : StateScreenBase<GameLoseState>
    {
        [SerializeField] private Button _restartButton;

        private ILevelService _levelService;

        public void Setup(Button restartButton) => _restartButton = restartButton;

        [Inject]
        public void Construct(ILevelService levelService) => _levelService = levelService;

        protected override void OnStateEnter() => Trash.Retain(_restartButton.onClick.Subscribe(Restart));

        private void Restart()
        {
            Trash.Dispose();
            _levelService.LoadCurrentLevel();
        }
    }
}
