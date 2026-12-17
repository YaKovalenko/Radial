using Radial.Radial.Scripts.Data.DataTypes;
using UnityEngine;

namespace Radial.Radial.Scripts.StaticData
{
    [CreateAssetMenu(fileName = "GameSettings", menuName = "Radial/Game Settings")]
    public class GameSettingsHolder : StaticDataObject
    {
        [SerializeField] private GameSettings _gameSettings;

        public GameSettings GameSettings => _gameSettings;
    }
}
