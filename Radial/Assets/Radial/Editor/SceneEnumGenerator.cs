using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Radial.EditorTools
{
    [InitializeOnLoad]
    public static class SceneEnumGenerator
    {
        private const string Namespace = "Radial.Radial.Scripts.Infrastructure.Services.SceneManagement";
        private const string FilePath = "Radial/Scripts/Infrastructure/Services/SceneManagement/ScenesEnum.cs";

        static SceneEnumGenerator() => EditorBuildSettings.sceneListChanged += Generate;

        [MenuItem("Radial/Generate Scenes Enum")]
        public static void Generate()
        {
            string path = Path.Combine(Application.dataPath, FilePath);
            string code = Build(EditorBuildSettings.scenes);
            if (File.Exists(path) && File.ReadAllText(path) == code) return;
            File.WriteAllText(path, code);
            AssetDatabase.Refresh();
        }

        private static string Build(EditorBuildSettingsScene[] scenes)
        {
            var code = new StringBuilder();
            code.Append("namespace ").Append(Namespace).Append("\n{\n    public enum ScenesEnum\n    {\n");
            for (int i = 0; i < scenes.Length; i++)
                code.Append("        ").Append(Path.GetFileNameWithoutExtension(scenes[i].path)).Append(" = ").Append(i).Append(",\n");
            return code.Append("    }\n}\n").ToString();
        }
    }
}
