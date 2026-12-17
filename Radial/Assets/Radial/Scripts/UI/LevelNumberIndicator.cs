using Radial.Radial.Scripts.Infrastructure.Services.LevelManagement;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace Radial.Radial.Scripts.UI
{
    public class LevelNumberIndicator : MonoBehaviour
    {
        [SerializeField] private Text _levelNumber;
        [SerializeField] private string _format = "LEVEL {0}";

        public void Setup(Text levelNumber) => _levelNumber = levelNumber;

        [Inject]
        public void Construct(ILevelService levelService) =>
            _levelNumber.text = string.Format(_format, levelService.GetCurrentLevelInfo().LevelNumber);
    }
}
