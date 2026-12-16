namespace Radial
{
    public enum GameState
    {
        /// <summary>Attempt prepared, waiting for the first touch.</summary>
        Ready,
        Playing,
        Won,
        Lost,
    }

    /// <summary>Mutable data of the current attempt. Recreated in place by <see cref="GameLoop"/> for every attempt.</summary>
    public class AttemptState
    {
        public int Number { get; private set; }
        public GameState Result { get; internal set; } = GameState.Ready;
        public float Elapsed { get; internal set; }
        /// <summary>0 at the start line, 1 at the finish.</summary>
        public float Progress { get; internal set; }
        public int CapturedFragments { get; internal set; }

        internal void Begin()
        {
            Number++;
            Result = GameState.Ready;
            Elapsed = 0f;
            Progress = 0f;
            CapturedFragments = 0;
        }
    }
}
