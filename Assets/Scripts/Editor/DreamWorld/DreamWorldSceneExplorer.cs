using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using YunaLegend.DreamWorld.Core;
using YunaLegend.DreamWorld.Runtime;

namespace YunaLegend.Editor.DreamWorld
{
    public sealed class DreamWorldSceneExplorer : EditorWindow
    {
        private const string MenuPath = "YunaLegend/Fase 5 - DreamWorld/Abrir Cena e Explorar #&j";
        private static readonly Quaternion SideView = Quaternion.identity;
        private static readonly DreamWorldLayoutSpec Layout = DreamWorldLayout.Build();

        private Vector2 scroll;

        [MenuItem(MenuPath, false, 15)]
        private static void OpenExplorer()
        {
            if (!IsDreamWorldLoaded())
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode ||
                    !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    return;
                }

                EditorSceneManager.OpenScene(DreamWorldSceneBuilder.ScenePath, OpenSceneMode.Single);
            }

            Frame(Layout.Sections[0].StartX, 7f);
            var window = GetWindow<DreamWorldSceneExplorer>("Explorar DreamWorld");
            window.minSize = new Vector2(270f, 290f);
            window.Show();
        }

        [MenuItem(MenuPath, true)]
        private static bool CanOpenExplorer()
        {
            return !EditorApplication.isPlayingOrWillChangePlaymode || IsDreamWorldLoaded();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Enquadrar na Scene", EditorStyles.boldLabel);
            if (!IsDreamWorldLoaded())
            {
                if (GUILayout.Button("Abrir DreamWorld"))
                {
                    OpenExplorer();
                }

                return;
            }

            scroll = EditorGUILayout.BeginScrollView(scroll);
            var firstPlatform = Layout.Platforms[0];
            var lastPlatform = Layout.Platforms[Layout.Platforms.Count - 1];
            if (GUILayout.Button("Visão geral"))
            {
                float center = (firstPlatform.Left + lastPlatform.Right) * 0.5f;
                float radius = DreamWorldCoordinates.ToWorldLength(lastPlatform.Right - firstPlatform.Left) * 0.58f;
                Frame(center, radius);
            }

            foreach (DreamWorldSectionSpec section in Layout.Sections)
            {
                if (GUILayout.Button(section.Title))
                {
                    Frame(section.StartX + 120f, 8f);
                }
            }

            if (GUILayout.Button("Pouso final"))
            {
                Frame(lastPlatform.CenterX, 8f);
            }
            EditorGUILayout.EndScrollView();
        }

        private static bool IsDreamWorldLoaded()
        {
            Scene scene = SceneManager.GetSceneByPath(DreamWorldSceneBuilder.ScenePath);
            return scene.IsValid() && scene.isLoaded;
        }

        private static void Frame(float x, float size)
        {
            SceneView view = SceneView.lastActiveSceneView ?? GetWindow<SceneView>();
            view.in2DMode = false;
            view.LookAtDirect(DreamWorldCoordinates.ToWorldPoint(x, 430f), SideView, size);
            view.Focus();
            view.Repaint();
        }
    }
}
