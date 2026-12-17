namespace Radial.Radial.Scripts.Core
{
    public class AttemptState
    {
        public int Number { get; private set; }
        public GameState Result { get; internal set; } = GameState.Ready;
        public float Elapsed { get; internal set; }
        public float Progress { get; internal set; }
        public int CapturedCells { get; internal set; }

        internal void Begin()
        {
            Number++;
            Result = GameState.Ready;
            Elapsed = 0f;
            Progress = 0f;
            CapturedCells = 0;
        }
    }
}
