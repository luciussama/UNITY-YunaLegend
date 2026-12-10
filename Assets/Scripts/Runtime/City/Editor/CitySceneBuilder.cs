using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using YunaLegend.City.Runtime;

namespace YunaLegend.City.Editor
{
    /// <summary>
    /// Permanent Editor utility to construct and open Assets/Scenes/City_Gameplay.unity.
    /// </summary>
    public static class CitySceneBuilder
    {
        public const string ScenePath = "Assets/Scenes/City_Gameplay.unity";

        [MenuItem("YunaLegend/Fase 8 - Cidade Noturna/Construir Cena", false, 30)]
        public static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.08f, 0.16f, 1f);
            cam.fieldOfView = 38f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 140f;

            var stageGo = new GameObject("CityStageBootstrap");
            stageGo.AddComponent<CityStageBootstrap>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterInBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("CITY_SCENE_BUILT_OK: " + ScenePath);
        }

        private static void RegisterInBuildSettings()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (!scenes.Exists(s => s.path == ScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }
    }
}
