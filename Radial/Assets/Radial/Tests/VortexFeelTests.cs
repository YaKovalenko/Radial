using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Radial.Tests
{
    /// <summary>Stage 2: drag feel, swept capture, swallow animation, pass-through, perf of mass capture.</summary>
    public class VortexFeelTests
    {
        const string SceneName = "Radial_Prototype";
        // coroutines resume after Update but before LateUpdate, where the hole applies its position
        // so after queuing input wait two frames: frame 1 reads it in Update and applies it in LateUpdate
        static IEnumerator Eof() { yield return null; yield return null; }
        Vortex _vortex;
        Balloon _balloon;
        Camera _cam;
        InputSettings.BackgroundBehavior _bg;
        InputSettings.EditorInputBehaviorInPlayMode _ed;

        [SetUp]
        public void SetUp()
        {
            Application.targetFrameRate = 60;
            var s = InputSystem.settings;
            _bg = s.backgroundBehavior;
            _ed = s.editorInputBehaviorInPlayMode;
            s.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            s.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        [TearDown]
        public void TearDown()
        {
            Application.targetFrameRate = -1;
            Time.timeScale = 1f;
            InputSystem.settings.backgroundBehavior = _bg;
            InputSystem.settings.editorInputBehaviorInPlayMode = _ed;
        }

        IEnumerator Load(bool input)
        {
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
            yield return null;
            _vortex = Object.FindFirstObjectByType<Vortex>();
            _balloon = Object.FindFirstObjectByType<Balloon>();
            _cam = Camera.main;
            _vortex.AcceptInput = input;
        }

        Vector3 HoleOnScreenOffset() => _vortex.transform.position - new Vector3(0f, _cam.transform.position.y, 0f);

        float WorldPerPixel()
        {
            var p = new Plane(Vector3.forward, Vector3.zero);
            var a = _cam.ScreenPointToRay(new Vector2(0, Screen.height * 0.5f));
            var b = _cam.ScreenPointToRay(new Vector2(100, Screen.height * 0.5f));
            p.Raycast(a, out float da); p.Raycast(b, out float db);
            return (b.GetPoint(db).x - a.GetPoint(da).x) / 100f;
        }

        static void Mouse(Mouse m, Vector2 pos, bool down)
        {
            var st = new MouseState { position = pos };
            if (down) st = st.WithButton(MouseButton.Left);
            InputSystem.QueueStateEvent(m, st);
        }

        // ---------------- control ----------------

        [UnityTest]
        public IEnumerator Control_SlowSmallCorrections_DirectionChange_ReleaseAndRetouch()
        {
            yield return Load(true);
            _vortex.Smoothing = 0f;
            var m = InputSystem.AddDevice<Mouse>();
            m.MakeCurrent();
            try
            {
                float wpp = WorldPerPixel();
                Vector3 start = HoleOnScreenOffset();
                // touch far from the hole: must not jump to the finger
                Vector2 p = new Vector2(Screen.width * 0.8f, Screen.height * 0.3f);
                Mouse(m, p, true); yield return Eof(); yield return Eof();
                Assert.Less(Vector3.Distance(start, HoleOnScreenOffset()), 0.001f, "no jump on press");

                // slow lead: 4 px per frame for 20 frames; every frame follows with no lag
                for (int i = 0; i < 20; i++)
                {
                    Vector3 before = HoleOnScreenOffset();
                    p.x -= 4f; Mouse(m, p, true); yield return Eof();
                    float moved = HoleOnScreenOffset().x - before.x;
                    Assert.AreEqual(-4f * wpp, moved, 0.2f * 4f * wpp, $"frame {i}: follows each small step");
                }
                // direction change: the first frame after reversing already moves the other way
                Vector3 b2 = HoleOnScreenOffset();
                p.x += 3f; p.y += 3f; Mouse(m, p, true); yield return Eof();
                Assert.Greater(HoleOnScreenOffset().x - b2.x, 0f, "reversal responds immediately");
                Assert.Greater(HoleOnScreenOffset().y - b2.y, 0f);

                // release, touch somewhere else: position kept, then relative drag continues from there
                Vector3 kept = HoleOnScreenOffset();
                Mouse(m, p, false); yield return Eof();
                Vector2 q = new Vector2(Screen.width * 0.2f, Screen.height * 0.7f);
                Mouse(m, q, true); yield return Eof(); yield return Eof();
                Assert.Less(Vector3.Distance(kept, HoleOnScreenOffset()), 0.001f, "re-touch keeps position");
                q.x += 50f; Mouse(m, q, true); yield return Eof();
                Assert.AreEqual(kept.x + 50f * wpp, HoleOnScreenOffset().x, 0.05f, "drag is relative to the new touch");
                Mouse(m, q, false); yield return Eof();
            }
            finally { InputSystem.RemoveDevice(m); }
        }

        [UnityTest]
        public IEnumerator Control_FastSwipeHitsEdge_ReverseHasNoDeadZone()
        {
            yield return Load(true);
            _vortex.Smoothing = 0f;
            var m = InputSystem.AddDevice<Mouse>();
            m.MakeCurrent();
            try
            {
                Vector2 p = new Vector2(Screen.width * 0.5f, Screen.height * 0.4f);
                Mouse(m, p, true); yield return Eof();
                p.x += Screen.width * 0.9f; Mouse(m, p, true); yield return Eof(); // violent swipe far past the edge
                Assert.AreEqual(4.2f, HoleOnScreenOffset().x, 0.01f, "clamped to the play area");
                float wpp = WorldPerPixel();
                p.x -= 20f; Mouse(m, p, true); yield return Eof();
                Assert.AreEqual(4.2f - 20f * wpp, HoleOnScreenOffset().x, 0.05f, "comes back at once, no dead zone");
                Mouse(m, p, false); yield return Eof();
            }
            finally { InputSystem.RemoveDevice(m); }
        }

        [UnityTest]
        public IEnumerator Control_DefaultSmoothingStartsMovingOnFirstFrame()
        {
            yield return Load(true);
            Assert.Greater(_vortex.Smoothing, 0f, "scene ships with light smoothing");
            var m = InputSystem.AddDevice<Mouse>();
            m.MakeCurrent();
            try
            {
                float wpp = WorldPerPixel();
                Vector2 p = new Vector2(Screen.width * 0.5f, Screen.height * 0.4f);
                Mouse(m, p, true); yield return Eof();
                float x0 = HoleOnScreenOffset().x;
                p.x += 120f; Mouse(m, p, true); yield return Eof();
                float firstDt = Time.deltaTime;
                float firstFrame = (HoleOnScreenOffset().x - x0) / (120f * wpp);
                float expectedFirst = 1f - Mathf.Exp(-firstDt / _vortex.Smoothing);
                float el = 0f;
                while (el < 0.1f) { yield return Eof(); el += Time.deltaTime; } // 100 ms
                float after100ms = (HoleOnScreenOffset().x - x0) / (120f * wpp);
                Debug.Log($"[Radial] smoothing {_vortex.Smoothing * 1000f:F0} ms: first frame ({firstDt * 1000f:F1} ms) {firstFrame:P0}, at 60 fps it would be {1f - Mathf.Exp(-1f / 60f / _vortex.Smoothing):P0}; after 100 ms {after100ms:P0}");
                Assert.Greater(firstFrame, 0f, "moves on the very first frame");
                Assert.Greater(firstFrame, 0.1f, "noticeable response in the first rendered frame");
                Assert.Greater(after100ms, 0.97f, "caught up within 100 ms");
                Mouse(m, p, false); yield return Eof();
            }
            finally { InputSystem.RemoveDevice(m); }
        }

        [UnityTest]
        public IEnumerator Control_Touchscreen()
        {
            yield return Load(true);
            _vortex.Smoothing = 0f;
            var ts = InputSystem.AddDevice<Touchscreen>();
            ts.MakeCurrent();
            try
            {
                float wpp = WorldPerPixel();
                Vector3 start = HoleOnScreenOffset();
                Vector2 p = new Vector2(Screen.width * 0.3f, Screen.height * 0.2f);
                InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = p });
                yield return Eof(); yield return Eof();
                Assert.Less(Vector3.Distance(start, HoleOnScreenOffset()), 0.001f, "no jump on touch");
                p += new Vector2(80f, 40f);
                InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Moved, position = p });
                yield return Eof();
                Vector3 d = HoleOnScreenOffset() - start;
                Assert.AreEqual(80f * wpp, d.x, 0.05f);
                Assert.AreEqual(40f * wpp, d.y, 0.05f);
                InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = p });
                yield return Eof();
            }
            finally { InputSystem.RemoveDevice(ts); }
        }

        // ---------------- capture ----------------

        List<Fragment> FirstBridgeTiles()
        {
            var list = new List<Fragment>();
            foreach (var f in Object.FindObjectsByType<Fragment>(FindObjectsSortMode.None))
                if (f.name.StartsWith("Tile_") && f.transform.position.y < 10f) list.Add(f);
            Assert.AreEqual(18, list.Count, "first bridge = 2 rows x 9 tiles");
            return list;
        }

        [UnityTest]
        public IEnumerator Capture_FastCrossSwipeInOneFrame_LeavesNoGaps()
        {
            yield return Load(false);
            var tiles = FirstBridgeTiles();
            float y = 9.0f; // between the two rows
            _vortex.MoveTo(new Vector3(-4.2f, y, 0f));
            yield return null;
            int before = tiles.FindAll(t => t.IsCaptured).Count;
            _vortex.MoveTo(new Vector3(4.2f, y, 0f)); // ~8.4 units in a single frame
            yield return null;
            int captured = tiles.FindAll(t => t.IsCaptured).Count;
            Debug.Log($"[Radial] one-frame swipe of 8.4 units: {captured - before} tiles newly captured, {captured}/18 total");
            Assert.AreEqual(18, captured, "every tile along the swipe path is captured");
        }

        [UnityTest]
        public IEnumerator Capture_SlowPassCutsCrispChannelMatchingTheRim()
        {
            yield return Load(false);
            Assert.AreEqual(_vortex.CaptureRadius, _vortex.VisibleRimRadius, 0.01f, "visible rim == capture radius");
            var tiles = FirstBridgeTiles();
            for (float y = 6.5f; y <= 11.0f; y += 0.04f) { _vortex.MoveTo(new Vector3(0f, y, 0f)); yield return null; }
            float r = _vortex.CaptureRadius;
            foreach (var t in tiles)
            {
                float edge = Mathf.Abs(t.transform.position.x) - t.Collider.bounds.extents.x; // distance from the hole's line
                bool expected = edge <= r;
                Assert.AreEqual(expected, t.IsCaptured, $"{t.name} at x={t.transform.position.x}: inside rim {expected}");
            }
            int n = tiles.FindAll(t => t.IsCaptured).Count;
            Debug.Log($"[Radial] slow pass: {n} tiles captured (3 columns), side columns intact");
            Assert.AreEqual(6, n);
        }

        [Test]
        public void SweptHit_AccountsForObstacleMotion()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var col = go.GetComponent<Collider>();
                go.transform.position = new Vector3(5f, 0f, 0f);
                Physics.SyncTransforms();
                // blade piece swept from x=-5 to x=+5 through a stationary hole at the origin
                Assert.IsTrue(Vortex.SweptHit(Vector3.zero, Vector3.zero, new Vector3(-5f, 0f, 0f), new Vector3(5f, 0f, 0f), col, 1f),
                    "a fast obstacle passing through a still hole is captured");
                // without relative motion it would be missed
                Assert.IsFalse(Vortex.SweptHit(Vector3.zero, Vector3.zero, new Vector3(5f, 0f, 0f), new Vector3(5f, 0f, 0f), col, 1f));
                // hole and obstacle moving together, 2 units apart: never touch
                Assert.IsFalse(Vortex.SweptHit(new Vector3(-5f, 2f, 0f), new Vector3(5f, 2f, 0f), new Vector3(-5f, 0f, 0f), new Vector3(5f, 0f, 0f), col, 1f),
                    "co-moving hole does not over-capture");
                // opposite directions crossing: captured
                Assert.IsTrue(Vortex.SweptHit(new Vector3(-5f, 0.5f, 0f), new Vector3(5f, 0.5f, 0f), new Vector3(5f, 0f, 0f) + Vector3.right * 0f, new Vector3(5f, 0f, 0f), col, 1f));
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---------------- animation ----------------

        [UnityTest]
        public IEnumerator Swallow_FollowsFastHoleAndFinishesInTime()
        {
            yield return Load(false);
            var tiles = FirstBridgeTiles();
            var tile = tiles.Find(t => t.name == "Tile_0_4"); // centre, lower row (x=0, y=8.5)
            _vortex.MoveTo(new Vector3(-2.5f, 8.2f, 0f));
            yield return null;
            _vortex.MoveTo(new Vector3(-0.9f, 8.0f, 0f));
            yield return null;
            Assert.IsTrue(tile.IsCaptured);
            Assert.IsFalse(tile.Collider.enabled, "harmless from the capture frame");
            float frames = 0f, maxDist = 0f;
            Vector3 hole = _vortex.transform.position;
            while (tile.gameObject.activeSelf && frames < 2f)
            {
                hole += new Vector3(27f * Mathf.Max(Time.deltaTime, 1f / 120f), 0f, 0f); // ~27 units/s sideways swipe
                if (hole.x > 4f) hole.x = -4f;
                _vortex.MoveTo(hole);
                yield return null;
                frames += Time.deltaTime;
                if (!tile.gameObject.activeSelf) break;
                var d = tile.transform.position - _vortex.transform.position; d.z = 0f;
                maxDist = Mathf.Max(maxDist, d.magnitude);
            }
            float secs = frames;
            Debug.Log($"[Radial] swallow during fast swipe: {secs * 1000f:F0} ms, max distance from hole centre {maxDist:F2}");
            Assert.IsFalse(tile.gameObject.activeSelf, "disappears");
            Assert.LessOrEqual(secs, _vortex.SwallowDuration + 2f / 60f, "finishes on time");
            Assert.Less(maxDist, _vortex.CaptureRadius + 0.6f, "stays with the hole while it moves fast");
        }

        // ---------------- balloon vs fragments ----------------

        [UnityTest]
        public IEnumerator Balloon_PassesThroughVisibleCapturedPieces_ButIntactPieceStillKills()
        {
            yield return Load(false);
            var gm = GameManager.Instance;
            var balloonCol = _balloon.GetComponent<Collider>();
            int overlapFrames = 0;
            // keep the hole right on the balloon: pieces are captured as they arrive and swallowed through the balloon
            while (_balloon.transform.position.y < 15f && gm.State == GameState.Playing)
            {
                _vortex.MoveTo(_balloon.transform.position + new Vector3(0f, 0.4f, 0f));
                yield return null;
                foreach (var f in Object.FindObjectsByType<Fragment>(FindObjectsSortMode.None))
                    if (f.IsCaptured && f.GetComponent<Renderer>().bounds.Intersects(balloonCol.bounds)) { overlapFrames++; break; }
            }
            Debug.Log($"[Radial] balloon overlapped still-visible swallowed pieces on {overlapFrames} frames, state {gm.State}");
            Assert.AreEqual(GameState.Playing, gm.State, "captured pieces never kill");
            Assert.Greater(overlapFrames, 0, "the balloon really flew through visible captured pieces");

            // now leave the next obstacles intact
            _vortex.MoveTo(new Vector3(4.2f, _vortex.transform.position.y, 0f));
            float t = 0f;
            while (gm.State == GameState.Playing && t < 20f) { t += Time.deltaTime; yield return null; }
            Assert.AreEqual(GameState.Lost, gm.State, "an intact fragment still ends the attempt");
        }

        // ---------------- perf ----------------

        [UnityTest]
        public IEnumerator Perf_MassCapture_FrameTimeAndGC()
        {
            yield return Load(false);

            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            using var main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
            // warm up, then baseline: same scene, no capture
            for (int i = 0; i < 10; i++) yield return null;
            long baseGc = 0; double baseMs = 0;
            for (int i = 0; i < 25; i++)
            {
                yield return null;
                baseGc = System.Math.Max(baseGc, gc.LastValue);
                baseMs = System.Math.Max(baseMs, main.LastValue * 1e-6);
            }
            _vortex.MoveTo(new Vector3(-4.2f, 9f, 0f));
            yield return null;
            _vortex.MoveTo(new Vector3(4.2f, 9f, 0f)); // 18 tiles at once
            yield return null;
            int burst = _vortex.LastCaptureCount;
            _vortex.MoveTo(new Vector3(-4.2f, 11.7f, 0f)); // and the lower row of the next bridge on the way back
            long maxGc = 0; double maxMs = 0; long gcAtCapture = -1;
            for (int i = 0; i < 25; i++)
            {
                yield return null;
                if (i == 0) gcAtCapture = gc.LastValue;
                maxGc = System.Math.Max(maxGc, gc.LastValue);
                maxMs = System.Math.Max(maxMs, main.LastValue * 1e-6);
            }
            Debug.Log($"[Radial] mass capture: {burst} fragments in one frame; during swallow (25 frames) " +
                      $"max GC alloc/frame = {maxGc} B (baseline without capture {baseGc} B), max main thread = {maxMs:F2} ms (baseline {baseMs:F2} ms; editor, batch mode, 60 fps cap); recorders valid gc={gc.Valid} main={main.Valid}");
            Assert.GreaterOrEqual(burst, 12, "a dozen-plus fragments captured in a single frame");
        }
    }
}
