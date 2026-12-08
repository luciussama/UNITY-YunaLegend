using UnityEditor;
using UnityEngine;
using YunaLegend.Brinquedao.Runtime;

namespace YunaLegend.Brinquedao.Review
{
    public static class PlaygroundEditorMenu
    {
        private const string EditorAutoPlayMenu = "Yuna/Brinquedão/AutoPlay no Editor";

        [MenuItem(EditorAutoPlayMenu)]
        private static void ToggleEditorAutoPlay()
        {
            bool next = !EditorPrefs.GetBool(PlaygroundStage.EditorAutoPlayPref, false);
            EditorPrefs.SetBool(PlaygroundStage.EditorAutoPlayPref, next);
            Menu.SetChecked(EditorAutoPlayMenu, next);
            Debug.Log("[Brinquedão] AutoPlay no Editor: " + (next ? "ATIVADO" : "DESATIVADO"));
        }

        [MenuItem(EditorAutoPlayMenu, true)]
        private static bool ValidateEditorAutoPlay()
        {
            Menu.SetChecked(EditorAutoPlayMenu, EditorPrefs.GetBool(PlaygroundStage.EditorAutoPlayPref, false));
            return true;
        }
    }
}
