using Radial.Radial.Scripts.Core;
using Radial.Radial.Scripts.Destruction;
using Radial.Radial.Scripts.Levels;
using Radial.Radial.Scripts.Vortex;
using UnityEngine;

namespace Radial.Radial.Scripts.Diagnostics
{
    public class Autopilot
    {
        public const float DefaultSpeed = 35f;
        private const float LookBelow = 0.9f;
        private const float LookAhead = 7f;
        private const float IdleLead = 3f;

        private readonly Level _level;
        private readonly VortexController _vortex;
        private readonly Balloon.Balloon _balloon;

        public Autopilot(Level level, VortexController vortex, Balloon.Balloon balloon)
        {
            _level = level;
            _vortex = vortex;
            _balloon = balloon;
        }

        public void Step(float deltaTime, float maxSpeed = DefaultSpeed)
        {
            float balloonY = _balloon.Position.y;
            var target = FindLowestThreat(balloonY, out var cell)
                ? Aim(cell.Collider.bounds.center)
                : new Vector3(0f, balloonY + IdleLead, 0f);
            _vortex.MoveTo(Vector3.MoveTowards(_vortex.Position, target, maxSpeed * deltaTime));
        }

        private bool FindLowestThreat(float balloonY, out Fragment best)
        {
            best = null;
            float bestY = float.MaxValue;
            var cells = _level.Fragments;
            for (int i = 0; i < cells.Count; i++)
                if (IsLowerThreat(cells[i], balloonY, bestY)) { best = cells[i]; bestY = best.Collider.bounds.min.y; }
            return best != null;
        }

        private static bool IsLowerThreat(Fragment cell, float balloonY, float bestY)
        {
            var bounds = cell.Collider.bounds;
            return cell.IsDangerous && InCorridor(bounds, balloonY) && bounds.min.y < bestY;
        }

        private static bool InCorridor(Bounds bounds, float balloonY)
        {
            float half = GameplayConstants.CorridorHalfWidth;
            if (bounds.max.x < -half || bounds.min.x > half) return false;
            return bounds.max.y >= balloonY - LookBelow && bounds.min.y <= balloonY + LookAhead;
        }

        private static Vector3 Aim(Vector3 centre)
        {
            float reach = GameplayConstants.CorridorHalfWidth - 0.1f;
            return new Vector3(Mathf.Clamp(centre.x, -reach, reach), centre.y, 0f);
        }
    }
}
