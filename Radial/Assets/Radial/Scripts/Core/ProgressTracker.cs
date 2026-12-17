using Radial.Radial.Scripts.Levels;
using UnityEngine;

namespace Radial.Radial.Scripts.Core
{
    public class ProgressTracker
    {
        private readonly AttemptState _attempt;
        private readonly Level _level;
        private readonly Balloon.Balloon _balloon;

        public ProgressTracker(AttemptState attempt, Level level, Balloon.Balloon balloon)
        {
            _attempt = attempt;
            _level = level;
            _balloon = balloon;
        }

        public void Advance(float deltaTime)
        {
            _attempt.Elapsed += deltaTime;
            float start = _balloon.StartPosition.y;
            float span = Mathf.Max(1f, _level.FinishY - start);
            _attempt.Progress = Mathf.Clamp01((_balloon.Position.y - start) / span);
        }
    }
}
