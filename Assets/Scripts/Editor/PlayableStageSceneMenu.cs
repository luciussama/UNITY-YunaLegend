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

        [MenuItem(PlaygroundOpen, false, 20)]
        private static void OpenPlayground() => TryOpenPlayground();

        [MenuItem(PlaygroundPlay, false, 10)]
        private static void PlayPlayground()
        {
            if (TryOpenPlayground())
            {
                EditorApplication.isPlaying = true;
            }
        }

        [MenuItem(PlaygroundOpen, true)]
        [MenuItem(PlaygroundPlay, true)]
        private static bool CanOpenStage() => !EditorApplication.isPlayingOrWillChangePlaymode;

        private static bool TryOpenPlayground()
        {
            if (!CanOpenStage() || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return false;
            }

            EditorSceneManager.OpenScene(PlaygroundScene, OpenSceneMode.Single);
            EditorSceneManager.playModeStartScene = null;
            return true;
        }
    }
}
