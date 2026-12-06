using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Prismbloom.EditorTools
{
    /// <summary>Batch-mode Android build entry point.</summary>
    public static class BuildScript
    {
        public const string ApkPath = "Builds/Android/Prismbloom.apk";

        [MenuItem("Prismbloom/Build Android APK")]
        public static void Build()
        {
            ProjectSetup.Setup();

            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            Debug.Log("[Prismbloom] Build " + summary.result + ", " + summary.totalSize + " bytes -> " + ApkPath);

            if (summary.result != BuildResult.Succeeded)
                throw new Exception("Android build failed: " + summary.result + " (" + summary.totalErrors + " errors)");
        }
    }
}
