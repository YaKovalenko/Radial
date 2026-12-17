using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Radial.Radial.Scripts.Core;
using Radial.Radial.Scripts.Destruction;
using Radial.Radial.Scripts.Obstacles;
using UnityEngine;
using UnityEngine.TestTools;

namespace Radial.Tests
{
    public class LocalDestructionTests : GameplaySceneFixture
    {
        [UnityTest]
        public IEnumerator TileCorner_SmallBite_RestOfTheTileStaysInPlace()
        {
            yield return StartParked(0);
            var tile = FindPiece("Tile_1_8", 10f);
            var whole = tile.GetComponentInChildren<IntactView>();
            var start = new Vector3[tile.Cells.Length];
            for (int i = 0; i < start.Length; i++) start[i] = tile.Cells[i].transform.position;
            float top = whole.WholeRenderer.bounds.max.y;
            TeleportHole(new Vector3(4.2f, top + Tuning.captureRadius - 0.1f, 0f));
            yield return null;
            TeleportHole(new Vector3(-4.2f, top - 4f, 0f));
            yield return null;

            int taken = tile.CapturedCount;
            Debug.Log($"[Radial] corner touch: {taken} of {tile.Cells.Length} cells of {tile.name} taken");
            Assert.That(taken, Is.InRange(1, 8), "a small bite");
            Assert.IsFalse(whole.IsIntact, "the bite is visible at once");
            for (int i = 0; i < tile.Cells.Length; i++)
            {
                var c = tile.Cells[i];
                if (c.IsCaptured) { Assert.Greater(start[i].y, top - 0.35f, $"{c.name}: only the top edge goes"); continue; }
                Assert.IsTrue(c.View.enabled && c.Collider.enabled, $"{c.name}: shown and solid");
                Assert.Less(Vector3.Distance(start[i], c.transform.position), 1e-4f, $"{c.name}: keeps its place");
            }
            foreach (var p in Level.Pieces)
                if (p != tile && p.name.StartsWith("Tile_")) Assert.IsFalse(p.IsBitten, $"{p.name}: neighbours stay whole");
        }

        [UnityTest]
        public IEnumerator CaptureAndContactInTheSameStep_CaptureWins_IntactCellStillLoses()
        {
            yield return StartParked(0);
            var tile = FindPiece("Tile_0_4", 10f);
            var centre = tile.transform.position;
            Balloon.Rising = true;
            TeleportHole(new Vector3(-4.2f, centre.y + 4f, 0f));
            TeleportBalloon(centre - new Vector3(0f, 0.15f, 0f));
            yield return new WaitForFixedUpdate();
            int dangerous = Sensor.DangerousContactCount();
            Assert.Greater(dangerous, 0, "the balloon touches intact cells in this step");
            TeleportHole(centre);
            yield return null;
            yield return null;
            Debug.Log($"[Radial] same step: {dangerous} intact contacts, {tile.CapturedCount} cells captured first, state {Loop.State}");
            Assert.AreEqual(GameState.Playing, Loop.State, "capture first, then the collision with what remains");

            Loop.Retry();
            Loop.StartAttempt();
            Balloon.Rising = true;
            TeleportHole(new Vector3(-4.2f, centre.y + 4f, 0f));
            TeleportBalloon(centre - new Vector3(0f, 0.15f, 0f));
            for (int i = 0; i < 30 && Loop.State == GameState.Playing; i++) yield return null;
            Assert.AreEqual(GameState.Lost, Loop.State, "an intact cell still ends the attempt");
        }

        [UnityTest]
        public IEnumerator BallBrackets_StayInactiveUntilTheWorkingZone_ThenBallsRollDownAndInward_NearestFirst()
        {
            yield return StartParked(1);
            var brackets = Obstacles<BallBracket>();
            Assert.AreEqual(2, brackets.Count, "level 2 has the ball bracket block");
            var br = brackets[0];
            var start = new Vector3[br.Balls.Length];
            for (int i = 0; i < start.Length; i++) start[i] = br.Balls[i].transform.position;
            yield return Wait(0.5f);
            Assert.IsFalse(br.IsActivated, "far below: nothing moves");
            for (int i = 0; i < start.Length; i++)
                Assert.Less(Vector3.Distance(start[i], br.Balls[i].transform.position), 0.01f, "balls wait near the outer side");

            TeleportBalloon(new Vector3(0f, br.transform.position.y - br.ActivationDistance + 0.2f, 0f));
            yield return Wait(0.2f);
            Assert.IsTrue(br.IsActivated, "the block entered the working zone");
            float t0 = br.ReleaseInterval * 0.5f;
            Assert.Greater(Vector3.Distance(start[0], br.Balls[0].transform.position), 0.02f, "the ball nearest the exit goes first");
            Assert.Less(Vector3.Distance(start[2], br.Balls[2].transform.position), 0.01f, $"the farthest waits ({t0:F2})");
            yield return Wait(0.8f);
            for (int i = 0; i < start.Length; i++)
            {
                var p = br.Balls[i].transform.position;
                Debug.Log($"[Radial] {br.name} ball {i}: moved {p.x - start[i].x:F2}, {p.y - start[i].y:F2}");
                Assert.Less(Mathf.Abs(p.x), Mathf.Abs(start[i].x) - 0.2f, $"ball {i} moves inward");
                Assert.Less(p.y, start[i].y - 0.05f, $"ball {i} moves down");
            }
        }

        [UnityTest]
        public IEnumerator MovingBall_EdgeBite_RemainderKeepsTheBiteAndItsMotion_AndStaysDangerous()
        {
            yield return StartParked(1);
            var br = Obstacles<BallBracket>()[0];
            TeleportBalloon(new Vector3(0f, br.transform.position.y - br.ActivationDistance + 0.2f, 0f));
            yield return Wait(0.45f);
            var ball = br.Balls[0];
            var v0 = ball.Body.linearVelocity;
            Assert.Greater(v0.magnitude, 0.5f, "the ball is moving");

            float ballR = ball.GetComponentInChildren<IntactView>().WholeRenderer.bounds.extents.x;
            var c = ball.transform.position;
            var toCentre = new Vector3(-Mathf.Sign(c.x), 0f, 0f);
            TeleportHole(c + toCentre * (ballR + Tuning.captureRadius - 0.15f));
            yield return null;
            TeleportHole(new Vector3(-Mathf.Sign(c.x) * 4f, c.y + 3f, 0f));
            int bite = ball.CapturedCount;
            var v1 = ball.Body.linearVelocity;
            var p1 = ball.transform.position;
            Assert.That(bite, Is.InRange(1, ball.Cells.Length / 2), "an edge bite");
            Assert.IsFalse(ball.GetComponentInChildren<IntactView>().IsIntact, "the bite is visible");
            Assert.IsTrue(ball.IsDangerous);
            Assert.Greater(v1.magnitude, v0.magnitude * 0.5f, "velocity is not reset by the bite");

            yield return Wait(0.3f);
            Debug.Log($"[Radial] moving ball bitten: {bite}/{ball.Cells.Length} cells, speed {v0.magnitude:F2} -> {v1.magnitude:F2}, moved {Vector3.Distance(p1, ball.transform.position):F2} after");
            Assert.Greater(Vector3.Distance(p1, ball.transform.position), 0.2f, "the remainder keeps moving");
            Assert.AreEqual(bite, ball.CapturedCount, "the bite stays (nothing grows back)");
            foreach (var cell in ball.Cells)
                if (!cell.IsCaptured) Assert.IsTrue(cell.View.enabled && cell.Collider.enabled && cell.IsDangerous, $"{cell.name}: remainder is drawn and still dangerous");
        }

        [UnityTest]
        public IEnumerator Retry_SeveralTimes_RestoresBallsBracketsAndCells()
        {
            yield return StartParked(1);
            var brackets = Obstacles<BallBracket>();
            var balls = new List<Piece>();
            foreach (var b in brackets) balls.AddRange(b.Balls);
            var start = new Vector3[balls.Count];
            for (int i = 0; i < start.Length; i++) start[i] = balls[i].transform.position;

            for (int attempt = 0; attempt < 3; attempt++)
            {
                TeleportBalloon(new Vector3(0f, brackets[0].transform.position.y - brackets[0].ActivationDistance + 0.2f, 0f));
                yield return Wait(0.6f);
                var c = balls[0].transform.position;
                TeleportHole(c + new Vector3(-Mathf.Sign(c.x) * (Tuning.captureRadius + 0.25f), 0f, 0f));
                yield return null;
                Assert.IsTrue(balls[0].IsBitten, "disturbed before Retry");

                Loop.Retry();
                for (int i = 0; i < balls.Count; i++)
                {
                    var b = balls[i];
                    Assert.Less(Vector3.Distance(start[i], b.transform.position), 0.001f, $"Retry #{attempt + 1}: {b.name} back at the outer side");
                    Assert.IsTrue(b.Body.isKinematic, $"Retry #{attempt + 1}: {b.name} waits again");
                    Assert.AreEqual(Vector3.zero, b.Body.linearVelocity, $"Retry #{attempt + 1}: {b.name} velocity");
                    Assert.IsFalse(b.IsBitten, $"Retry #{attempt + 1}: {b.name} whole");
                    Assert.IsTrue(b.GetComponentInChildren<IntactView>().IsIntact);
                    foreach (var cell in b.Cells) Assert.IsTrue(cell.Collider.enabled && cell.gameObject.activeSelf && !cell.View.enabled);
                }
                foreach (var br in brackets) Assert.IsFalse(br.IsActivated, $"Retry #{attempt + 1}: {br.name} inactive again");
                Loop.StartAttempt();
                Balloon.Rising = false;
                yield return null;
            }
        }
    }
}
