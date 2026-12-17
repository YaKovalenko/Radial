using System.Collections.Generic;
using UnityEngine;

namespace Radial
{
    /// <summary>
    /// Runtime level: blocks from the <see cref="LevelLayout"/> stacked upward under the scene's level root,
    /// with the finish after the last block. Built once per scene; every attempt resets it in place.
    /// </summary>
    public class Level
    {
        readonly LevelProgress _progress;
        readonly LevelRoot _root;
        readonly List<Fragment> _fragments = new List<Fragment>(256);
        readonly List<Obstacle> _obstacles = new List<Obstacle>(32);
        readonly List<IntactView> _intactViews = new List<IntactView>(32);
        readonly List<Piece> _pieces = new List<Piece>(256);

        public Level(LevelProgress progress, LevelRoot root)
        {
            _progress = progress;
            _root = root;
        }

        public bool IsBuilt { get; private set; }
        public float StartY { get; private set; }
        public float FinishY { get; private set; }
        public IReadOnlyList<Fragment> Fragments => _fragments;
        public IReadOnlyList<Obstacle> Obstacles => _obstacles;
        public IReadOnlyList<IntactView> IntactViews => _intactViews;
        public IReadOnlyList<Piece> Pieces => _pieces;

        public void Build()
        {
            if (IsBuilt) return;
            IsBuilt = true;
            Transform root = _root.transform;
            StartY = root.position.y;
            var layout = _progress.CurrentLayout;
            float y = StartY + layout.startOffset;
            foreach (var e in layout.blocks)
            {
                if (!e.block) continue;
                y += e.gapBefore;
                // blocks need no injection: plain prefab instances
                var b = Object.Instantiate(e.block, new Vector3(e.offsetX, y, 0f), Quaternion.identity, root);
                b.name = e.block.name;
                y += b.Length;
            }
            FinishY = y + layout.finishGap;
            _root.Finish.position = new Vector3(0f, FinishY, 0f);

            root.GetComponentsInChildren(true, _fragments);
            root.GetComponentsInChildren(true, _obstacles);
            root.GetComponentsInChildren(true, _intactViews);
            root.GetComponentsInChildren(true, _pieces);
            for (int i = 0; i < _fragments.Count; i++) _fragments[i].Initialize();
        }

        /// <summary>Fragments first, then obstacle behaviour (which reads its fragments' restored poses), then the whole-model views.</summary>
        public void ResetState()
        {
            for (int i = 0; i < _fragments.Count; i++) _fragments[i].ResetState();
            for (int i = 0; i < _pieces.Count; i++) _pieces[i].ResetState();
            for (int i = 0; i < _obstacles.Count; i++) _obstacles[i].ResetState();
            for (int i = 0; i < _intactViews.Count; i++) _intactViews[i].ResetState();
        }

        public void NotifyBalloonHeight(float y)
        {
            for (int i = 0; i < _obstacles.Count; i++) _obstacles[i].OnBalloonHeight(y);
        }

        public void SetRunning(bool running)
        {
            for (int i = 0; i < _obstacles.Count; i++) _obstacles[i].SetRunning(running);
        }
    }
}
