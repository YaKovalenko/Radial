using System.Collections;
using NUnit.Framework;
using Radial.Radial.Scripts.Core;
using Radial.Radial.Scripts.Infrastructure.GameMachine;
using Radial.Radial.Scripts.Infrastructure.GameMachine.States;
using Radial.Radial.Scripts.Infrastructure.Services.LevelManagement;
using Radial.Radial.Scripts.Infrastructure.Services.SceneManagement;
using Radial.Radial.Scripts.UI.Main;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Zenject;

namespace Radial.Tests
{
    public class BootstrapTests
    {
        [UnityTest]
        public IEnumerator Bootstrap_LoadsCurrentLevel_InMainMenuState()
        {
            ProjectContext.Instance.Container.Resolve<ILevelService>().SetLevelIndex(0);
            SceneManager.LoadScene((int)ScenesEnum.Bootstrap);
            int gameplay = (int)ScenesEnum.Radial_Prototype;
            for (int i = 0; i < 120 && SceneManager.GetActiveScene().buildIndex != (int)ScenesEnum.Bootstrap; i++) yield return null;
            for (int i = 0; i < 120 && SceneManager.GetActiveScene().buildIndex != gameplay; i++) yield return null;
            yield return null;
            Assert.AreEqual(gameplay, SceneManager.GetActiveScene().buildIndex);
            var states = ProjectContext.Instance.Container.Resolve<IGameStateMachine>();
            Assert.IsTrue(states.IsActive<MainMenuState>());
            var scene = Object.FindAnyObjectByType<SceneContext>().Container;
            Assert.AreEqual(GameState.Ready, scene.Resolve<GameLoop>().State);
            Assert.IsTrue(Object.FindFirstObjectByType<MainScreen>(FindObjectsInactive.Include).IsShown);
        }
    }
}
