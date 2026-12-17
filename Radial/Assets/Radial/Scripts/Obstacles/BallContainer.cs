using Radial.Radial.Scripts.Destruction;
using UnityEngine;

namespace Radial.Radial.Scripts.Obstacles
{
    public class BallContainer : Obstacle
    {
        [SerializeField] private Piece[] _balls;

        public Piece[] Balls => _balls;

        public void Setup(Piece[] containerBalls) => _balls = containerBalls;

        public override void SetRunning(bool running)
        {
            base.SetRunning(running);
            if (!running) return;
            foreach (var ball in _balls) ball.Release();
        }
    }
}
