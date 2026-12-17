using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Radial.Tests
{
    /// <summary>Drag feel, swept capture, swallow animation, pass-through and mass-capture cost.</summary>
    public class VortexFeelTests : GameplaySceneFixture
    {
        Camera _cam;

        IEnumerator Load(bool input, bool start)
        {
            yield return LoadScene(input, start);
            _cam = Camera.main;
        }

        Vector3 HoleOffset() => VortexView.Position - new Vector3(0f, _cam.transform.position.y, 0f);

        float WorldPerPixel()
        {
            var p = new Plane(Vector3.forward, Vector3.zero);
            var a = _cam.ScreenPointToRay(new Vector2(0, Screen.height * 0.5f));
            var b = _cam.ScreenPointToRay(new Vector2(100, Screen.height * 0.5f));
            p.Raycast(a, out float da); p.Raycast(b, out float db);
            return (b.GetPoint(db).x - a.GetPoint(da).x) / 100f;
        }

        static void MouseAt(Mouse m, Vector2 pos, bool down)
        {
            var st = new MouseState { position = pos };
            if (down) st = st.WithButton(MouseButton.Left);
            InputSystem.QueueStateEvent(m, st);
        }

        // ---------------- control ----------------

        [UnityTest]
        public IEnumerator Control_SlowSmallCorrections_DirectionChange_ReleaseAndRetouch()
        {
            yield return Load(true, false);
            Tuning.dragSmoothing = 0f;
            var m = InputSystem.AddDevice<Mouse>();
            m.MakeCurrent();
            try
            {
                float wpp = WorldPerPixel();
                Vector3 start = HoleOffset();
                // first touch far from the hole: starts the attempt, the hole does not jump to the finger
                Vector2 p = new Vector2(Screen.width * 0.8f, Screen.height * 0.3f);
                MouseAt(m, p, true); yield return TwoFrames();
                Assert.AreEqual(GameState.Playing, Loop.State);
                Assert.Less(Vector3.Distance(start, HoleOffset()), 0.001f, "no jump on press");

                for (int i = 0; i < 20; i++) // slow lead, 4 px per step
                {
                    Vector3 before = HoleOffset();
                    p.x -= 4f; MouseAt(m, p, true); yield return TwoFrames();
                    Assert.AreEqual(-4f * wpp, HoleOffset().x - before.x, 0.2f * 4f * wpp, $"step {i}: follows each small step");
                }
                Vector3 b2 = HoleOffset();
                p.x += 3f; p.y += 3f; MouseAt(m, p, true); yield return TwoFrames();
                Assert.Greater(HoleOffset().x - b2.x, 0f, "reversal responds immediately");
                Assert.Greater(HoleOffset().y - b2.y, 0f);

                Vector3 kept = HoleOffset();
                MouseAt(m, p, false); yield return TwoFrames();
                Vector2 q = new Vector2(Screen.width * 0.2f, Screen.height * 0.7f);
                MouseAt(m, q, true); yield return TwoFrames();
                Assert.Less(Vector3.Distance(kept, HoleOffset()), 0.001f, "re-touch keeps position");
                q.x += 50f; MouseAt(m, q, true); yield return TwoFrames();
                Assert.AreEqual(kept.x + 50f * wpp, HoleOffset().x, 0.05f, "drag is relative to the new touch");
                MouseAt(m, q, false); yield return TwoFrames();
            }
            finally { InputSystem.RemoveDevice(m); }
        }

        [UnityTest]
        public IEnumerator Control_FastSwipeHitsEdge_ReverseHasNoDeadZone()
        {
            yield return Load(true, false);
            Tuning.dragSmoothing = 0f;
            var m = InputSystem.AddDevice<Mouse>();
            m.MakeCurrent();
            try
            {
                Vector2 p = new Vector2(Screen.width * 0.5f, Screen.height * 0.4f);
                MouseAt(m, p, true); yield return TwoFrames();
                p.x += Screen.width * 0.9f; MouseAt(m, p, true); yield return TwoFrames();
                Assert.AreEqual(Tuning.horizontalLimit, HoleOffset().x, 0.01f, "clamped to the play area");
                float wpp = WorldPerPixel();
                p.x -= 20f; MouseAt(m, p, true); yield return TwoFrames();
                Assert.AreEqual(Tuning.horizontalLimit - 20f * wpp, HoleOffset().x, 0.05f, "comes back at once, no dead zone");
                MouseAt(m, p, false); yield return TwoFrames();
            }
            finally { InputSystem.RemoveDevice(m); }
        }

        [UnityTest]
        public IEnumerator Control_PredictionLeadsAMovingFinger_AndVanishesWhenItStops()
        {
            yield return Load(true, true); // attempt already running: the touch is a pure drag
            Tuning.dragPrediction = 0.024f; // shipped value
            var m = InputSystem.AddDevice<Mouse>();
            m.MakeCurrent();
            try
            {
                float wpp = WorldPerPixel();
                Vector2 p = new Vector2(Screen.width * 0.3f, Screen.height * 0.4f);
                MouseAt(m, p, true); yield return TwoFrames();
                yield return TwoFrames(); yield return TwoFrames(); // drag from a settled state
                float x0 = HoleOffset().x;
                const float step = 3f; // 72 px in total: stays inside the horizontal limit even in a small batch-mode window
                float moved = 0f, maxLeadPx = float.MinValue;
                for (int i = 0; i < 24; i++)
                {
                    p.x += step; moved += step;
                    MouseAt(m, p, true);
                    yield return null;
                    // read here: the last applied frame has consumed the finger up to the previous step
                    float holePx = (HoleOffset().x - x0) / wpp;
                    if (i > 4) maxLeadPx = Mathf.Max(maxLeadPx, holePx - (moved - step));
                }
                for (int k = 0; k < 6; k++) yield return null;
                float restPx = (HoleOffset().x - x0) / wpp;
                Debug.Log($"[Radial] prediction {Tuning.dragPrediction * 1000f:F0} ms: hole ahead of the finger by up to {maxLeadPx:F1} px while moving {step} px/frame; after stop {restPx - moved:F2} px");
                Assert.Greater(maxLeadPx, 1f, "hole runs slightly ahead of a moving finger");
                Assert.AreEqual(moved, restPx, 0.5f, "stopped finger: hole exactly under it, no overshoot left");
                MouseAt(m, p, false); yield return TwoFrames();
            }
            finally { InputSystem.RemoveDevice(m); }
        }

        [UnityTest]
        public IEnumerator Control_InspectorSensitivityAndSmoothingApply()
        {
            yield return Load(true, false);
            Assert.AreEqual(0f, Tuning.dragSmoothing, "scene ships without smoothing: the hole is under the finger");
            var m = InputSystem.AddDevice<Mouse>();
            m.MakeCurrent();
            try
            {
                float wpp = WorldPerPixel();
                Vector2 p = new Vector2(Screen.width * 0.5f, Screen.height * 0.4f);
                MouseAt(m, p, true); yield return TwoFrames();
                float x0 = HoleOffset().x;
                p.x += 120f; MouseAt(m, p, true); yield return TwoFrames();
                float firstFrame = (HoleOffset().x - x0) / (120f * wpp);
                Assert.AreEqual(1f, firstFrame, 0.01f, "shipped tuning: full movement in the same frame");
                // sensitivity edited at runtime (as in the Inspector) applies to the next movement, without a jump
                Tuning.dragSensitivity = 1.5f;
                yield return TwoFrames();
                float x1 = HoleOffset().x;
                p.x -= 40f; MouseAt(m, p, true); yield return TwoFrames();
                Assert.AreEqual(-40f * wpp * 1.5f, HoleOffset().x - x1, 0.05f, "sensitivity from the tuning asset");
                MouseAt(m, p, false); yield return TwoFrames();
            }
            finally { InputSystem.RemoveDevice(m); }
        }

        [UnityTest]
        public IEnumerator Control_Touchscreen()
        {
            yield return Load(true, false);
            Tuning.dragSmoothing = 0f;
            var ts = InputSystem.AddDevice<Touchscreen>();
            ts.MakeCurrent();
            try
            {
                float wpp = WorldPerPixel();
                Vector3 start = HoleOffset();
                Vector2 p = new Vector2(Screen.width * 0.3f, Screen.height * 0.2f);
                InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Began, position = p });
                yield return TwoFrames();
                Assert.AreEqual(GameState.Playing, Loop.State, "touch starts the attempt");
                Assert.Less(Vector3.Distance(start, HoleOffset()), 0.001f, "no jump on touch");
                p += new Vector2(80f, 40f);
                InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Moved, position = p });
                yield return TwoFrames();
                Vector3 d = HoleOffset() - start;
                Assert.AreEqual(80f * wpp, d.x, 0.05f);
                Assert.AreEqual(40f * wpp, d.y, 0.05f);
                InputSystem.QueueStateEvent(ts, new TouchState { touchId = 1, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = p });
                yield return TwoFrames();
            }
            finally { InputSystem.RemoveDevice(ts); }
        }

        // ---------------- capture ----------------

        List<Fragment> FirstBridgeTiles()
        {
            var list = new List<Fragment>();
            foreach (var f in Level.Fragments)
                if (f.PieceName.StartsWith("Tile_") && f.transform.position.y < 10f) list.Add(f);
            Assert.AreEqual(18 * 36, list.Count, "first bridge = 2 rows x 9 tiles, 6x6 cells each");
            return list;
        }

        [UnityTest]
        public IEnumerator Capture_FastCrossSwipeInOneFrame_LeavesNoGaps()
        {
            yield return Load(false, true);
            var cells = FirstBridgeTiles();
            var before = CaptureGeometry.BoundsOf(cells);
            var a = new Vector3(-4.2f, 9f, 0f);
            var b = new Vector3(4.2f, 9.6f, 0f);
            Vortex.MoveTo(a);
            yield return null;
            Vortex.MoveTo(b); // ~8.4 units in a single frame
            yield return null;
            var (taken, expected) = CaptureGeometry.AssertChannel(cells, before, new[] { a, b }, Tuning.captureRadius);
            Debug.Log($"[Radial] one-frame swipe of 8.4 units: {taken} cells taken ({expected} within the rim along the path)");
            Assert.Greater(taken, 100);
        }

        [UnityTest]
        public IEnumerator Capture_StraightThroughWall_ThenSharpCrossSwipe_CrispEdgeNoGaps()
        {
            yield return Load(false, true);
            var cells = FirstBridgeTiles();
            var before = CaptureGeometry.BoundsOf(cells);
            var path = new List<Vector3>();
            for (float y = 6.0f; y <= 11.0f; y += 0.05f) { var p = new Vector3(-1.3f, y, 0f); path.Add(p); Vortex.MoveTo(p); yield return null; }
            // sharp turn: one fast diagonal cross swipe back through the wall
            var c = new Vector3(3.4f, 7.2f, 0f);
            path.Add(c);
            Vortex.MoveTo(c);
            yield return null;
            var (taken, expected) = CaptureGeometry.AssertChannel(cells, before, path, Tuning.captureRadius);
            int bittenTiles = 0, wholeTiles = 0;
            foreach (var piece in Level.Pieces)
            {
                if (!piece.name.StartsWith("Tile_") || piece.transform.position.y >= 10f) continue;
                if (piece.IsBitten) bittenTiles++; else wholeTiles++;
            }
            Debug.Log($"[Radial] straight pass + cross swipe: {taken} cells taken ({expected} within the rim), {bittenTiles} tiles bitten, {wholeTiles} untouched");
            Assert.Greater(wholeTiles, 0, "tiles away from the path stay whole");
        }

        [UnityTest]
        public IEnumerator Capture_SlowPassCutsCrispChannelMatchingTheRim()
        {
            yield return Load(false, true);
            Assert.AreEqual(Tuning.captureRadius, VortexView.VisibleRimRadius, 0.01f, "visible rim == capture radius");
            var cells = FirstBridgeTiles();
            var before = CaptureGeometry.BoundsOf(cells);
            for (float y = 6.5f; y <= 11.0f; y += 0.04f) { Vortex.MoveTo(new Vector3(0f, y, 0f)); yield return null; }
            var (taken, expected) = CaptureGeometry.AssertChannel(cells, before, new[] { new Vector3(0f, 6.5f, 0f), new Vector3(0f, 11f, 0f) }, Tuning.captureRadius);
            Debug.Log($"[Radial] slow pass: {taken} cells taken ({expected} within the rim), the rest in place");
        }

        [UnityTest]
        public IEnumerator Capture_RadiusFromInspectorWidensTheChannelAndTheRim()
        {
            yield return Load(false, true);
            Tuning.captureRadius = 1.6f;
            yield return null;
            Assert.AreEqual(1.6f, VortexView.VisibleRimRadius, 0.01f, "rim follows the tuning asset");
            var cells = FirstBridgeTiles();
            var before = CaptureGeometry.BoundsOf(cells);
            for (float y = 6.0f; y <= 11.0f; y += 0.04f) { Vortex.MoveTo(new Vector3(0f, y, 0f)); yield return null; }
            var (taken, _) = CaptureGeometry.AssertChannel(cells, before, new[] { new Vector3(0f, 6f, 0f), new Vector3(0f, 11f, 0f) }, 1.6f);
            Debug.Log($"[Radial] radius 1.6: {taken} cells taken");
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
                Assert.IsTrue(AbsorptionSystem.SweptHit(Vector3.zero, Vector3.zero, new Vector3(-5f, 0f, 0f), new Vector3(5f, 0f, 0f), col, 1f),
                    "a fast obstacle passing through a still hole is captured");
                Assert.IsFalse(AbsorptionSystem.SweptHit(Vector3.zero, Vector3.zero, new Vector3(5f, 0f, 0f), new Vector3(5f, 0f, 0f), col, 1f));
                Assert.IsFalse(AbsorptionSystem.SweptHit(new Vector3(-5f, 2f, 0f), new Vector3(5f, 2f, 0f), new Vector3(-5f, 0f, 0f), new Vector3(5f, 0f, 0f), col, 1f),
                    "co-moving hole does not over-capture");
                Assert.IsTrue(AbsorptionSystem.SweptHit(new Vector3(-5f, 0.5f, 0f), new Vector3(5f, 0.5f, 0f), new Vector3(5f, 0f, 0f), new Vector3(5f, 0f, 0f), col, 1f));
            }
            finally { Object.DestroyImmediate(go); }
        }

        // ---------------- animation ----------------

        [UnityTest]
        public IEnumerator Swallow_FollowsFastHole_DurationFromInspector()
        {
            yield return Load(false, true);
            Tuning.swallowDuration = 0.4f;
            var cells = FirstBridgeTiles();
            Vortex.MoveTo(new Vector3(-2.5f, 8.2f, 0f));
            yield return null;
            Vortex.MoveTo(new Vector3(-0.9f, 8.0f, 0f));
            yield return null;
            var tile = cells.Find(t => t.IsCaptured);
            Assert.IsNotNull(tile);
            float progress = tile.SwallowProgress;
            tile.Capture(VortexView.transform, Tuning); // re-intersecting a taken cell must not restart it
            Assert.AreEqual(progress, tile.SwallowProgress);
            Assert.IsFalse(tile.Collider.enabled, "harmless from the capture frame");
            float secs = 0f, maxDist = 0f;
            Vector3 hole = VortexView.Position;
            while (tile.gameObject.activeSelf && secs < 2f)
            {
                hole += new Vector3(27f * Mathf.Max(Time.deltaTime, 1f / 120f), 0f, 0f); // ~27 units/s swipe
                if (hole.x > 4f) hole.x = -4f;
                Vortex.MoveTo(hole);
                yield return null;
                secs += Time.deltaTime;
                if (!tile.gameObject.activeSelf) break;
                var d = tile.transform.position - VortexView.Position; d.z = 0f;
                maxDist = Mathf.Max(maxDist, d.magnitude);
            }
            Debug.Log($"[Radial] swallow (duration {Tuning.swallowDuration}s) during fast swipe: {secs * 1000f:F0} ms, max distance from centre {maxDist:F2}");
            Assert.IsFalse(tile.gameObject.activeSelf, "disappears");
            Assert.That(secs, Is.InRange(Tuning.swallowDuration - 0.05f, Tuning.swallowDuration + 0.05f), "duration from the tuning asset");
            Assert.Less(maxDist, Tuning.captureRadius + 0.6f, "stays with the hole while it moves fast");
        }

        // ---------------- balloon vs fragments ----------------

        [UnityTest]
        public IEnumerator Balloon_PassesThroughVisibleCapturedPieces_ButIntactPieceStillKills()
        {
            yield return Load(false, true);
            var balloonCol = Balloon.GetComponent<Collider>();
            int overlapFrames = 0;
            while (Balloon.transform.position.y < 15f && Loop.State == GameState.Playing)
            {
                Vortex.MoveTo(Balloon.transform.position + new Vector3(0f, 0.4f, 0f));
                yield return null;
                foreach (var f in Level.Fragments)
                    if (f.IsCaptured && f.gameObject.activeSelf && f.View.enabled && Overlaps2D(f.View.bounds, balloonCol.bounds)) { overlapFrames++; break; }
            }
            Debug.Log($"[Radial] balloon overlapped still-visible swallowed pieces on {overlapFrames} frames, state {Loop.State}");
            Assert.AreEqual(GameState.Playing, Loop.State, "captured pieces never kill");
            Assert.Greater(overlapFrames, 0, "the balloon really flew through visible captured pieces");

            Vortex.MoveTo(new Vector3(4.2f, VortexView.Position.y, 0f));
            yield return RunUntilFinished(20f, false);
            Assert.AreEqual(GameState.Lost, Loop.State, "an intact fragment still ends the attempt");
        }

        static bool Overlaps2D(Bounds a, Bounds b) =>
            Mathf.Abs(a.center.x - b.center.x) <= a.extents.x + b.extents.x && Mathf.Abs(a.center.y - b.center.y) <= a.extents.y + b.extents.y;

        // ---------------- perf ----------------

        [UnityTest]
        public IEnumerator Perf_MassCapture_FrameTimeAndGC()
        {
            yield return Load(false, true);
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            using var main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
            for (int i = 0; i < 10; i++) yield return null;
            long baseGc = 0; double baseMs = 0;
            for (int i = 0; i < 25; i++)
            {
                yield return null;
                baseGc = System.Math.Max(baseGc, gc.LastValue);
                baseMs = System.Math.Max(baseMs, main.LastValue * 1e-6);
            }
            Vortex.MoveTo(new Vector3(-4.2f, 6f, 0f));
            yield return null;
            Vortex.MoveTo(new Vector3(-4.2f, 11.7f, 0f));
            yield return null;
            Vortex.MoveTo(new Vector3(4.2f, 9f, 0f));
            // the capture pass itself, measured exactly on this thread (the frame counter below also sees the editor)
            long before = System.GC.GetAllocatedBytesForCurrentThread();
            int burst = Absorption.Capture();
            Absorption.StorePositions();
            long captureAlloc = System.GC.GetAllocatedBytesForCurrentThread() - before;
            long maxGc = 0; double maxMs = 0;
            for (int i = 0; i < 25; i++)
            {
                yield return null;
                maxGc = System.Math.Max(maxGc, gc.LastValue);
                maxMs = System.Math.Max(maxMs, main.LastValue * 1e-6);
            }
            Debug.Log($"[Radial] mass capture: {burst} fragments in one pass, capture pass allocated {captureAlloc} B; swallow frames: max GC alloc/frame {maxGc} B " +
                      $"(baseline without capture {baseGc} B), max main thread {maxMs:F2} ms (baseline {baseMs:F2} ms; editor, batch mode, 60 fps cap)");
            Assert.GreaterOrEqual(burst, 10, "a mass capture happened in a single frame");
            Assert.AreEqual(0, captureAlloc, "capture pass allocates nothing");
        }
    }
}
