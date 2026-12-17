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
        public IEnumerator WholeModel_UntilFirstCapture_ThenSurvivingCellsInPlace_RetryRestoresIt()
        {
            yield return LoadScene(levelIndex: 0);
            Assert.Greater(Level.IntactViews.Count, 30, "every piece has its whole view");
            int covered = 0;
            foreach (var v in Level.IntactViews)
            {
                Assert.IsTrue(v.IsIntact && v.WholeRenderer.enabled, $"{v.name}: whole look shown at start");
                foreach (var f in v.Fragments)
                {
                    Assert.IsFalse(f.View.enabled, $"{f.name}: cell hidden while whole");
                    Assert.IsTrue(f.Collider.enabled, $"{f.name}: contact is checked against the real cells from the start");
                    covered++;
                }
            }
            // shared assets: equal cells share one sprite and material, prepared in the editor
            var tiles = new List<Fragment>();
            foreach (var f in Level.Fragments) if (f.PieceName.StartsWith("Tile_")) tiles.Add(f);
            var sprite = ((SpriteRenderer)tiles[0].View).sprite;
            var mat = tiles[0].View.sharedMaterial;
            foreach (var t in tiles)
            {
                Assert.AreSame(sprite, ((SpriteRenderer)t.View).sprite, "equal cells share the sprite");
                Assert.AreSame(mat, t.View.sharedMaterial, "and the material");
            }
            Debug.Log($"[Radial] {Level.IntactViews.Count} whole views over {covered} prepared cells ({Level.Fragments.Count} fragments in the level)");

            // touch one corner cell of one tile: only that tile switches to its cells, in the same step
            Piece tile = null;
            foreach (var p in Level.Pieces) if (p.name == "Tile_0_4") { tile = p; break; }
            var view = tile.GetComponentInChildren<IntactView>();
            var corner = tile.Cells[0];
            Loop.StartAttempt();
            corner.Capture(VortexView.transform, Tuning);
            Assert.IsFalse(view.IsIntact, "first capture switches this tile to cells");
            Assert.IsFalse(view.WholeRenderer.enabled);
            foreach (var f in tile.Cells)
                if (f != corner) Assert.IsTrue(f.View.enabled && f.Collider.enabled && !f.IsCaptured, $"{f.name}: surviving cell shown in place");
            Assert.IsFalse(corner.Collider.enabled, "captured cell is harmless at once");
            Assert.AreEqual(Fragment.CapturedSortingOrder, corner.View.sortingOrder, "drawn over the hole while swallowed");
            Assert.Less(corner.transform.position.z, VortexView.transform.position.z - 0.9f, "in front of the hole's disc and rim");
            foreach (var v in Level.IntactViews) if (v != view) Assert.IsTrue(v.IsIntact, $"{v.name}: other tiles stay whole");
            yield return null;

            Loop.Retry();
            foreach (var v in Level.IntactViews)
            {
                Assert.IsTrue(v.IsIntact && v.WholeRenderer.enabled, $"{v.name}: whole again after Retry");
                foreach (var f in v.Fragments) Assert.IsFalse(f.View.enabled);
            }
        }

        [UnityTest]
        public IEnumerator RoundPieces_AreCutInsideTheirDisc()
        {
            yield return LoadScene(levelIndex: 0);
            TiltingBracket bracket = null;
            foreach (var o in Level.Obstacles) if (o is TiltingBracket b) { bracket = b; break; }
            var sphere = bracket.Sphere;
            var whole = sphere.GetComponentInChildren<IntactView>().WholeRenderer.bounds;
            float r = whole.extents.x;
            int clipped = 0;
            float area = 0f;
            foreach (var c in sphere.Cells)
            {
                var b = c.Collider.bounds;
                area += b.size.x * b.size.y;
                if (c.View is MeshRenderer) clipped++;
                // the farthest corner of the cell's box may poke out only where the cell was clipped to the rim
                Assert.Less(Vector2.Distance(b.center, whole.center), r, $"{c.name}: inside the disc");
            }
            Debug.Log($"[Radial] sphere: {sphere.Cells.Length} cells, {clipped} clipped to the disc, box area {area:F2} vs disc {Mathf.PI * r * r:F2}");
            Assert.Greater(sphere.Cells.Length, 20);
            Assert.Greater(clipped, 8, "edge cells follow the outline");
            Assert.AreEqual(Mathf.PI * r * r, area, Mathf.PI * r * r * 0.2f, "cells cover the disc");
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
