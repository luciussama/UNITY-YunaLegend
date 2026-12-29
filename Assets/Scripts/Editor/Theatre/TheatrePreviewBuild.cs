using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace YunaLegend.EditorScripts
{
    /// <summary>Local opt-in QA export of the theatre; production startup policy stays in TitleScreen.</summary>
    public static class TheatrePreviewBuild
    {
        public static void Android()
        {
            TheatreSceneBuilder.Build();
            AndroidCiBuild.Build();
        }

        public static void Web()
        {
            // Preserve an approved scene when only runtime systems are being evaluated.
            if (Environment.GetEnvironmentVariable("YUNA_THEATRE_QA_SKIP_SCENE_REBUILD") != "1")
            {
                TheatreSceneBuilder.Build();
            }
            var compression = PlayerSettings.WebGL.compressionFormat;
            bool background = PlayerSettings.runInBackground;
            try
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
                PlayerSettings.runInBackground = true;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = Environment.GetEnvironmentVariable("YUNA_THEATRE_QA_ALL_SCENES") == "1"
                        ? AndroidCiBuild.ResolveBuildScenes() : new[]
                    {
                        "Assets/Scenes/TitleScreen.unity",
                        "Assets/Art/Illustrated25D/Environment/Stage2Runtime/Fase-Jogavel-Completa.unity",
                        TheatreSceneBuilder.ScenePath,
                        TheatreDanceShortcutBuilder.ShortcutScenePath
                    },
                    locationPathName = "Build/TheatreWebPreview",
                    target = BuildTarget.WebGL,
                    options = BuildOptions.Development
                });
                if (report.summary.result != BuildResult.Succeeded)
                {
                    throw new InvalidOperationException("Theatre QA Web export failed: " + report.summary.result);
                }
                string path = "Build/TheatreWebPreview/index.html";
                string html = File.ReadAllText(path);
                html = html.Replace("</head>", "<style>html,body{margin:0;width:100%;height:100%;overflow:hidden}#unity-container{position:absolute!important;inset:0!important;transform:none!important}#unity-canvas{width:100vw!important;height:100vh!important}#unity-footer{display:none}</style><script>const oldGetContext=HTMLCanvasElement.prototype.getContext;HTMLCanvasElement.prototype.getContext=function(t,a){if(t==='webgl2'||t==='webgl'){a=Object.assign({},a,{preserveDrawingBuffer:true});}return oldGetContext.call(this,t,a);};</script></head>");
                File.WriteAllText(path, html);
                Debug.Log("THEATRE_WEB_OK " + report.summary.totalSize);
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = compression;
                PlayerSettings.runInBackground = background;
            }
        }
    }
}
