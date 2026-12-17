using Radial.Radial.Scripts.Balloon;
using Radial.Radial.Scripts.Config;
using Radial.Radial.Scripts.Core;
using Radial.Radial.Scripts.Destruction;
using Radial.Radial.Scripts.Diagnostics;
using Radial.Radial.Scripts.Input;
using Radial.Radial.Scripts.Levels;
using Radial.Radial.Scripts.Vortex;
using Radial.Radial.Scripts.Infrastructure.Services.Factory;
using Radial.Radial.Scripts.Infrastructure.Services.StaticData;
using UnityEngine;
using Zenject;

namespace Radial.Radial.Scripts.Infrastructure
{
    public class GameplayInstaller : MonoInstaller
    {
        [SerializeField] private Camera _gameplayCamera;
        [SerializeField] private CameraFollow _cameraFollow;
        [SerializeField] private Balloon.Balloon _balloon;
        [SerializeField] private BalloonSensor _balloonSensor;
        [SerializeField] private FinishLine _finishLine;
        [SerializeField] private VortexView _vortexView;
        [SerializeField] private LevelRoot _levelRoot;
        [SerializeField] private PerfOverlay _perfOverlay;

        public override void InstallBindings()
        {
            BindConfiguration();
            BindScene();
            BindLevels();
            BindGameplay();
            BindDiagnostics();
        }

        private void BindConfiguration()
        {
            Container.Bind<GameplayTuning>().FromMethod(c => c.Container.Resolve<IStaticDataService>().ForTuning()).AsSingle();
            Container.Bind<LevelSequence>().FromMethod(c => c.Container.Resolve<IStaticDataService>().ForLevelSequence()).AsSingle();
            Container.Bind<LevelGeneratorConfig>().FromMethod(c => c.Container.Resolve<IStaticDataService>().ForLevelGenerator()).AsSingle();
            Container.Bind<ISceneFactory>().To<SceneFactory>().AsSingle();
        }

        private void BindScene()
        {
            Container.BindInstance(_gameplayCamera);
            Container.BindInstance(_cameraFollow);
            Container.BindInstance(_balloon);
            Container.BindInstance(_balloonSensor);
            Container.BindInstance(_finishLine);
            Container.BindInstance(_vortexView);
            Container.BindInstance(_levelRoot);
        }

        private void BindLevels()
        {
            Container.Bind<BlockPicker>().AsSingle();
            Container.Bind<LevelGenerator>().AsSingle();
            Container.Bind<LevelProgress>().AsSingle();
            Container.Bind<LevelAssembler>().AsSingle();
            Container.Bind<CellRegistry>().AsSingle();
            Container.Bind<Level>().AsSingle();
        }

        private void BindGameplay()
        {
            Container.Bind<IPointerInput>().To<PointerInput>().AsSingle();
            Container.Bind<AttemptState>().AsSingle();
            BindVortex();
            BindLoop();
        }

        private void BindVortex()
        {
            Container.Bind<ScreenPlane>().AsSingle();
            Container.Bind<VortexBounds>().AsSingle();
            Container.Bind<VortexController>().AsSingle();
            Container.Bind<SwallowAnimator>().AsSingle();
            Container.Bind<AbsorptionSystem>().AsSingle();
        }

        private void BindLoop()
        {
            Container.Bind<WorldReset>().AsSingle();
            Container.BindInterfacesAndSelfTo<AttemptFlow>().AsSingle();
            Container.Bind<ContactJudge>().AsSingle();
            Container.Bind<ProgressTracker>().AsSingle();
            Container.Bind<PlayFrame>().AsSingle();
            Container.Bind<GameLoop>().AsSingle();
            Container.BindInterfacesTo<GameStateRouter>().AsSingle();
            Container.BindInterfacesTo<GameplayBootstrapper>().AsSingle();
        }

        private void BindDiagnostics()
        {
            Container.Bind<Autopilot>().AsSingle();
            Container.QueueForInject(_perfOverlay);
#if RADIAL_BENCH
            Container.BindInterfacesTo<PerfBench>().AsSingle();
#endif
        }
    }
}
