using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YunaLegend.Shared.Runtime
{
    /// <summary>
    /// Selects the URP quality profile (pipeline asset) that matches the
    /// active phase scene. Each phase has different visual assets and
    /// performance requirements, so phases must not share a single pipeline
    /// configuration: an optimization tuned for the City (many components,
    /// many runtime lights) must never degrade the ToyRoom, and vice versa.
    /// The profiles are quality levels named ToyRoom, City and Default in
    /// ProjectSettings/QualitySettings.asset, each pointing at its own
    /// UniversalRenderPipelineAsset under Assets/Settings.
    /// </summary>
    public static class PhasePipelineSwitcher
    {
        public const string ToyRoomQualityName = "ToyRoom";
        public const string CityQualityName = "City";
        public const string DefaultQualityName = "Default";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplyForInitialScene()
        {
            ApplyForScene(SceneManager.GetActiveScene().name);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single)
            {
                ApplyForScene(scene.name);
            }
        }

        public static string GetQualityLevelNameForScene(string sceneName)
        {
            switch (sceneName)
            {
                case "ToyRoom_Gameplay":
                case "TitleScreen":
                    return ToyRoomQualityName;
                case "City_Gameplay":
                    return CityQualityName;
                default:
                    return DefaultQualityName;
            }
        }

        public static void ApplyForScene(string sceneName)
        {
            string levelName = GetQualityLevelNameForScene(sceneName);
            int index = Array.IndexOf(QualitySettings.names, levelName);
            if (index < 0 || QualitySettings.GetQualityLevel() == index)
            {
                return;
            }

            QualitySettings.SetQualityLevel(index, true);
        }
    }
}
