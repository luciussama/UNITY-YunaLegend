using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace YunaLegend.EditorScripts
{
    /// <summary>Reproducible playtest builds without rebuilding scenes or changing the phase selector.</summary>
    public static class CinematicVideoPilotBuild
    {
        public static void Web()
        {
            var compression = PlayerSettings.WebGL.compressionFormat;
            bool background = PlayerSettings.runInBackground;
            try
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
                PlayerSettings.runInBackground = true;
                Build(BuildTarget.WebGL, "Build/OpeningVideoPilot/WebGL", new[]
                {
                    "Assets/Scenes/TitleScreen.unity",
                    "Assets/Art/Illustrated25D/Environment/Stage2Runtime/Fase-Jogavel-Completa.unity"
                });
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = compression;
                PlayerSettings.runInBackground = background;
            }
        }

        public static void Mac()
        {
            Build(BuildTarget.StandaloneOSX, "Build/OpeningVideoPilot/macOS/YunaLegend.app", EnabledScenes());
        }

        public static void Android()
        {
            AndroidCiBuild.Build();
        }

        private static string[] EnabledScenes()
        {
            return EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        }

        private static void Build(BuildTarget target, string output, string[] scenes)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = output,
                target = target,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"Pilot {target}: {report.summary.result}, errors={report.summary.totalErrors}");
            }
            Debug.Log($"OPENING_VIDEO_BUILD_OK target={target} output={Path.GetFullPath(output)} bytes={report.summary.totalSize}");
        }
    }
}
