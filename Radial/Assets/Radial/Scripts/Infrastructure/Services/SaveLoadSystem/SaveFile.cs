using System;
using System.Collections.Generic;
using Radial.Radial.Scripts.Data.DataTypes;

namespace Radial.Radial.Scripts.Infrastructure.Services.SaveLoadSystem
{
    [Serializable]
    public class SaveFile
    {
        public int Version;
        public SaveMetaData Meta;
        public List<KeyValue<string, string>> Data = new List<KeyValue<string, string>>();

        public static SaveFile From(Dictionary<string, string> data)
        {
            var file = new SaveFile { Version = SaveConstants.SaveVersion, Meta = SaveMetaData.Create() };
            foreach (var pair in data) file.Data.Add(new KeyValue<string, string> { Key = pair.Key, Value = pair.Value });
            return file;
        }

        public Dictionary<string, string> ToDictionary()
        {
            var data = new Dictionary<string, string>(Data.Count);
            foreach (var entry in Data) data[entry.Key] = entry.Value;
            return data;
        }
    }
}
