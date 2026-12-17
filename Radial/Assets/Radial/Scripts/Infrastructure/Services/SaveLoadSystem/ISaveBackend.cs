namespace Radial.Radial.Scripts.Infrastructure.Services.SaveLoadSystem
{
    public interface ISaveBackend
    {
        string Read();
        void Write(string raw);
        void Delete();
    }
}
