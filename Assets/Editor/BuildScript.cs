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
            ConfigureAndroidTools();
            ProjectSetup.Setup();

            // Optional emulator build: x86_64 is added to the ARM64 release only when
            // PRISMBLOOM_EMULATOR=1, so the shipping APK stays ARM64-only.
            var emulator = Environment.GetEnvironmentVariable("PRISMBLOOM_EMULATOR");
            if (emulator == "1" || emulator == "x86")
            {
                PlayerSettings.Android.targetArchitectures = emulator == "x86"
                    ? AndroidArchitecture.X86_64
                    : AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
                Debug.Log("[Prismbloom] Emulator build: " + PlayerSettings.Android.targetArchitectures);
            }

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

        /// <summary>
        /// Points the Android module at JDK/SDK/NDK installs. The module's own embedded
        /// copies are preferred; environment variables override them when set.
        /// </summary>
        public static void ConfigureAndroidTools()
        {
            var player = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer");
            var jdk = Environment.GetEnvironmentVariable("PRISMBLOOM_JDK");
            var sdk = Environment.GetEnvironmentVariable("PRISMBLOOM_SDK");
            var ndk = Environment.GetEnvironmentVariable("PRISMBLOOM_NDK");
            if (string.IsNullOrEmpty(jdk)) jdk = Path.Combine(player, "OpenJDK");
            if (string.IsNullOrEmpty(sdk)) sdk = Path.Combine(player, "SDK");
            if (string.IsNullOrEmpty(ndk)) ndk = Path.Combine(player, "NDK");

            if (Directory.Exists(jdk)) UnityEditor.Android.AndroidExternalToolsSettings.jdkRootPath = jdk;
            if (Directory.Exists(sdk)) UnityEditor.Android.AndroidExternalToolsSettings.sdkRootPath = sdk;
            if (Directory.Exists(ndk)) UnityEditor.Android.AndroidExternalToolsSettings.ndkRootPath = ndk;
            Debug.Log("[Prismbloom] Android tools: jdk=" + jdk + " sdk=" + sdk + " ndk=" + ndk);
        }
    }
}
