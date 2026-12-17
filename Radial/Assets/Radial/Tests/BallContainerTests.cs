using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Radial.Tests
{
    /// <summary>Containers with balls: balls rest while the container is intact and fall under gravity once it is broken.</summary>
    public class BallContainerTests : GameplaySceneFixture
    {
        List<BallContainer> Containers()
        {
            var list = new List<BallContainer>();
            foreach (var o in Level.Obstacles) if (o is BallContainer c) list.Add(c);
            Assert.GreaterOrEqual(list.Count, 2, "the level has ball containers");
            return list;
        }

        [UnityTest]
        public IEnumerator Balls_RestInIntactContainer_FallWhenItIsBroken_AndStayDangerous()
        {
            yield return LoadScene(levelIndex: 1); // level 2: ball cups
            var container = Containers()[0];
            foreach (var b in container.Balls) Assert.IsTrue(b.Body.isKinematic, "balls are still before the start");

            Loop.StartAttempt();
            foreach (var b in container.Balls) Assert.IsFalse(b.Body.isKinematic, "balls are physical while playing");
            var start = new float[container.Balls.Length];
            for (int i = 0; i < start.Length; i++) start[i] = container.Balls[i].transform.position.y;

            // intact container holds the balls
            for (float t = 0f; t < 1f; t += Time.deltaTime) yield return null;
            for (int i = 0; i < start.Length; i++)
                Assert.AreEqual(start[i], container.Balls[i].transform.position.y, 0.1f, $"{container.Balls[i].name} rests on the bottom");

            // break the bottom (as the hole would): the balls lose their support
            foreach (var f in container.GetComponentsInChildren<Fragment>())
                if (f.PieceName.StartsWith("Bottom_")) f.Capture(VortexView.transform, Tuning);
            for (float t = 0f; t < 0.6f; t += Time.deltaTime) yield return null;

            for (int i = 0; i < start.Length; i++)
            {
                var ball = container.Balls[i];
                float drop = start[i] - ball.transform.position.y;
                Debug.Log($"[Radial] {ball.name} fell {drop:F2} units in 0.6 s, velocity {ball.Body.linearVelocity.y:F2}");
                Assert.Greater(drop, 1f, $"{ball.name} falls under gravity");
                Assert.Less(ball.Body.linearVelocity.y, -2f, $"{ball.name} accelerates downward");
                Assert.IsTrue(ball.IsDangerous, $"{ball.name} stays dangerous until captured");
            }
        }

        [UnityTest]
        public IEnumerator FallenBalls_AreRestoredByRetry()
        {
            yield return LoadScene(levelIndex: 1); // level 2: ball cups
            var container = Containers()[0];
            var start = new Vector3[container.Balls.Length];
            for (int i = 0; i < start.Length; i++) start[i] = container.Balls[i].transform.position;
            Loop.StartAttempt();
            foreach (var f in container.GetComponentsInChildren<Fragment>())
                if (!f.PieceName.StartsWith("Ball_")) f.Capture(VortexView.transform, Tuning);
            for (float t = 0f; t < 0.5f; t += Time.deltaTime) yield return null;

            Loop.Retry();
            for (int i = 0; i < start.Length; i++)
            {
                var b = container.Balls[i];
                Assert.Less(Vector3.Distance(start[i], b.transform.position), 0.01f, $"{b.name} back in the container");
                Assert.IsTrue(b.Body.isKinematic, $"{b.name} still until the next start");
                Assert.AreEqual(Vector3.zero, b.Body.linearVelocity);
            }
            for (int i = 0; i < 30; i++) yield return null; // Ready: nothing moves
            for (int i = 0; i < start.Length; i++)
                Assert.Less(Vector3.Distance(start[i], container.Balls[i].transform.position), 0.01f);
        }
    }
}

namespace Radial.Tests
{
    /// <summary>The wide vault of level 2: plugs hold the balls; once the plugs are eaten the balls roll through the opening.</summary>
    public class BallVaultTests : GameplaySceneFixture
    {
        [UnityTest]
        public IEnumerator VaultBalls_RollIntoThePathWhenPlugsAreEaten()
        {
            yield return LoadScene(levelIndex: 1); // level 2 ends with the ball vault
            BallContainer vault = null;
            foreach (var o in Level.Obstacles) if (o is BallContainer c) vault = c;
            Assert.IsNotNull(vault, "level 2 ends with the ball vault");

            Loop.StartAttempt();
            for (float t = 0f; t < 1.5f; t += Time.deltaTime) yield return null; // balls settle against the plugs
            foreach (var b in vault.Balls)
                Assert.Greater(Mathf.Abs(b.transform.position.x), 0.8f, $"{b.name} held outside the opening while plugs are intact");

            float[] startY = new float[vault.Balls.Length];
            for (int i = 0; i < startY.Length; i++) startY[i] = vault.Balls[i].transform.position.y;
            foreach (var f in vault.GetComponentsInChildren<Fragment>())
                if (f.PieceName.StartsWith("Plug_")) f.Capture(VortexView.transform, Tuning);
            for (float t = 0f; t < 2.5f; t += Time.deltaTime) yield return null;

            int fellThrough = 0;
            for (int i = 0; i < vault.Balls.Length; i++)
            {
                var b = vault.Balls[i];
                if (!b.gameObject.activeSelf || b.transform.position.y < startY[i] - 1.5f) fellThrough++;
                if (b.gameObject.activeSelf) Assert.IsTrue(b.IsDangerous, $"{b.name} stays dangerous until captured");
            }
            Debug.Log($"[Radial] vault: {fellThrough}/{vault.Balls.Length} balls rolled through the opening in 2.5 s");
            Assert.GreaterOrEqual(fellThrough, 2, "balls roll down the slope and drop through the opening");
        }
    }
}
