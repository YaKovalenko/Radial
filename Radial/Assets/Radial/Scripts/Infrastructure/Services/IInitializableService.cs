namespace Radial.Radial.Scripts.Infrastructure.Services
{
    public interface IInitializableService
    {
        int InitializationOrder { get; }
        void Initialize();
    }
}
