using UnityEngine;
using Zenject;

namespace Radial
{
    /// <summary>Registers the gameplay scene's dependencies. No game logic here.</summary>
    public class GameplayInstaller : MonoInstaller
    {
        [Header("Configuration")]
        [SerializeField] GameplayTuning tuning;
        [SerializeField] LevelSequence levelSequence;
        [SerializeField] LevelGeneratorConfig generatorConfig;

        [Header("Scene")]
        [SerializeField] Camera gameplayCamera;
        [SerializeField] CameraFollow cameraFollow;
        [SerializeField] Balloon balloon;
        [SerializeField] VortexView vortexView;
        [SerializeField] LevelRoot levelRoot;
        [SerializeField] DebrisSwarm debris;

        public void Setup(GameplayTuning t, LevelSequence sequence, LevelGeneratorConfig generator, Camera cam, CameraFollow follow, Balloon b, VortexView v, LevelRoot root, DebrisSwarm chips)
        {
            tuning = t; levelSequence = sequence; generatorConfig = generator; gameplayCamera = cam; cameraFollow = follow; balloon = b; vortexView = v; levelRoot = root; debris = chips;
        }

        public override void InstallBindings()
        {
            Container.BindInstance(tuning);
            Container.BindInstance(levelSequence);
            Container.BindInstance(generatorConfig);

            Container.BindInstance(gameplayCamera);
            Container.BindInstance(cameraFollow);
            Container.BindInstance(balloon);
            Container.BindInstance(vortexView);
            Container.BindInstance(levelRoot);
            Container.BindInstance(debris);

            Container.Bind<LevelGenerator>().AsSingle();
            Container.Bind<LevelProgress>().AsSingle();
            Container.Bind<LevelNavigator>().AsSingle();
            Container.Bind<IPointerInput>().To<PointerInput>().AsSingle();
            Container.Bind<AttemptState>().AsSingle();
            Container.Bind<Level>().AsSingle();
            Container.Bind<VortexController>().AsSingle();
            Container.Bind<AbsorptionSystem>().AsSingle();
            Container.BindInterfacesAndSelfTo<GameLoop>().AsSingle();
            Container.BindInterfacesTo<GameplayBootstrapper>().AsSingle();
        }
    }
}
