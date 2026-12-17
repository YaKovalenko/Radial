using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Zenject;

namespace Radial.Tests
{
    /// <summary>
    /// Loads the real gameplay scene through Play-mode scene loading (SceneContext builds the graph as in the game)
    /// and exposes the scene's objects from its container. Resolving from the container is test-only.
    /// </summary>
    public abstract class GameplaySceneFixture
    {
        protected const string SceneName = "Radial_Prototype";

        protected DiContainer Container;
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
            // batch-mode runs have no focused Game view: let device input through regardless of focus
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
            // tests may tweak the tuning asset; never leave the edits in the project asset
            if (Tuning && _tuningBackup) JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(_tuningBackup), Tuning);
            if (_tuningBackup) Object.Destroy(_tuningBackup);
            Application.targetFrameRate = -1;
            PlayerPrefs.DeleteKey(LevelProgress.PrefsKey);
            Time.timeScale = 1f;
            InputSystem.settings.backgroundBehavior = _bg;
            InputSystem.settings.editorInputBehaviorInPlayMode = _ed;
        }

        protected IEnumerator LoadScene(bool acceptInput = false, bool start = false, int levelIndex = 0)
        {
            PlayerPrefs.SetInt(LevelProgress.PrefsKey, levelIndex);
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null; // SceneContext installed, IInitializable ran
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
            if (!_tuningBackup) _tuningBackup = Object.Instantiate(Tuning);
            Tuning.dragPrediction = 0f; // exact 1:1 drag checks; the prediction test turns it on itself
            Vortex.AcceptInput = acceptInput;
            Assert.AreEqual(GameState.Ready, Loop.State, "scene starts Ready");
            if (start) Loop.StartAttempt();
        }

        // coroutines resume after Update but before LateUpdate (where the loop places the hole),
        // so after queuing input wait two frames: frame 1 reads it in Update and applies it in LateUpdate
        protected static IEnumerator TwoFrames() { yield return null; yield return null; }

        /// <summary>Simple autopilot: removes the lowest dangerous fragment in the balloon's corridor, at a finger-like speed.</summary>
        protected void BotStep(float maxSpeed = 35f)
        {
            float by = Balloon.transform.position.y;
            Fragment best = null;
            float bestY = float.MaxValue;
            var fragments = Level.Fragments;
            for (int i = 0; i < fragments.Count; i++)
            {
                var f = fragments[i];
                if (!f.IsDangerous) continue;
                var b = f.Collider.bounds;
                if (b.max.x < -1.3f || b.min.x > 1.3f) continue;
                if (b.max.y < by - 0.9f || b.min.y > by + 7f) continue;
                if (b.min.y < bestY) { bestY = b.min.y; best = f; }
            }
            Vector3 target = best
                ? new Vector3(Mathf.Clamp(best.Collider.bounds.center.x, -1.2f, 1.2f), best.Collider.bounds.center.y, 0f)
                : new Vector3(0f, by + 3f, 0f);
            Vortex.MoveTo(Vector3.MoveTowards(VortexView.Position, target, maxSpeed * Time.deltaTime));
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
