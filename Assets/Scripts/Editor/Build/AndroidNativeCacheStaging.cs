#if UNITY_ANDROID
using System;
using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace YunaLegend.EditorScripts
{
    /// <summary>Opt-in isolation for generated native caches; never rewrites the user's .utmp tree.</summary>
    public sealed class AndroidNativeCacheStaging : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => int.MaxValue;

        public static void VerifyIsolation()
        {
            string root = Path.Combine(Path.GetTempPath(), "yuna-native-staging-" + Guid.NewGuid().ToString("N"));
            string library = Path.Combine(root, "unityLibrary");
            string oldSetting = Environment.GetEnvironmentVariable("YUNA_ANDROID_NATIVE_CACHE");
            try
            {
                Directory.CreateDirectory(library);
                File.WriteAllText(Path.Combine(root, "build.gradle"), "// root Gradle project");
                string file = Path.Combine(library, "build.gradle");
                string template = "buildStagingDirectory \"${unityProjectPath}/.utmp\"";
                string cache = Path.Combine(root, "isolated-cache");
                Environment.SetEnvironmentVariable("YUNA_ANDROID_NATIVE_CACHE", cache);
                var callback = new AndroidNativeCacheStaging();
                foreach (string callbackPath in new[] { library, root })
                {
                    File.WriteAllText(file, template);
                    callback.OnPostGenerateGradleAndroidProject(callbackPath);
                    string result = File.ReadAllText(file);
                    if (result.Contains(".utmp") || !result.Contains(cache.Replace('\\', '/')))
                    {
                        throw new InvalidOperationException("Native cache isolation failed.");
                    }
                }
                Debug.Log("YUNA_ANDROID_STAGING_VERIFIED cases=2 user_cache_untouched=true");
            }
            finally
            {
                Environment.SetEnvironmentVariable("YUNA_ANDROID_NATIVE_CACHE", oldSetting);
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }
            }
        }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string staging = Environment.GetEnvironmentVariable("YUNA_ANDROID_NATIVE_CACHE");
            if (string.IsNullOrWhiteSpace(staging))
            {
                return;
            }
            staging = Path.GetFullPath(staging).Replace('\\', '/');
            if (staging.Contains("\"") || staging.Contains("$") || staging.Contains("\n"))
            {
                throw new InvalidOperationException("Invalid native staging path.");
            }
            string gradlePath = Path.Combine(path, "build.gradle");
            if (!File.Exists(gradlePath) || !File.ReadAllText(gradlePath).Contains("buildStagingDirectory"))
            {
                gradlePath = Path.Combine(path, "unityLibrary", "build.gradle");
            }
            string gradle = File.ReadAllText(gradlePath);
            const string previous = "buildStagingDirectory \"${unityProjectPath}/.utmp\"";
            string replacement = "buildStagingDirectory \"" + staging + "\"";
            if (!gradle.Contains(previous) && !gradle.Contains(replacement))
            {
                throw new InvalidOperationException("Native staging directive not found; refusing to reuse .utmp.");
            }
            File.WriteAllText(gradlePath, gradle.Replace(previous, replacement));
            Debug.Log("YUNA_ANDROID_NATIVE_CACHE " + staging);
        }
    }
}
#endif
