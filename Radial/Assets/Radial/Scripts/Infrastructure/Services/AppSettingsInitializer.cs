namespace Radial.Radial.Scripts.Infrastructure.Services
{
    public class AppSettingsInitializer : IInitializableService
    {
        public int InitializationOrder => ServiceInitializationOrder.AppSettings;

        public void Initialize() => AppSettings.Apply();
    }
}
