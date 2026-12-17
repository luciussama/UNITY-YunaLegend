using UnityEditor;
using UnityEditor.SceneManagement;

namespace YunaLegend.EditorScripts
{
    internal static class PlayableStageSceneMenu
    {
        private const string PlaygroundMenu = "YunaLegend/Fase 7 - Brinquedão Maluco/";
        private const string PlaygroundOpen = PlaygroundMenu + "Abrir Cena";
        private const string PlaygroundPlay = PlaygroundMenu + "Jogar (Play Direto)";
        private const string PlaygroundScene = "Assets/Scenes/Brinquedao_Gameplay.unity";

        private const string CityMenu = "YunaLegend/Fase 8 - Cidade Noturna/";
        private const string CityOpen = CityMenu + "Abrir Cena";
        private const string CityPlay = CityMenu + "Jogar (Play Direto)";
        private const string CityScene = "Assets/Scenes/City_Gameplay.unity";

        private const string FlowerHouseMenu = CityMenu + "Subfase - A Casa de Flores/";
        private const string FlowerHouseOpen = FlowerHouseMenu + "Abrir Cena";
        private const string FlowerHousePlay = FlowerHouseMenu + "Jogar (Play Direto)";
        private const string FlowerHouseScene = "Assets/Scenes/FlowerHouse_Gameplay.unity";

        [MenuItem(PlaygroundOpen, false, 20)]
        private static void OpenPlayground() => TryOpenScene(PlaygroundScene);

        [MenuItem(PlaygroundPlay, false, 10)]
        private static void PlayPlayground()
        {
            if (TryOpenScene(PlaygroundScene))
            {
                EditorApplication.isPlaying = true;
            }
        }

        [MenuItem(CityOpen, false, 20)]
        private static void OpenCity() => TryOpenScene(CityScene);

        [MenuItem(CityPlay, false, 10)]
        private static void PlayCity()
        {
            if (TryOpenScene(CityScene))
            {
                EditorApplication.isPlaying = true;
            }
        }

        [MenuItem(FlowerHouseOpen, false, 20)]
        private static void OpenFlowerHouse() => TryOpenScene(FlowerHouseScene);

        [MenuItem(FlowerHousePlay, false, 10)]
        private static void PlayFlowerHouse()
        {
            if (TryOpenScene(FlowerHouseScene))
            {
                EditorApplication.isPlaying = true;
            }
        }

        [MenuItem(PlaygroundOpen, true)]
        [MenuItem(PlaygroundPlay, true)]
        [MenuItem(CityOpen, true)]
        [MenuItem(CityPlay, true)]
        [MenuItem(FlowerHouseOpen, true)]
        [MenuItem(FlowerHousePlay, true)]
        private static bool CanOpenStage() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static bool TryOpenScene(string scenePath)
        {
            if (!CanOpenStage() || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return false;
            }

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            EditorSceneManager.playModeStartScene = null;
            return true;
        }
    }
}
