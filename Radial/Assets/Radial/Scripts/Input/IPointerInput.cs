namespace Radial.Radial.Scripts.Input
{
    public interface IPointerInput
    {
        PointerSample Current { get; }
        void Poll();
        void Reset();
    }
}
