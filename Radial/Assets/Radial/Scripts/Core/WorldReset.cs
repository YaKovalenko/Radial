using Radial.Radial.Scripts.Balloon;
using Radial.Radial.Scripts.Destruction;
using Radial.Radial.Scripts.Input;
using Radial.Radial.Scripts.Levels;
using Radial.Radial.Scripts.Vortex;
using UnityEngine;

namespace Radial.Radial.Scripts.Core
{
    public class WorldReset
    {
        private readonly Level _level;
        private readonly SwallowAnimator _swallow;
        private readonly Balloon.Balloon _balloon;
        private readonly BalloonSensor _sensor;
        private readonly CameraFollow _camera;
        private readonly VortexController _vortex;
        private readonly IPointerInput _input;
        private readonly AbsorptionSystem _absorption;

        public WorldReset(Level level, SwallowAnimator swallow, Balloon.Balloon balloon, BalloonSensor sensor,
            CameraFollow camera, VortexController vortex, IPointerInput input, AbsorptionSystem absorption)
        {
            _level = level;
            _swallow = swallow;
            _balloon = balloon;
            _sensor = sensor;
            _camera = camera;
            _vortex = vortex;
            _input = input;
            _absorption = absorption;
        }

        public void Run()
        {
            _level.ResetState();
            _swallow.Clear();
            _balloon.ResetToStart();
            _sensor.Clear();
            _camera.Follow(_balloon.StartPosition);
            _vortex.Reset();
            _input.Reset();
            Physics.SyncTransforms();
            _absorption.Reset();
        }
    }
}
