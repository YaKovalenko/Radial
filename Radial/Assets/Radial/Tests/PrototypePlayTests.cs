using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Radial.Tests
{
    /// <summary>End-to-end checks of the stage-1 scene: drag, lose, win, Retry with full restoration.</summary>
    public class PrototypePlayTests
    {
        const string SceneName = "Radial_Prototype";

        GameManager Gm => GameManager.Instance;
        Vortex _vortex;
        Balloon _balloon;

        IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;
            _vortex = Object.FindFirstObjectByType<Vortex>();
            _balloon = Object.FindFirstObjectByType<Balloon>();
            _vortex.AcceptInput = false;
            Assert.AreEqual(GameState.Playing, Gm.State);
        }

        [TearDown]
        public void TearDown() => Time.timeScale = 1f;

        /// <summary>Simple autopilot: removes the lowest dangerous fragment in the balloon's corridor, at a finger-like speed.</summary>
        void BotStep(float maxSpeed = 35f)
        {
            float by = _balloon.transform.position.y;
            Fragment best = null;
            float bestY = float.MaxValue;
            foreach (var f in Object.FindObjectsByType<Fragment>(FindObjectsSortMode.None))
            {
                if (!f.IsDangerous) continue;
                var b = f.Collider.bounds;
                if (b.max.x < -1.3f || b.min.x > 1.3f) continue;
                if (b.max.y < by - 0.9f || b.min.y > by + 7f) continue;
                if (b.min.y < bestY) { bestY = b.min.y; best = f; }
            }
            Vector3 target = best
                ? new Vector3(Mathf.Clamp(best.Collider.bounds.center.x, -1.2f, 1.2f), best.Collider.bounds.center.y, 0f)
                : new Vector3(0f, by + 3f, 0f);
            _vortex.MoveTo(Vector3.MoveTowards(_vortex.transform.position, target, maxSpeed * Time.deltaTime));
        }

        IEnumerator RunUntilFinished(float timeoutSeconds, bool bot)
        {
            float t = 0f;
            while (Gm.State == GameState.Playing && t < timeoutSeconds)
            {
                if (bot) BotStep();
                t += Time.deltaTime;
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Drag_MovesBlackHoleWithPointer()
        {
            yield return Load();
            _vortex.AcceptInput = true;
            _vortex.Smoothing = 0f; // exact 1:1 check
            // batch-mode test runs have no focused Game view: let device input through regardless of focus
            var settings = InputSystem.settings;
            var prevBackground = settings.backgroundBehavior;
            var prevEditor = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var mouse = InputSystem.AddDevice<Mouse>();
            mouse.MakeCurrent();
            try
            {
                var cam = Camera.main;
                Vector2 start = cam.WorldToScreenPoint(_vortex.transform.position);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = start }.WithButton(MouseButton.Left));
                yield return null;
                Vector3 before = _vortex.transform.position - cam.transform.position;
                Vector2 end = start + new Vector2(Screen.width * 0.2f, Screen.height * 0.1f);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = end }.WithButton(MouseButton.Left));
                yield return null;
                yield return null;
                Vector3 after = _vortex.transform.position - cam.transform.position;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = end });
                yield return null;
                Assert.Greater(after.x - before.x, 0.5f, "hole should follow the drag to the right");
                Assert.Greater(after.y - before.y, 0.5f, "hole should follow the drag upward (screen-relative)");
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                settings.backgroundBehavior = prevBackground;
                settings.editorInputBehaviorInPlayMode = prevEditor;
            }
        }

        [UnityTest]
        public IEnumerator Lose_WhenBalloonHitsTileBridge()
        {
            yield return Load();
            _vortex.MoveTo(new Vector3(4.2f, _vortex.transform.position.y, 0f)); // park the hole away from the path
            yield return RunUntilFinished(15f, false);
            Assert.AreEqual(GameState.Lost, Gm.State);
            Assert.AreEqual(0f, Time.timeScale, "world freezes on defeat");
            var panel = Object.FindFirstObjectByType<GameUI>().transform.Find("ResultPanel");
            Assert.IsTrue(panel.gameObject.activeSelf, "result panel with Retry is shown");
            Debug.Log($"[Radial] Lost at balloon y = {_balloon.transform.position.y:F2}");
        }

        [UnityTest]
        public IEnumerator Win_WhenBalloonReachesFinish()
        {
            yield return Load();
            float t0 = Time.time;
            yield return RunUntilFinished(60f, true);
            Assert.AreEqual(GameState.Won, Gm.State, $"bot should clear the level; ended at y={_balloon.transform.position.y:F1}");
            float duration = Time.time - t0;
            Debug.Log($"[Radial] Level completed in {duration:F1}s of game time");
            Assert.That(duration, Is.InRange(20f, 30f), "level should take 20-30 s");
        }

        struct Snapshot
        {
            public Dictionary<Fragment, (Vector3 pos, Quaternion rot, Vector3 scale)> fragments;
            public Dictionary<SwingingBlade, float> bladeAngles;
            public Vector3 balloon, vortexOffset;
        }

        Snapshot Take()
        {
            var cam = Camera.main.transform.position;
            return new Snapshot
            {
                fragments = Object.FindObjectsByType<Fragment>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .ToDictionary(f => f, f => (f.transform.position, f.transform.rotation, f.transform.localScale)),
                bladeAngles = Object.FindObjectsByType<SwingingBlade>(FindObjectsSortMode.None).ToDictionary(b => b, b => b.CurrentAngle),
                balloon = _balloon.transform.position,
                vortexOffset = _vortex.transform.position - cam,
            };
        }

        [UnityTest]
        public IEnumerator Retry_RestoresObstaclesAndMotionPhases()
        {
            yield return Load();
            var initial = Take();

            // play honestly into the sphere block, then stop steering and crash
            float t = 0f;
            while (Gm.State == GameState.Playing && t < 11f) { BotStep(); t += Time.deltaTime; yield return null; }
            Assert.AreEqual(GameState.Playing, Gm.State, "bot should survive the first two blocks' start");
            _vortex.MoveTo(new Vector3(-4.2f, _vortex.transform.position.y, 0f));
            yield return RunUntilFinished(30f, false);
            Assert.AreEqual(GameState.Lost, Gm.State);

            var frags = initial.fragments.Keys.ToList();
            int captured = frags.Count(f => f.IsCaptured || !f.gameObject.activeSelf);
            int released = Object.FindObjectsByType<SphereOnSupports>(FindObjectsSortMode.None).Count(s => s.Released);
            Assert.Greater(captured, 5, "some fragments were destroyed during the attempt");
            Assert.Greater(released, 0, "at least one sphere lost its support during the attempt");
            Debug.Log($"[Radial] Before Retry: {captured} fragments destroyed, {released} spheres released, balloon y={_balloon.transform.position.y:F1}");

            // press Retry through the UI button
            Object.FindFirstObjectByType<GameUI>().transform.Find("ResultPanel/RetryButton").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(GameState.Playing, Gm.State);
            Assert.AreEqual(1f, Time.timeScale);
            var after = Take(); // same frame as Retry: nothing has advanced yet

            foreach (var f in frags)
            {
                Assert.IsTrue(f.gameObject.activeSelf && !f.IsCaptured && f.Collider.enabled, $"{f.name} restored");
                var (pos, rot, scale) = initial.fragments[f];
                Assert.Less(Vector3.Distance(pos, after.fragments[f].pos), 0.01f, $"{f.name} position");
                Assert.Less(Quaternion.Angle(rot, after.fragments[f].rot), 0.5f, $"{f.name} rotation");
                Assert.Less(Vector3.Distance(scale, after.fragments[f].scale), 0.001f, $"{f.name} scale");
                if (f.Body) Assert.IsTrue(f.Body.isKinematic, $"{f.name} back on its supports");
            }
            foreach (var kv in initial.bladeAngles)
                Assert.AreEqual(kv.Value, after.bladeAngles[kv.Key], 0.01f, $"{kv.Key.name} restarted from initial phase");
            Assert.IsTrue(Object.FindObjectsByType<SphereOnSupports>(FindObjectsSortMode.None).All(s => !s.Released));
            Assert.Less(Vector3.Distance(initial.balloon, after.balloon), 0.01f, "balloon back at start");
            Assert.Less(Vector3.Distance(initial.vortexOffset, after.vortexOffset), 0.01f, "hole back at start");

            // and the restarted attempt is fully playable to the finish
            float t0 = Time.time;
            yield return RunUntilFinished(60f, true);
            Assert.AreEqual(GameState.Won, Gm.State, "level is winnable after Retry");
            Debug.Log($"[Radial] Won after Retry in {Time.time - t0:F1}s (attempt {Gm.Attempt})");
        }
    }
}
