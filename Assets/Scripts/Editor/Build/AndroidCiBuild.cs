using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace YunaLegend.EditorScripts
{
    /// <summary>
    /// Build Android (APK) para teste em aparelho: IL2CPP + ARM64, assinatura
    /// debug padrao (instalavel via sideload, sem keystore customizado),
    /// minSdk 25, target SDK automatico e cenas do EditorBuildSettings com a
    /// tela de entrada primeiro. Segue o padrao do WebCiBuild: saida por
    /// variavel de ambiente e settings temporarios restaurados ao final.
    /// </summary>
    public static class AndroidCiBuild
    {
        private const string TitleScene = "Assets/Scenes/TitleScreen.unity";

        [MenuItem("YunaLegend/Build/Android - APK de teste", false, 101)]
        public static void BuildFromMenu()
        {
            try
            {
                Build();
                EditorUtility.DisplayDialog(
                    "Build Android concluida",
                    $"APK gerado em:\n{ResolveOutputPath()}",
                    "OK");
            }
            catch (Exception ex)
            {
                EditorUtility.DisplayDialog(
                    "Falha na Build Android",
                    ex.Message,
                    "OK");
                throw;
            }
        }

        public static void Build()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
                throw new InvalidOperationException("Instale Android Build Support pelo Unity Hub.");

            string output = ResolveOutputPath();
            string outputDir = Path.GetDirectoryName(output);
            if (!string.IsNullOrEmpty(outputDir))
            {
                Directory.CreateDirectory(outputDir);
            }

            var previousBackend = PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android);
            var previousArchitectures = PlayerSettings.Android.targetArchitectures;
            bool previousAppBundle = EditorUserBuildSettings.buildAppBundle;
            bool previousUseCustomKeystore = PlayerSettings.Android.useCustomKeystore;
            var previousMinSdk = PlayerSettings.Android.minSdkVersion;
            var previousTargetSdk = PlayerSettings.Android.targetSdkVersion;
            int previousVersionCode = PlayerSettings.Android.bundleVersionCode;

            try
            {
                // IL2CPP + ARM64: exigencia dos aparelhos 64-bit atuais.
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                // APK instalavel direto (sem AAB) e assinatura debug padrao.
                EditorUserBuildSettings.buildAppBundle = false;
                PlayerSettings.Android.useCustomKeystore = false;
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
                PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
                int versionCode = ReadInt("YUNA_ANDROID_VERSION_CODE", 0);
                if (versionCode > 0)
                {
                    PlayerSettings.Android.bundleVersionCode = versionCode;
                }

                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = ResolveBuildScenes(),
                    locationPathName = output,
                    target = BuildTarget.Android,
                    options = BuildOptions.None
                });

                if (report.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException(
                        $"Build Android falhou: {report.summary.result}, {report.summary.totalErrors} erros.");

                Debug.Log($"YUNA_ANDROID_OK: {Path.GetFullPath(output)} ({report.summary.totalSize} bytes)");
            }
            finally
            {
                PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, previousBackend);
                PlayerSettings.Android.targetArchitectures = previousArchitectures;
                EditorUserBuildSettings.buildAppBundle = previousAppBundle;
                PlayerSettings.Android.useCustomKeystore = previousUseCustomKeystore;
                PlayerSettings.Android.minSdkVersion = previousMinSdk;
                PlayerSettings.Android.targetSdkVersion = previousTargetSdk;
                PlayerSettings.Android.bundleVersionCode = previousVersionCode;
            }
        }

        internal static string[] ResolveBuildScenes()
        {
            var scenes = new List<string>();
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (!scene.enabled || string.IsNullOrWhiteSpace(scene.path) || !File.Exists(scene.path))
                {
                    continue;
                }

                if (string.Equals(scene.path, TitleScene, StringComparison.OrdinalIgnoreCase))
                {
                    scenes.Insert(0, scene.path);
                }
                else
                {
                    scenes.Add(scene.path);
                }
            }

            if (scenes.Count == 0)
                throw new InvalidOperationException("Nenhuma cena habilitada no EditorBuildSettings.");

            return scenes.ToArray();
        }

        private static string ResolveOutputPath()
        {
            string output = Environment.GetEnvironmentVariable("YUNA_ANDROID_OUTPUT");
            if (!string.IsNullOrWhiteSpace(output))
            {
                return output;
            }

            string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Directory.GetCurrentDirectory();
            return Path.Combine(projectRoot, "Builds", "Android", "YunaLegend.apk");
        }

        private static int ReadInt(string name, int fallback)
        {
            string raw = Environment.GetEnvironmentVariable(name);
            return int.TryParse(raw, out int value) && value > 0 ? value : fallback;
        }
    }
}
