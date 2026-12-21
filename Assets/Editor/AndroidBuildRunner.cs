using UnityEditor;
using UnityEngine;
public static class AndroidBuildRunner
{
    public static void Build()
    {
        var scenes = new System.Collections.Generic.List<string>();
        foreach (var s in EditorBuildSettings.scenes) if (s.enabled) scenes.Add(s.path);
        var report = BuildPipeline.BuildPlayer(scenes.ToArray(), "/tmp/yunalegend-jardim3.apk", BuildTarget.Android, BuildOptions.None);
        Debug.Log($"[build] result={report.summary.result} size={report.summary.totalSize}");
        EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }
}
