using System;

namespace YunaLegend.Shared.Core
{
    /// <summary>
    /// Canonical stage-to-stage progression order. Every non-final stage transitions directly
    /// into the next stage upon completion, without intermediate "next stage" menus.
    /// </summary>
    public static class StageProgressionMap
    {
        public static readonly string[] OrderedStages =
        {
            "Fase-Jogavel-Completa",
            "ToyRoom_Gameplay",
            "Arena_Gameplay",
            "BearChase_Gameplay",
            "Picnic_Gameplay",
            "DreamWorld_Gameplay",
            "Brinquedao_Gameplay",
            "City_Gameplay",
            "Theatre_Gameplay"
        };

        public static bool TryGetNextScene(string currentSceneName, out string nextSceneName)
        {
            if (!string.IsNullOrEmpty(currentSceneName))
            {
                for (int i = 0; i < OrderedStages.Length - 1; i++)
                {
                    if (string.Equals(OrderedStages[i], currentSceneName, StringComparison.OrdinalIgnoreCase))
                    {
                        nextSceneName = OrderedStages[i + 1];
                        return true;
                    }
                }
            }

            nextSceneName = null;
            return false;
        }
    }
}
