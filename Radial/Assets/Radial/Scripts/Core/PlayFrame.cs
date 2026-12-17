using Radial.Radial.Scripts.Balloon;
using Radial.Radial.Scripts.Levels;
using Radial.Radial.Scripts.Vortex;

namespace Radial.Radial.Scripts.Core
{
    public class PlayFrame
    {
        private readonly CameraFollow _camera;
        private readonly VortexController _vortex;
        private readonly Level _level;
        private readonly Balloon.Balloon _balloon;
        private readonly AbsorptionSystem _absorption;
        private readonly ContactJudge _judge;
        private readonly ProgressTracker _progress;
        private readonly AttemptState _attempt;

        public PlayFrame(CameraFollow camera, VortexController vortex, Level level, Balloon.Balloon balloon,
            AbsorptionSystem absorption, ContactJudge judge, ProgressTracker progress, AttemptState attempt)
        {
            _camera = camera;
            _vortex = vortex;
            _level = level;
            _balloon = balloon;
            _absorption = absorption;
            _judge = judge;
            _progress = progress;
            _attempt = attempt;
        }

        public GameState Run(float deltaTime)
        {
            MoveViews(deltaTime);
            _level.NotifyBalloonHeight(_balloon.Position.y);
            _attempt.CapturedCells += _absorption.Capture();
            var verdict = _judge.Decide();
            if (verdict != GameState.Playing) return verdict;
            _absorption.StorePositions();
            _progress.Advance(deltaTime);
            return GameState.Playing;
        }

        private void MoveViews(float deltaTime)
        {
            _camera.Follow(_balloon.Position);
            _vortex.ApplyPosition(deltaTime);
        }
    }
}
