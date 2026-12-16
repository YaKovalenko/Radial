namespace Radial
{
    /// <summary>Anything that must return to its initial state when the attempt is restarted.</summary>
    public interface IResettable
    {
        void ResetState();
    }
}
