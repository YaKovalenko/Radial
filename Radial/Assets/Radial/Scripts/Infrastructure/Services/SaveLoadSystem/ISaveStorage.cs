namespace Radial.Radial.Scripts.Infrastructure.Services.SaveLoadSystem
{
    public interface ISaveStorage
    {
        void Load();
        void Save();
        void Set(string key, string value, bool saveImmediately = true);
        string Get(string key, string fallback = null);
        void Clear();
    }
}
