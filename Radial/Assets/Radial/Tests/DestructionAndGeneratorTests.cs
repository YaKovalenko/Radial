using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Radial.Tests
{
    /// <summary>Whole model until the first capture, then separate pieces; generated levels after the static ones.</summary>
    public class DestructionAndGeneratorTests : GameplaySceneFixture
    {
        // ---------------- whole model → fragments ----------------

        [UnityTest]
        public IEnumerator WholeModel_UntilFirstCapture_ThenSeparatePieces_RetryRestoresIt()
        {
            yield return LoadScene(levelIndex: 0);
            Assert.Greater(Level.IntactViews.Count, 3, "obstacles have whole-model views");
            int covered = 0;
            foreach (var v in Level.IntactViews)
            {
                Assert.IsTrue(v.IsIntact && v.GetComponent<MeshRenderer>().enabled, $"{v.name}: whole model shown at start");
                foreach (var f in v.Fragments)
                {
                    Assert.IsFalse(f.GetComponentInChildren<SpriteRenderer>(true).enabled, $"{f.name}: piece hidden while whole");
                    Assert.IsTrue(f.Collider.enabled, $"{f.name}: collider always the fragment's own");
                    covered++;
                }
            }

            // shared assets: every instance of an obstacle draws the same baked mesh, equal pieces share one sprite
            var meshes = new Dictionary<string, Mesh>();
            foreach (var v in Level.IntactViews)
            {
                var mesh = v.GetComponent<MeshFilter>().sharedMesh;
                string key = v.transform.parent.name.Replace("(Clone)", "") + "/" + mesh.name;
                if (meshes.TryGetValue(mesh.name, out var other)) Assert.AreSame(other, mesh, $"{key}: one mesh for all instances");
                meshes[mesh.name] = mesh;
            }
            var tiles = new List<Fragment>();
            foreach (var f in Level.Fragments) if (f.name.StartsWith("Tile_")) tiles.Add(f);
            var sprite = tiles[0].GetComponentInChildren<SpriteRenderer>(true).sprite;
            foreach (var t in tiles) Assert.AreSame(sprite, t.GetComponentInChildren<SpriteRenderer>(true).sprite, "equal tiles share the sprite");
            Debug.Log($"[Radial] whole-model views: {Level.IntactViews.Count} renderers cover {covered} fragments ({meshes.Count} distinct baked meshes)");

            var view = tiles[0].GetComponentInParent<Obstacle>().GetComponentInChildren<IntactView>();
            var piece = System.Array.Find(view.Fragments, f => f.name == "Tile_0_4");
            Loop.StartAttempt();
            piece.Capture(VortexView.transform, Tuning);
            Assert.IsFalse(view.IsIntact, "first capture switches to pieces");
            Assert.IsFalse(view.GetComponent<MeshRenderer>().enabled);
            foreach (var f in view.Fragments)
                Assert.IsTrue(f.GetComponentInChildren<SpriteRenderer>(true).enabled, $"{f.name}: drawn as a piece now");
            Assert.IsFalse(piece.Collider.enabled, "captured piece is harmless at once");
            Assert.AreEqual(Fragment.CapturedSortingOrder, piece.GetComponentInChildren<SpriteRenderer>().sortingOrder, "drawn over the hole while swallowed");
            foreach (var v in Level.IntactViews) if (v != view) Assert.IsTrue(v.IsIntact, $"{v.name}: other obstacles stay whole");
            yield return null;

            Loop.Retry();
            foreach (var v in Level.IntactViews)
            {
                Assert.IsTrue(v.IsIntact && v.GetComponent<MeshRenderer>().enabled, $"{v.name}: whole again after Retry");
                foreach (var f in v.Fragments) Assert.IsFalse(f.GetComponentInChildren<SpriteRenderer>(true).enabled);
            }
        }

        [UnityTest]
        public IEnumerator CapturedPieces_BreakIntoChips_ThatSwirlAway()
        {
            yield return LoadScene(levelIndex: 0);
            var debris = Container.Resolve<DebrisSwarm>();
            Loop.StartAttempt();
            Balloon.Rising = false;

            // the hole eats the centre of the tile wall: every tile becomes a handful of chips
            Vortex.MoveTo(new Vector3(0f, 8.5f, 0f));
            yield return null;
            yield return null;
            int tiles = 0;
            foreach (var f in Level.Fragments) if (f.IsCaptured) { tiles++; Assert.IsFalse(f.View.enabled, $"{f.name}: replaced by its chips"); }
            Assert.Greater(tiles, 0);
            int tileChips = debris.ActiveCount;
            Assert.GreaterOrEqual(tileChips, tiles * 6, "a tile breaks into several chips");

            // spheres and beams break too; a round piece gives chips only inside its circle
            TiltingBracket bracket = null;
            foreach (var o in Level.Obstacles) if (o is TiltingBracket b) { bracket = b; break; }
            int before = debris.ActiveCount;
            bracket.Sphere.Capture(VortexView.transform, Tuning);
            debris.Burst(bracket.Sphere);
            int sphereChips = debris.ActiveCount - before;
            Fragment beam = null;
            foreach (var f in bracket.GetComponentsInChildren<Fragment>()) if (f.name == "Top") beam = f;
            before = debris.ActiveCount;
            beam.Capture(VortexView.transform, Tuning);
            debris.Burst(beam);
            int beamChips = debris.ActiveCount - before;
            Debug.Log($"[Radial] chips: {tiles} tiles -> {tileChips}, sphere -> {sphereChips}, beam -> {beamChips}");
            Assert.That(sphereChips, Is.InRange(9, 15), "sphere: 4x4 grid minus the corners outside the circle");
            Assert.GreaterOrEqual(beamChips, 3, "beam");
            Assert.IsFalse(bracket.Sphere.View.enabled);

            // one object, one renderer, no allocation per burst
            Assert.AreEqual(0, debris.transform.childCount, "no GameObject per chip");
            Assert.AreEqual(1, debris.GetComponentsInChildren<Renderer>().Length, "all chips are one mesh");
            Fragment probe = null;
            foreach (var f in Level.Fragments) if (!f.IsCaptured && f.name.StartsWith("Tile_")) { probe = f; break; }
            probe.Capture(VortexView.transform, Tuning);
            long bytes = System.GC.GetAllocatedBytesForCurrentThread();
            debris.Burst(probe);
            bytes = System.GC.GetAllocatedBytesForCurrentThread() - bytes;
            Debug.Log($"[Radial] chip burst allocated {bytes} B; {debris.ActiveCount} chips alive in one mesh of {debris.Capacity}");
            Assert.AreEqual(0, bytes, "burst allocates nothing");

            // the chips swirl into the hole and are gone after the swallow
            for (float t = 0f; t < Tuning.swallowDuration * 1.6f + 0.1f; t += Time.deltaTime) yield return null;
            Assert.AreEqual(0, debris.ActiveCount, "all chips swallowed");

            // Retry: no chips left over, pieces whole again
            Vortex.MoveTo(new Vector3(3f, 8.5f, 0f));
            yield return null;
            yield return null;
            Assert.Greater(debris.ActiveCount, 0);
            Loop.Retry();
            Assert.AreEqual(0, debris.ActiveCount, "Retry clears the chips");
            Assert.IsTrue(bracket.Sphere.View.enabled, "loose sphere shown again");
        }

        // ---------------- generated levels ----------------

        static List<string> Names(LevelLayout layout)
        {
            var list = new List<string>();
            foreach (var e in layout.blocks) list.Add(e.block.name);
            return list;
        }

        static float Length(LevelLayout layout)
        {
            float y = 0f;
            foreach (var e in layout.blocks) y += e.gapBefore + e.block.Length;
            return y;
        }

        [UnityTest]
        public IEnumerator Generator_SameNumberSameLevel_SlotsFollowTheTemplates()
        {
            yield return LoadScene(levelIndex: 0);
            var gen = Container.Resolve<LevelGenerator>();
            var cfg = gen.Config;
            Assert.GreaterOrEqual(cfg.templates.Count, 2, "two templates");
            var distinct = new HashSet<string>();
            for (int n = 4; n <= 23; n++)
            {
                var used = new List<string>();
                var a = gen.Generate(n, used);
                var b = gen.Generate(n);
                CollectionAssert.AreEqual(Names(a), Names(b), $"level {n}: the seed gives the same combination");
                Assert.GreaterOrEqual(Length(a), cfg.minLength, $"level {n}: long enough");

                // categories in order = concatenation of the used templates (the last one may be cut by the length)
                var expected = new List<BlockCategory>();
                foreach (var name in used) expected.AddRange(cfg.templates.Find(t => t.name == name).slots);
                for (int i = 0; i < a.blocks.Count; i++)
                    Assert.AreEqual(expected[i], gen.CategoryOf(a.blocks[i].block), $"level {n} slot {i}: category from template");
                for (int i = 1; i < a.blocks.Count; i++)
                    Assert.AreNotEqual(a.blocks[i - 1].block, a.blocks[i].block, $"level {n}: no block twice in a row");
                distinct.Add(string.Join(",", Names(a)));
                if (n <= 6) Debug.Log($"[Radial] level {n}: {string.Join(" + ", used)} -> {string.Join(", ", Names(a))}, length {Length(a):F1}");
            }
            Assert.Greater(distinct.Count, 10, "different levels get different combinations");
        }

        [UnityTest]
        public IEnumerator AfterStaticLevels_NextIsGenerated_LossRepeatsTheSameCombination()
        {
            yield return LoadScene(levelIndex: 2); // last static level
            var progress = Container.Resolve<LevelProgress>();
            Assert.IsFalse(progress.IsGenerated);
            Container.Resolve<LevelNavigator>().GoToNextLevel();
            yield return null;
            yield return null;
            var context = Object.FindFirstObjectByType<Zenject.SceneContext>();
            progress = context.Container.Resolve<LevelProgress>();
            var level = context.Container.Resolve<Level>();
            var loop = context.Container.Resolve<GameLoop>();
            var vortex = context.Container.Resolve<VortexController>();
            Assert.AreEqual(3, progress.Index);
            Assert.IsTrue(progress.IsGenerated, "level 4 comes from the generator");
            var names = Names(progress.CurrentLayout);
            CollectionAssert.AreEqual(Names(context.Container.Resolve<LevelGenerator>().Generate(4)), names);

            var blocks = new List<string>();
            foreach (Transform b in Object.FindFirstObjectByType<LevelRoot>().transform) if (b.GetComponent<Block>()) blocks.Add(b.name);
            CollectionAssert.AreEqual(names, blocks, "the scene is built from the generated layout");

            // lose, Retry: the same combination is played again
            loop.StartAttempt();
            vortex.MoveTo(new Vector3(4.2f, 3f, 0f));
            for (float t = 0f; t < 30f && loop.State == GameState.Playing; t += Time.deltaTime) yield return null;
            Assert.AreEqual(GameState.Lost, loop.State);
            loop.Retry();
            CollectionAssert.AreEqual(names, Names(progress.CurrentLayout), "Retry keeps the combination");
            var after = new List<string>();
            foreach (Transform b in Object.FindFirstObjectByType<LevelRoot>().transform) if (b.GetComponent<Block>()) after.Add(b.name);
            CollectionAssert.AreEqual(blocks, after);
            Debug.Log($"[Radial] level 4 (generated): {string.Join(", ", names)}; lost, Retry kept it");
        }

        [UnityTest]
        public IEnumerator GeneratedLevels_AreWinnable([Values(3, 4, 5)] int levelIndex)
        {
            yield return LoadScene(start: true, levelIndex: levelIndex);
            float t0 = Time.time;
            yield return RunUntilFinished(70f, true);
            float duration = Time.time - t0;
            var names = Names(Container.Resolve<LevelProgress>().CurrentLayout);
            Debug.Log($"[Radial] generated level {levelIndex + 1}: {Loop.State} in {duration:F1}s [{string.Join(", ", names)}] at y={Balloon.transform.position.y:F1} of {Level.FinishY:F1}");
            Assert.AreEqual(GameState.Won, Loop.State, $"generated level {levelIndex + 1} is passable");
            Assert.That(duration, Is.InRange(18f, 32f), "generated level length");
        }
    }
}
