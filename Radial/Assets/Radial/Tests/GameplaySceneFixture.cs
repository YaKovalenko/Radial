using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Radial.Radial.Scripts.Balloon;
using Radial.Radial.Scripts.Config;
using Radial.Radial.Scripts.Core;
using Radial.Radial.Scripts.Destruction;
using Radial.Radial.Scripts.Diagnostics;
using Radial.Radial.Scripts.Levels;
using Radial.Radial.Scripts.Obstacles;
using Radial.Radial.Scripts.Vortex;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Radial.Radial.Scripts.Infrastructure.Services.LevelManagement;
using Radial.Radial.Scripts.Infrastructure.Services.SaveLoadSystem;
using Zenject;

namespace Radial.Tests
{
    public abstract class GameplaySceneFixture
    {
        protected const string SceneName = "Radial_Prototype";

        protected DiContainer Container;
        protected BalloonSensor Sensor;
        protected GameLoop Loop;
        protected VortexController Vortex;
        protected VortexView VortexView;
        protected AbsorptionSystem Absorption;
        protected GameplayTuning Tuning;
        protected Balloon Balloon;
        protected Level Level;

        GameplayTuning _tuningBackup;
        InputSettings.BackgroundBehavior _bg;
        InputSettings.EditorInputBehaviorInPlayMode _ed;

        [SetUp]
        public void BaseSetUp()
        {
            var s = InputSystem.settings;
            _bg = s.backgroundBehavior;
            _ed = s.editorInputBehaviorInPlayMode;
            s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Application.targetFrameRate = 60;
        }

        [TearDown]
        public void BaseTearDown()
        {
            if (Tuning && _tuningBackup) JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(_tuningBackup), Tuning);
            if (_tuningBackup) Object.Destroy(_tuningBackup);
            Application.targetFrameRate = -1;
            ResetSavedLevel();
            Time.timeScale = 1f;
            InputSystem.settings.backgroundBehavior = _bg;
            InputSystem.settings.editorInputBehaviorInPlayMode = _ed;
        }

        protected static ILevelService Levels => ProjectContext.Instance.Container.Resolve<ILevelService>();

        protected static void ResetSavedLevel()
        {
            Levels.SetLevelIndex(0);
            ((ISaveable)Levels).Save();
        }

        protected static IEnumerator WaitForReload(SceneContext previous)
        {
            for (int i = 0; i < 120 && (Object.FindFirstObjectByType<SceneContext>() == previous || !Object.FindFirstObjectByType<SceneContext>()); i++) yield return null;
            yield return null;
        }

        protected IEnumerator LoadScene(bool acceptInput = false, bool start = false, int levelIndex = 0)
        {
            var levels = Levels;
            yield return null;
            levels.SetLevelIndex(levelIndex);
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;
            var context = Object.FindFirstObjectByType<SceneContext>();
            Assert.IsNotNull(context, "scene has a SceneContext");
            Container = context.Container;
            Loop = Container.Resolve<GameLoop>();
            Vortex = Container.Resolve<VortexController>();
            VortexView = Container.Resolve<VortexView>();
            Absorption = Container.Resolve<AbsorptionSystem>();
            Tuning = Container.Resolve<GameplayTuning>();
            Balloon = Container.Resolve<Balloon>();
            Level = Container.Resolve<Level>();
            Sensor = Container.Resolve<BalloonSensor>();
            if (!_tuningBackup) _tuningBackup = Object.Instantiate(Tuning);
            Tuning.dragPrediction = 0f;
            Vortex.AcceptInput = acceptInput;
            Assert.AreEqual(GameState.Ready, Loop.State, "scene starts Ready");
            if (start) Loop.StartAttempt();
        }

        protected static IEnumerator TwoFrames() { yield return null; yield return null; }

        protected void Swallow(Fragment cell)
        {
            cell.Capture();
            Container.Resolve<SwallowAnimator>().Begin(cell);
        }

        protected void BotStep(float maxSpeed = Autopilot.DefaultSpeed) => Container.Resolve<Autopilot>().Step(Time.deltaTime, maxSpeed);

        protected IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                if (Time.timeScale == 0f) yield break;
                yield return null;
            }
        }

        protected IEnumerator StartParked(int levelIndex = 0)
        {
            yield return LoadScene(levelIndex: levelIndex);
            Loop.StartAttempt();
            Balloon.Rising = false;
            yield return null;
        }

        protected List<T> Obstacles<T>() where T : Obstacle
        {
            var list = new List<T>();
            foreach (var o in Level.Obstacles) if (o is T t) list.Add(t);
            return list;
        }

        protected Piece FindPiece(string name, float maxY = float.MaxValue)
        {
            foreach (var p in Level.Pieces) if (p.name == name && p.transform.position.y < maxY) return p;
            Assert.Fail($"no piece {name}");
            return null;
        }

        protected void CapturePiece(Obstacle o, string name)
        {
            int n = 0;
            foreach (var f in o.GetComponentsInChildren<Fragment>(true))
                if (f.PieceName == name) { Swallow(f); n++; }
            Assert.Greater(n, 0, $"{o.name} has no {name}");
        }

        protected void TeleportHole(Vector3 p)
        {
            Vortex.MoveTo(p);
            Absorption.Reset();
        }

        protected void TeleportBalloon(Vector3 p)
        {
            var body = Balloon.GetComponent<Rigidbody>();
            Balloon.transform.position = p;
            body.position = p;
            Physics.SyncTransforms();
        }

        protected IEnumerator RunUntilFinished(float timeoutSeconds, bool bot)
        {
            float t = 0f;
            while (Loop.State == GameState.Playing && t < timeoutSeconds)
            {
                if (bot) BotStep();
                t += Time.deltaTime;
                yield return null;
            }
        }
    }
}
