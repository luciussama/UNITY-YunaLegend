using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace YunaLegend.EditorScripts
{
    /// <summary>Local Apple Silicon player, sharing the Android scene list and restoring build settings.</summary>
    public static class MacCiBuild
    {
        [MenuItem("YunaLegend/Build/macOS - Apple Silicon de teste", false, 102)]
        public static void Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX))
            {
                throw new InvalidOperationException("Instale Mac Build Support para esta versao da Unity.");
            }

            string output = Environment.GetEnvironmentVariable("YUNA_MAC_OUTPUT");
            if (string.IsNullOrWhiteSpace(output))
            {
                output = Path.Combine(Directory.GetParent(Application.dataPath).FullName,
                    "Builds", "Mac", "YunaLegend.app");
            }
            output = Path.GetFullPath(output);
            Directory.CreateDirectory(Path.GetDirectoryName(output));

            string previousArchitecture = EditorUserBuildSettings.GetPlatformSettings("OSXUniversal", "Architecture");
            string previousBuildNumber = PlayerSettings.macOS.buildNumber;
            string buildNumber = Environment.GetEnvironmentVariable("YUNA_MAC_BUILD_NUMBER");
            var previousBackend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
            try
            {
                if (!string.IsNullOrWhiteSpace(buildNumber))
                {
                    PlayerSettings.macOS.buildNumber = buildNumber;
                }
                EditorUserBuildSettings.SetPlatformSettings("OSXUniversal", "Architecture", "ARM64");
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
                string[] scenes = AndroidCiBuild.ResolveBuildScenes();
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = output,
                    target = BuildTarget.StandaloneOSX,
                    subtarget = (int)StandaloneBuildSubtarget.Player,
                    options = BuildOptions.None
                });
                if (report.summary.result != BuildResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Build macOS falhou: {report.summary.result}, {report.summary.totalErrors} erros.");
                }
                File.WriteAllLines(Path.Combine(Path.GetDirectoryName(output), "scenes.txt"), scenes);
                Debug.Log($"YUNA_MAC_OK: {output} bytes={report.summary.totalSize} " +
                    $"build_seconds={report.summary.totalTime.TotalSeconds:F3} scenes={scenes.Length} architecture=ARM64");
            }
            finally
            {
                PlayerSettings.macOS.buildNumber = previousBuildNumber;
                EditorUserBuildSettings.SetPlatformSettings("OSXUniversal", "Architecture", previousArchitecture);
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, previousBackend);
            }
        }
    }
}
