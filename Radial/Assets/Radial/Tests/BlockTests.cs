using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Radial.Tests
{
    /// <summary>
    /// Level 1, block by block: tile wall (local channel), tilting brackets with physical spheres, sliding corridor.
    /// The balloon is parked (not rising) where a block is examined in isolation.
    /// </summary>
    public class BlockTests : GameplaySceneFixture
    {
        const float BalloonRadius = 0.55f;

        List<T> Obstacles<T>() where T : Obstacle
        {
            var list = new List<T>();
            foreach (var o in Level.Obstacles) if (o is T t) list.Add(t);
            return list;
        }

        /// <summary>Capture every cell of the named piece (as the hole would when it covers it whole).</summary>
        void CapturePiece(Obstacle o, string name)
        {
            int n = 0;
            foreach (var f in o.GetComponentsInChildren<Fragment>(true))
                if (f.PieceName == name) { f.Capture(VortexView.transform, Tuning); n++; }
            Assert.Greater(n, 0, $"{o.name} has no {name}");
        }

        IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.deltaTime) yield return null;
        }

        IEnumerator StartParked()
        {
            yield return LoadScene(levelIndex: 0);
            Loop.StartAttempt();
            Balloon.Rising = false; // obstacles and physics run, the balloon waits at the start
            yield return null;
        }

        [UnityTest]
        public IEnumerator Visuals_AreFlatSprites_MatchingTheirColliders()
        {
            yield return LoadScene(levelIndex: 0);
            Assert.IsTrue(Camera.main.orthographic, "front orthographic view");
            int checkedCount = 0;
            foreach (var f in Level.Fragments)
            {
                Assert.IsNull(f.GetComponent<MeshRenderer>(), $"{f.name}: no lit 3D mesh");
                var sr = f.View;
                Assert.IsNotNull(sr, $"{f.name}: flat view (sprite, or a mesh clipped to the disc on a round rim)");
                bool wasEnabled = sr.enabled;
                sr.enabled = true; // hidden while the whole-model view is shown
                Bounds s = sr.bounds, c = f.Collider.bounds;
                sr.enabled = wasEnabled;
                Assert.AreEqual(c.size.x, s.size.x, 0.03f, $"{f.name}: silhouette width = collider width");
                Assert.AreEqual(c.size.y, s.size.y, 0.03f, $"{f.name}: silhouette height = collider height");
                Assert.AreEqual(c.center.x, s.center.x, 0.03f, $"{f.name}: centred on the collider");
                Assert.AreEqual(c.center.y, s.center.y, 0.03f, $"{f.name}: centred on the collider");
                checkedCount++;
            }
            Debug.Log($"[Radial] flat views: {checkedCount} cells, view bounds equal collider bounds");
        }

        [UnityTest]
        public IEnumerator TileWall_HoleCutsALocalChannel_BalloonPassesThrough()
        {
            yield return LoadScene(levelIndex: 0);
            var tiles = new List<Fragment>();
            foreach (var f in Level.Fragments) if (f.PieceName.StartsWith("Tile_") && f.transform.position.y < 12f) tiles.Add(f);
            Assert.AreEqual(18 * 36, tiles.Count, "the first block is a 9x2 wall of tiles, each cut 6x6");
            float wallTop = float.MinValue;
            foreach (var t in tiles) wallTop = Mathf.Max(wallTop, t.Collider.bounds.max.y);

            Loop.StartAttempt();
            // one slow vertical pass through the middle of the wall
            for (float y = VortexView.Position.y; y < wallTop + 1.2f; y += 0.12f)
            {
                Vortex.MoveTo(new Vector3(0f, y, 0f));
                yield return null;
            }
            float freeLeft = float.MinValue, freeRight = float.MaxValue;
            int cut = 0;
            foreach (var t in tiles)
            {
                if (t.IsCaptured) { cut++; Assert.Less(Mathf.Abs(t.transform.position.x), 1.5f, $"{t.name}: only cells near the pass are taken"); continue; }
                var b = t.Collider.bounds;
                if (b.center.x < 0f) freeLeft = Mathf.Max(freeLeft, b.max.x); else freeRight = Mathf.Min(freeRight, b.min.x);
            }
            float width = freeRight - freeLeft;
            Debug.Log($"[Radial] tile wall: {cut} cells cut, free corridor {width:F2} (balloon collider {2 * BalloonRadius:F2})");
            Assert.Greater(width, 2 * BalloonRadius, "corridor wider than the balloon");

            while (Loop.State == GameState.Playing && Balloon.transform.position.y < wallTop + 1f) yield return null;
            Assert.AreEqual(GameState.Playing, Loop.State, "balloon passed through the channel");
            foreach (var t in tiles)
                if (!t.IsCaptured) Assert.IsTrue(t.Collider.enabled && t.gameObject.activeSelf, $"{t.name}: side tiles stay in place");
        }

        [UnityTest]
        public IEnumerator Bracket_IntactLipHoldsTheSphere_WithoutLipItRollsOntoThePath()
        {
            yield return StartParked();
            var brackets = Obstacles<TiltingBracket>();
            Assert.AreEqual(2, brackets.Count, "two brackets");
            Assert.AreNotEqual(Mathf.Sign(brackets[0].transform.position.x), Mathf.Sign(brackets[1].transform.position.x), "on both sides");
            Assert.Greater(Mathf.Abs(brackets[0].transform.position.y - brackets[1].transform.position.y), 2f, "at different heights");

            // intact: over two tilt periods the frame swings, the sphere stays in its bracket
            float minTilt = float.MaxValue, maxTilt = float.MinValue, maxDev = 0f;
            for (float t = 0f; t < 5.5f; t += Time.deltaTime)
            {
                foreach (var b in brackets)
                {
                    minTilt = Mathf.Min(minTilt, b.CurrentTilt);
                    maxTilt = Mathf.Max(maxTilt, b.CurrentTilt);
                    maxDev = Mathf.Max(maxDev, Vector3.Distance(b.Sphere.transform.position, b.SphereRestWorld));
                }
                yield return null;
            }
            Debug.Log($"[Radial] brackets: tilt {minTilt:F1}..{maxTilt:F1} deg, intact sphere max offset from rest {maxDev:F2}");
            Assert.Greater(maxTilt - minTilt, 5f, "frames tilt");
            Assert.Less(maxDev, 0.3f, "intact support holds the sphere");
            foreach (var b in brackets) Assert.IsFalse(b.Sphere.Body.isKinematic, "sphere is a physical body while playing");

            // capture the inner lip: nothing scripted, gravity rolls the sphere down the floor and off its inner edge
            var bracket = brackets[0];
            var sphere = bracket.Sphere;
            float startX = sphere.transform.position.x, startY = sphere.transform.position.y;
            CapturePiece(bracket, "Lip");
            float closest = float.MaxValue;
            bool dangerous = true;
            for (float t = 0f; t < 2.5f; t += Time.deltaTime)
            {
                closest = Mathf.Min(closest, Mathf.Abs(sphere.transform.position.x));
                dangerous &= sphere.IsDangerous || !sphere.gameObject.activeSelf;
                yield return null;
            }
            Debug.Log($"[Radial] lip captured: sphere from x={startX:F2} reached |x|={closest:F2}, dropped {startY - sphere.transform.position.y:F2}");
            Assert.Less(closest, BalloonRadius + 0.65f, "sphere entered the balloon's path");
            Assert.Less(sphere.transform.position.y, startY - 1f, "and fell along the plane");
            Assert.IsTrue(dangerous, "uncaptured sphere stays dangerous");
        }

        [UnityTest]
        public IEnumerator Bracket_RemovedFloorDropsTheSphere()
        {
            yield return StartParked();
            var bracket = Obstacles<TiltingBracket>()[1];
            yield return Wait(1f);
            var sphere = bracket.Sphere;
            Assert.Less(Vector3.Distance(sphere.transform.position, bracket.SphereRestWorld), 0.3f, "resting before");
            float startY = sphere.transform.position.y;
            CapturePiece(bracket, "Floor_0");
            CapturePiece(bracket, "Floor_1");
            yield return Wait(0.8f);
            Debug.Log($"[Radial] floor captured: sphere dropped {startY - sphere.transform.position.y:F2} in 0.8 s, vy={sphere.Body.linearVelocity.y:F2}");
            Assert.Less(sphere.transform.position.y, startY - 1.5f, "sphere falls without its floor");
            Assert.Less(sphere.Body.linearVelocity.y, -2f);
            Assert.IsTrue(sphere.IsDangerous);
        }

        static float TipPenetration(SlidingWall w)
        {
            // how far the deepest live wedge reaches across x = 0 toward the other side (positive = past the centre)
            float best = float.MinValue;
            foreach (var f in w.GetComponentsInChildren<Fragment>())
            {
                if (!f.IsDangerous) continue;
                var b = f.Collider.bounds;
                best = Mathf.Max(best, w.Side < 0 ? b.max.x : -b.min.x);
            }
            return best;
        }

        [UnityTest]
        public IEnumerator Corridor_WedgesNarrowThePassageInTurn_CapturedGapStaysOpen()
        {
            yield return StartParked();
            var walls = Obstacles<SlidingWall>();
            Assert.AreEqual(2, walls.Count);
            float period = walls[0].Period;
            var minPen = new float[2];
            var maxPen = new float[2];
            var maxAt = new float[2];
            for (int i = 0; i < 2; i++) { minPen[i] = float.MaxValue; maxPen[i] = float.MinValue; }
            while (walls[0].Elapsed < period)
            {
                for (int i = 0; i < 2; i++)
                {
                    float p = TipPenetration(walls[i]);
                    minPen[i] = Mathf.Min(minPen[i], p);
                    if (p > maxPen[i]) { maxPen[i] = p; maxAt[i] = walls[i].Elapsed; }
                }
                yield return null;
            }
            float shift = Mathf.Abs(maxAt[0] - maxAt[1]);
            Debug.Log($"[Radial] corridor: L tip {minPen[0]:F2}..{maxPen[0]:F2}, R tip {minPen[1]:F2}..{maxPen[1]:F2} (path edge {-BalloonRadius:F2}), deepest at {maxAt[0]:F2}s / {maxAt[1]:F2}s");
            for (int i = 0; i < 2; i++)
            {
                Assert.Greater(maxPen[i], -BalloonRadius, $"{walls[i].name}: wedge enters the balloon's path");
                Assert.Less(minPen[i], -BalloonRadius - 0.5f, $"{walls[i].name}: and leaves it clear");
            }
            Assert.AreEqual(period * 0.5f, shift, 0.25f, "walls come in one after the other");

            // capture the wedges of the left wall: the wall keeps moving, the place stays empty
            var w = walls[0];
            foreach (var f in w.GetComponentsInChildren<Fragment>()) f.Capture(VortexView.transform, Tuning);
            float x0 = w.transform.position.x;
            yield return Wait(period * 0.4f);
            Assert.Greater(Mathf.Abs(w.transform.position.x - x0), 0.2f, "wall continues moving");
            foreach (var f in w.GetComponentsInChildren<Fragment>(true))
                Assert.IsTrue(f.IsCaptured && !f.Collider.enabled, $"{f.name}: stays removed for the rest of the attempt");
            Assert.Less(TipPenetration(w), -10f, "nothing left on the left wall to hit");
        }

        [UnityTest]
        public IEnumerator Hole_BitesOffOnlyTheCellsItTouches()
        {
            yield return StartParked();
            var wall = Obstacles<SlidingWall>()[0]; // left wall, at rest at the start
            var wedge = new List<Fragment>();
            foreach (var f in wall.GetComponentsInChildren<Fragment>()) if (f.PieceName == "Wedge_0") wedge.Add(f);
            Assert.Greater(wedge.Count, 4, "a wedge is cut into cells in the editor");
            float tipX = float.MinValue, tipY = 0f;
            foreach (var f in wedge) { var b = f.Collider.bounds; if (b.max.x > tipX) { tipX = b.max.x; tipY = b.center.y; } }

            // bring the camera there (it follows the balloon), approach from the open side, graze the tip only
            var body = Balloon.GetComponent<Rigidbody>();
            var p = new Vector3(0f, tipY - 5f, 0f);
            Balloon.transform.position = p; body.position = p;
            yield return null; yield return null;
            Vortex.MoveTo(new Vector3(3f, tipY, 0f));
            yield return null; yield return null;
            Vortex.MoveTo(new Vector3(tipX + Tuning.captureRadius - 0.12f, tipY, 0f));
            yield return null; yield return null;

            int taken = 0;
            foreach (var f in wedge) if (f.IsCaptured) taken++;
            Debug.Log($"[Radial] wedge of {wedge.Count} cells grazed at the tip: {taken} taken, {wedge.Count - taken} left in place");
            Assert.That(taken, Is.InRange(1, 3), "only the touched cells go");
            foreach (var f in wedge)
                if (!f.IsCaptured) Assert.IsTrue(f.IsDangerous && f.Collider.enabled && f.View, $"{f.name}: the rest of the wedge stays and still blocks");
        }

        [UnityTest]
        public IEnumerator Retry_ReplaysTheSameMotion()
        {
            yield return StartParked();
            var walls = Obstacles<SlidingWall>();
            var brackets = Obstacles<TiltingBracket>();
            var wallStart = new Vector3[walls.Count];
            var frameStart = new Quaternion[brackets.Count];
            var sphereStart = new Vector3[brackets.Count];
            Loop.Retry();
            for (int i = 0; i < walls.Count; i++) wallStart[i] = walls[i].transform.position;
            for (int i = 0; i < brackets.Count; i++) { frameStart[i] = brackets[i].Frame.rotation; sphereStart[i] = brackets[i].Sphere.transform.position; }

            for (int attempt = 0; attempt < 3; attempt++)
            {
                Loop.StartAttempt();
                Balloon.Rising = false;
                yield return Wait(1.3f + attempt * 0.7f);
                // the motion is a function of the attempt time only
                foreach (var w in walls)
                    Assert.Less(Vector3.Distance(w.transform.localPosition, w.LocalPositionAt(w.Elapsed)), 0.06f, $"{w.name} on its curve (interpolated transform)");
                foreach (var b in brackets)
                    Assert.AreEqual(Mathf.DeltaAngle(0f, b.Side * b.TiltAt(b.Elapsed)), Mathf.DeltaAngle(0f, b.Frame.localEulerAngles.z), 0.5f, $"{b.name} on its curve");
                CapturePiece(brackets[0], "Lip"); // disturb the state before Retry
                yield return Wait(0.5f);

                Loop.Retry();
                for (int i = 0; i < walls.Count; i++)
                    Assert.Less(Vector3.Distance(wallStart[i], walls[i].transform.position), 0.001f, $"Retry #{attempt + 1}: {walls[i].name} position");
                for (int i = 0; i < brackets.Count; i++)
                {
                    Assert.Less(Quaternion.Angle(frameStart[i], brackets[i].Frame.rotation), 0.01f, $"Retry #{attempt + 1}: {brackets[i].name} angle");
                    var s = brackets[i].Sphere;
                    Assert.Less(Vector3.Distance(sphereStart[i], s.transform.position), 0.001f, $"Retry #{attempt + 1}: sphere back in the bracket");
                    Assert.IsTrue(s.Body.isKinematic && !s.IsBitten && s.IsDangerous, $"Retry #{attempt + 1}: sphere state");
                    Assert.AreEqual(Vector3.zero, s.Body.linearVelocity, $"Retry #{attempt + 1}: sphere velocity");
                    foreach (var f in brackets[i].GetComponentsInChildren<Fragment>(true))
                        Assert.IsTrue(f.Collider.enabled && f.gameObject.activeSelf, $"Retry #{attempt + 1}: {f.name} support restored");
                }
            }
        }
    }
}
