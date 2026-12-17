using Radial.Radial.Scripts.Balloon;

namespace Radial.Radial.Scripts.Core
{
    public class ContactJudge
    {
        private readonly BalloonSensor _sensor;

        public ContactJudge(BalloonSensor sensor) => _sensor = sensor;

        public GameState Decide()
        {
            if (_sensor.DangerousContactCount() > 0) return GameState.Lost;
            if (_sensor.TouchedFinish) return GameState.Won;
            _sensor.Clear();
            return GameState.Playing;
        }
    }
}
