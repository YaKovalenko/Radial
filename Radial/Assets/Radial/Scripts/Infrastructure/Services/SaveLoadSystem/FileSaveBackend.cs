using System.IO;
using UnityEngine;

namespace Radial.Radial.Scripts.Infrastructure.Services.SaveLoadSystem
{
    public class FileSaveBackend : ISaveBackend
    {
        private static string SavePath => Path.Combine(Application.persistentDataPath, SaveConstants.SaveFileName);

        public string Read() => File.Exists(SavePath) ? File.ReadAllText(SavePath) : null;

        public void Write(string raw) => File.WriteAllText(SavePath, raw);

        public void Delete()
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
        }
    }
}
