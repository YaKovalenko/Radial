using UnityEngine;
using Zenject;

namespace Radial
{
    /// <summary>Registers the gameplay scene's dependencies. No game logic here.</summary>
    public class GameplayInstaller : MonoInstaller
    {
        [Header("Configuration")]
        [SerializeField] GameplayTuning tuning;
        [SerializeField] LevelLayout levelLayout;

        [Header("Scene")]
        [SerializeField] Camera gameplayCamera;
        [SerializeField] CameraFollow cameraFollow;
        [SerializeField] Balloon balloon;
        [SerializeField] VortexView vortexView;
        [SerializeField] LevelRoot levelRoot;

        public void Setup(GameplayTuning t, LevelLayout layout, Camera cam, CameraFollow follow, Balloon b, VortexView v, LevelRoot root)
        {
            tuning = t; levelLayout = layout; gameplayCamera = cam; cameraFollow = follow; balloon = b; vortexView = v; levelRoot = root;
        }

        public override void InstallBindings()
        {
            Container.BindInstance(tuning);
            Container.BindInstance(levelLayout);

            Container.BindInstance(gameplayCamera);
            Container.BindInstance(cameraFollow);
            Container.BindInstance(balloon);
            Container.BindInstance(vortexView);
            Container.BindInstance(levelRoot);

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
