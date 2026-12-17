namespace Radial.Radial.Scripts.Infrastructure.Services.SaveLoadSystem
{
    public interface ISaveHooks
    {
        void OnBeforeSave();
        void OnAfterSave();
        void OnBeforeLoad();
        void OnAfterLoad();
    }
}
