using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Radial.EditorTools
{
    /// <summary>
    /// Benchmark player: Development build with the RADIAL_BENCH define (the autopilot plays levels 1-3 and logs
    /// "[RadialBench]" lines, then quits). Menu Radial/Build Android Benchmark, or batch mode -executeMethod.
    /// </summary>
    public static class BenchBuild
    {
        public const string ApkPath = "Builds/RadialBench.apk";

        [MenuItem("Radial/Build Android Benchmark")]
        public static void Android()
        {
            PlayerSettings.enableFrameTimingStats = true;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { PrototypeBuilder.ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development,
                extraScriptingDefines = new[] { "RADIAL_BENCH" },
            };
            // own package id: the benchmark never replaces the game installed on the phone
            string id = PlayerSettings.GetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android);
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, id + ".bench");
            BuildReport report;
            try { report = BuildPipeline.BuildPlayer(options); }
            finally { PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, id); }
            Debug.Log($"[Radial] benchmark build: {report.summary.result}, {report.summary.totalSize / 1048576f:F1} MB, {report.summary.totalTime}");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
