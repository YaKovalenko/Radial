using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Zenject;

namespace Radial.Tests
{
    /// <summary>End-to-end loop checks: start, lose, win, result decided once, Retry restoration, scene reopen.</summary>
    public class PrototypePlayTests : GameplaySceneFixture
    {
        Button RetryButton => Object.FindFirstObjectByType<GameHud>().transform.Find("ResultPanel/RetryButton").GetComponent<Button>();

        [UnityTest]
        public IEnumerator FirstTouchStartsAttempt_AndDragsTheHole()
        {
            yield return LoadScene(acceptInput: true);
            Tuning.dragSmoothing = 0f; // exact 1:1 check
            Vector3 balloonStart = Balloon.transform.position;
            yield return TwoFrames();
            Assert.AreEqual(GameState.Ready, Loop.State);
            Assert.AreEqual(balloonStart, Balloon.transform.position, "balloon waits in Ready");

            var mouse = InputSystem.AddDevice<Mouse>();
            mouse.MakeCurrent();
            try
            {
                var cam = Camera.main;
                Vector2 start = cam.WorldToScreenPoint(VortexView.Position);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = start }.WithButton(MouseButton.Left));
                yield return TwoFrames();
                Assert.AreEqual(GameState.Playing, Loop.State, "first touch starts the attempt");
                Vector3 before = VortexView.Position - cam.transform.position;
                Vector2 end = start + new Vector2(Screen.width * 0.2f, Screen.height * 0.1f);
                InputSystem.QueueStateEvent(mouse, new MouseState { position = end }.WithButton(MouseButton.Left));
                yield return TwoFrames();
                Vector3 after = VortexView.Position - cam.transform.position;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = end });
                yield return null;
                Assert.Greater(after.x - before.x, 0.5f, "hole follows the drag to the right");
                Assert.Greater(after.y - before.y, 0.5f, "hole follows the drag upward (screen-relative)");
            }
            finally { InputSystem.RemoveDevice(mouse); }
        }

        [UnityTest]
        public IEnumerator Lose_WhenBalloonHitsTileBridge_DecidedOnce()
        {
            yield return LoadScene(start: true);
            int lostEvents = 0, wonEvents = 0;
            Loop.StateChanged += s => { if (s == GameState.Lost) lostEvents++; if (s == GameState.Won) wonEvents++; };
            Vortex.MoveTo(new Vector3(4.2f, VortexView.Position.y, 0f)); // park the hole away from the path
            yield return RunUntilFinished(15f, false);
            Assert.AreEqual(GameState.Lost, Loop.State);
            Assert.AreEqual(0f, Time.timeScale, "world freezes on defeat");
            Assert.IsTrue(Object.FindFirstObjectByType<GameHud>().transform.Find("ResultPanel").gameObject.activeSelf);

            // nothing can change a decided result: more frames, a Start command
            for (int i = 0; i < 10; i++) yield return null;
            Loop.StartAttempt();
            Assert.AreEqual(GameState.Lost, Loop.State);
            Assert.AreEqual(1, lostEvents, "Lost reported once");
            Assert.AreEqual(0, wonEvents);
            Debug.Log($"[Radial] Lost at balloon y = {Balloon.transform.position.y:F2}");
        }

        [UnityTest]
        public IEnumerator Win_WhenBalloonReachesFinish()
        {
            yield return LoadScene(start: true);
            int wonEvents = 0;
            Loop.StateChanged += s => { if (s == GameState.Won) wonEvents++; };
            float t0 = Time.time;
            yield return RunUntilFinished(60f, true);
            Assert.AreEqual(GameState.Won, Loop.State, $"bot should clear the level; ended at y={Balloon.transform.position.y:F1}");
            float duration = Time.time - t0;
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(1, wonEvents, "Won reported once");
            Debug.Log($"[Radial] Level completed in {duration:F1}s of game time, {Loop.Attempt.CapturedFragments} fragments captured");
            Assert.That(duration, Is.InRange(20f, 30f), "level should take 20-30 s");
        }

        struct Snapshot
        {
            public Dictionary<Fragment, (Vector3 pos, Quaternion rot, Vector3 scale)> fragments;
            public Dictionary<SwingingBlade, float> bladeAngles;
            public Dictionary<Obstacle, Vector3> movers; // tilting frames and sliding walls: (position, angle)
            public Vector3 balloon, vortexOffset;
        }

        Snapshot Take()
        {
            var s = new Snapshot
            {
                fragments = new Dictionary<Fragment, (Vector3, Quaternion, Vector3)>(),
                bladeAngles = new Dictionary<SwingingBlade, float>(),
                movers = new Dictionary<Obstacle, Vector3>(),
                balloon = Balloon.transform.position,
                vortexOffset = VortexView.Position - Camera.main.transform.position,
            };
            foreach (var f in Level.Fragments) s.fragments[f] = (f.transform.position, f.transform.rotation, f.transform.localScale);
            foreach (var o in Level.Obstacles) if (o is SwingingBlade b) s.bladeAngles[b] = b.CurrentAngle;
            foreach (var o in Level.Obstacles)
            {
                if (o is TiltingBracket br) s.movers[o] = new Vector3(br.Frame.position.x, br.Frame.position.y, br.Frame.eulerAngles.z);
                if (o is SlidingWall w) s.movers[o] = new Vector3(w.transform.position.x, w.transform.position.y, w.transform.eulerAngles.z);
            }
            return s;
        }

        void AssertSame(Snapshot initial, string when)
        {
            var now = Take();
            foreach (var f in Level.Fragments)
            {
                Assert.IsTrue(f.gameObject.activeSelf && !f.IsCaptured && f.Collider.enabled, $"{when}: {f.name} restored");
                var (pos, rot, scale) = initial.fragments[f];
                Assert.Less(Vector3.Distance(pos, now.fragments[f].pos), 0.01f, $"{when}: {f.name} position");
                Assert.Less(Quaternion.Angle(rot, now.fragments[f].rot), 0.5f, $"{when}: {f.name} rotation");
                Assert.Less(Vector3.Distance(scale, now.fragments[f].scale), 0.001f, $"{when}: {f.name} scale");
                if (f.Body) Assert.IsTrue(f.Body.isKinematic, $"{when}: {f.name} back on its supports");
            }
            foreach (var kv in initial.bladeAngles)
                Assert.AreEqual(kv.Value, now.bladeAngles[kv.Key], 0.01f, $"{when}: {kv.Key.name} initial phase");
            foreach (var kv in initial.movers)
                Assert.Less(Vector3.Distance(kv.Value, now.movers[kv.Key]), 0.01f, $"{when}: {kv.Key.name} initial position and angle");
            foreach (var o in Level.Obstacles)
            {
                Assert.IsFalse(o.Running, $"{when}: obstacles wait for the start");
                if (o is SphereOnSupports s) Assert.IsFalse(s.Released, $"{when}: sphere on its supports");
            }
            Assert.Less(Vector3.Distance(initial.balloon, now.balloon), 0.01f, $"{when}: balloon at start");
            Assert.Less(Vector3.Distance(initial.vortexOffset, now.vortexOffset), 0.01f, $"{when}: hole at start");
            Assert.AreEqual(GameState.Ready, Loop.State);
            Assert.AreEqual(0f, Loop.Attempt.Progress);
            Assert.AreEqual(0, Loop.Attempt.CapturedFragments);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [UnityTest]
        public IEnumerator Retry_SeveralTimes_RestoresTheSameInitialState()
        {
            yield return LoadScene();
            var initial = Take();
            int listeners = Loop.StateChangedListenerCount;

            for (int attempt = 0; attempt < 3; attempt++)
            {
                Loop.StartAttempt();
                // play honestly for a while (longer each time), then stop steering and crash
                float t = 0f, playFor = 8f + attempt * 3f;
                while (Loop.State == GameState.Playing && t < playFor) { BotStep(); t += Time.deltaTime; yield return null; }
                Vortex.MoveTo(new Vector3(-4.2f, VortexView.Position.y, 0f));
                yield return RunUntilFinished(30f, false);
                Assert.AreEqual(GameState.Lost, Loop.State, $"attempt {attempt + 1} lost");
                int captured = 0;
                foreach (var f in Level.Fragments) if (f.IsCaptured || !f.gameObject.activeSelf) captured++;
                Assert.Greater(captured, 5, "fragments were destroyed during the attempt");
                Debug.Log($"[Radial] attempt {Loop.Attempt.Number}: {captured} fragments destroyed, balloon y={Balloon.transform.position.y:F1}");

                RetryButton.onClick.Invoke(); // through the UI, as the player does
                AssertSame(initial, $"after Retry #{attempt + 1}");
                Assert.AreEqual(listeners, Loop.StateChangedListenerCount, "no duplicated subscriptions");
            }
            if (Level.Obstacles.Count > 0)
            {
                int released = 0;
                foreach (var o in Level.Obstacles) if (o is SphereOnSupports s && s.Released) released++;
                Assert.AreEqual(0, released);
            }

            // the restarted attempt is fully playable to the finish
            Loop.StartAttempt();
            yield return RunUntilFinished(60f, true);
            Assert.AreEqual(GameState.Won, Loop.State, "level is winnable after several Retries");
            Debug.Log($"[Radial] Won on attempt {Loop.Attempt.Number}");
        }

        [UnityTest]
        public IEnumerator SwallowInProgress_IsCancelledByRetry()
        {
            yield return LoadScene(start: true);
            Vortex.MoveTo(new Vector3(-4.2f, 9f, 0f));
            yield return null;
            Vortex.MoveTo(new Vector3(4.2f, 9f, 0f));
            yield return null; // first bridge swallowed, animations running
            Loop.Retry();
            for (int i = 0; i < 30; i++) yield return null; // longer than the swallow duration
            foreach (var f in Level.Fragments)
                Assert.IsTrue(f.gameObject.activeSelf && !f.IsCaptured, $"{f.name}: old swallow did not touch the new attempt");
        }

        [UnityTest]
        public IEnumerator ReopeningTheScene_BuildsAFreshGraph()
        {
            yield return LoadScene(start: true);
            var firstLoop = Loop;
            Vortex.MoveTo(new Vector3(4.2f, VortexView.Position.y, 0f));
            yield return RunUntilFinished(15f, false);
            Assert.AreEqual(0f, Time.timeScale, "frozen by the defeat");

            yield return LoadScene();
            Assert.AreNotSame(firstLoop, Loop, "new scene, new game loop");
            Assert.AreEqual(1f, Time.timeScale, "time scale not leaked from the previous scene");
            Assert.AreEqual(0, firstLoop.StateChangedListenerCount, "old loop released its listeners");
            Assert.AreEqual(1, Loop.StateChangedListenerCount, "HUD subscribed once");
            Assert.AreEqual(1, Object.FindObjectsByType<SceneContext>(FindObjectsSortMode.None).Length);
            Loop.StartAttempt();
            yield return RunUntilFinished(60f, true);
            Assert.AreEqual(GameState.Won, Loop.State, "reopened scene plays to the finish");
        }
    }
}
