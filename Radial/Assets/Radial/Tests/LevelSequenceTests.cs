using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Radial.Tests
{
    /// <summary>Three levels: each one is passable from start to finish, and NEXT moves to the following level.</summary>
    public class LevelSequenceTests : GameplaySceneFixture
    {
        [UnityTest]
        public IEnumerator EveryLevel_IsWinnable_In20To30Seconds([Values(0, 1, 2)] int level)
        {
            yield return LoadScene(start: true, levelIndex: level);
            var progress = Container.Resolve<LevelProgress>();
            Assert.AreEqual(level, progress.Index);
            float t0 = Time.time;
            yield return RunUntilFinished(60f, true);
            float duration = Time.time - t0;
            Debug.Log($"[Radial] level {level + 1}: {Loop.State} in {duration:F1}s, {Loop.Attempt.CapturedFragments} fragments captured, ended at y={Balloon.transform.position.y:F1} of {Level.FinishY:F1}");
            Assert.AreEqual(GameState.Won, Loop.State, $"level {level + 1} is passable");
            Assert.That(duration, Is.InRange(20f, 30f), "level length");
        }

        [UnityTest]
        public IEnumerator NextButton_LoadsTheFollowingLevel()
        {
            yield return LoadScene(start: true, levelIndex: 0);
            var hud = Object.FindFirstObjectByType<GameHud>();
            var next = hud.transform.Find("ResultPanel/NextButton").gameObject;
            yield return RunUntilFinished(60f, true);
            Assert.AreEqual(GameState.Won, Loop.State);
            Assert.IsTrue(next.activeInHierarchy, "NEXT is offered after a win");
            Assert.AreEqual("LEVEL 1", hud.transform.Find("LevelLabel").GetComponent<Text>().text);

            next.GetComponent<Button>().onClick.Invoke();
            yield return null;
            yield return null;
            var context = Object.FindFirstObjectByType<Zenject.SceneContext>();
            var progress = context.Container.Resolve<LevelProgress>();
            var loop = context.Container.Resolve<GameLoop>();
            Assert.AreEqual(1, progress.Index, "second level selected");
            Assert.AreEqual(GameState.Ready, loop.State);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.AreEqual("LEVEL 2", Object.FindFirstObjectByType<GameHud>().transform.Find("LevelLabel").GetComponent<Text>().text);
        }
    }
}
