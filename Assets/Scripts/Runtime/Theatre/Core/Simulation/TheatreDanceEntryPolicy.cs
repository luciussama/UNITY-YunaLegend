using System;

namespace YunaLegend.Theatre.Core
{
    /// <summary>The shortcut is a menu scene, like FlowerHouse; it has no persistent entry flags.</summary>
    public static class TheatreDanceEntryPolicy
    {
        public const string NormalScene = "Theatre_Gameplay";
        public const string ShortcutScene = "TheatreDance_Gameplay";
        public const string ShortcutLabel = "↳ A Peça — Dança";
        public const float NormalInitialWarmth = 0.45f;

        public static bool IsShortcut(string scene)
        {
            return string.Equals(scene, ShortcutScene, StringComparison.Ordinal);
        }

        public static bool IsTheatre(string scene)
        {
            return IsShortcut(scene) || string.Equals(scene, NormalScene, StringComparison.Ordinal);
        }

        public static float InitialWarmth(string scene)
        {
            return IsShortcut(scene) ? 0f : NormalInitialWarmth;
        }
    }
}
