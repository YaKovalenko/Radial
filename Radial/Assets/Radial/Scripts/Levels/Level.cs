using System.Collections.Generic;
using Radial.Radial.Scripts.Destruction;
using Radial.Radial.Scripts.Obstacles;

namespace Radial.Radial.Scripts.Levels
{
    public class Level
    {
        private readonly LevelProgress _progress;
        private readonly LevelAssembler _assembler;
        private readonly CellRegistry _registry;
        private readonly List<Block> _blocks = new List<Block>(16);
        private readonly List<Fragment> _fragments = new List<Fragment>(1024);
        private readonly List<Fragment> _movingFragments = new List<Fragment>(512);
        private readonly List<Piece> _pieces = new List<Piece>(256);
        private readonly List<Obstacle> _obstacles = new List<Obstacle>(32);
        private readonly List<IZoneActivated> _zoneActivated = new List<IZoneActivated>(8);

        public Level(LevelProgress progress, LevelAssembler assembler, CellRegistry registry)
        {
            _progress = progress;
            _assembler = assembler;
            _registry = registry;
        }

        public bool IsBuilt { get; private set; }
        public float StartY { get; private set; }
        public float FinishY { get; private set; }
        public IReadOnlyList<Fragment> Fragments => _fragments;
        public IReadOnlyList<Fragment> MovingFragments => _movingFragments;
        public IReadOnlyList<Piece> Pieces => _pieces;
        public IReadOnlyList<Obstacle> Obstacles => _obstacles;

        public void Build()
        {
            if (IsBuilt) return;
            IsBuilt = true;
            StartY = _assembler.StartY;
            FinishY = _assembler.Assemble(_progress.CurrentLayout, _blocks);
            foreach (var block in _blocks) Collect(block);
        }

        public void ResetState()
        {
            foreach (var piece in _pieces) piece.ResetState();
            foreach (var obstacle in _obstacles) obstacle.ResetState();
        }

        public void NotifyBalloonHeight(float y)
        {
            for (int i = 0; i < _zoneActivated.Count; i++) _zoneActivated[i].OnBalloonHeight(y);
        }

        public void SetRunning(bool running)
        {
            foreach (var obstacle in _obstacles) obstacle.SetRunning(running);
        }

        private void Collect(Block block)
        {
            foreach (var piece in block.Pieces) AddPiece(piece);
            foreach (var obstacle in block.Obstacles) AddObstacle(obstacle);
        }

        private void AddPiece(Piece piece)
        {
            _pieces.Add(piece);
            piece.Initialize();
            foreach (var cell in piece.Cells) AddCell(cell);
        }

        private void AddCell(Fragment cell)
        {
            _fragments.Add(cell);
            _registry.Register(cell);
            if (cell.CanMove) _movingFragments.Add(cell);
        }

        private void AddObstacle(Obstacle obstacle)
        {
            _obstacles.Add(obstacle);
            if (obstacle is IZoneActivated zone) _zoneActivated.Add(zone);
        }
    }
}
