using Radial.Radial.Scripts.Diagnostics;
using Radial.Radial.Scripts.Infrastructure.GameMachine;
using Radial.Radial.Scripts.Infrastructure.GameMachine.States;
using Radial.Radial.Scripts.Infrastructure.Services;
using Radial.Radial.Scripts.Infrastructure.Services.LevelManagement;
using Radial.Radial.Scripts.Infrastructure.Services.SaveLoadSystem;
using Radial.Radial.Scripts.Infrastructure.Services.SaveMigration;
using Radial.Radial.Scripts.Infrastructure.Services.SceneManagement;
using Radial.Radial.Scripts.Infrastructure.Services.StaticData;
using Radial.Radial.Scripts.Infrastructure.Services.Updater;
using Radial.Radial.Scripts.StaticData;
using UnityEngine;
using Zenject;

namespace Radial.Radial.Scripts.Infrastructure
{
    public class ServicesInstaller : MonoInstaller
    {
        [SerializeField] private StaticDataStorage _staticData;
        [SerializeField] private Juggler _juggler;

        public override void InstallBindings()
        {
            BindGameStateMachine();
            BindGameStates();
            BindStaticData();
            BindSaveSystem();
            BindSceneLoader();
            BindLevelService();
            BindJuggler();
            BindInitializers();
            Container.BindInterfacesAndSelfTo<PerfMonitor>().AsSingle();
        }

        private void BindGameStateMachine()
        {
            Container.Bind<IStateFactory>().To<StateFactory>().AsSingle();
            Container.Bind<IGameStateMachine>().To<GameStateMachine>().AsSingle();
        }

        private void BindGameStates()
        {
            Container.Bind<BootstrapState>().AsSingle();
            Container.Bind<MainMenuState>().AsSingle();
            Container.Bind<GameLoopState>().AsSingle();
            Container.Bind<GameWinState>().AsSingle();
            Container.Bind<GameLoseState>().AsSingle();
        }

        private void BindStaticData()
        {
            Container.BindInstance(_staticData);
            Container.Bind<IStaticDataService>().To<StaticDataService>().AsSingle();
        }

        private void BindSaveSystem()
        {
            Container.Bind<ISaveBackend>().To<FileSaveBackend>().AsSingle();
            Container.Bind<ISaveMigrator>().To<DefaultSaveMigrator>().AsSingle();
            Container.Bind<ISaveStorage>().To<JsonSaveStorage>().AsSingle();
            Container.Bind<ISaveSystem>().To<SaveSystem>().AsSingle();
            Container.Bind<LegacyPrefsSaveMigration>().AsSingle();
        }

        private void BindSceneLoader() => Container.Bind<ISceneLoadService>().To<SceneLoadService>().AsSingle();

        private void BindLevelService() => Container.BindInterfacesTo<LevelService>().AsSingle();

        private void BindJuggler() => Container.Bind<IJuggler>().FromInstance(_juggler);

        private void BindInitializers()
        {
            Container.Bind<IInitializableService>().To<AppSettingsInitializer>().AsSingle();
            Container.Bind<IInitializableService>().To<SaveSystemInitializer>().AsSingle();
            Container.BindInterfacesTo<ServicesInitializer>().AsSingle();
        }
    }
}
