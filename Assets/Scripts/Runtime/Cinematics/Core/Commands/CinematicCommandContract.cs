namespace YunaLegend.Cinematics.Core
{
    /// <summary>Dialogue reading is shared; authored silent actions and mandatory performances keep their own completion gates.</summary>
    public static class CinematicCommandContract
    {
        public const float BoundaryEpsilon = 0.001f;

        public static bool CanSkip(bool active, bool requested, bool mandatoryBlocked = false)
        {
            return active && requested && !mandatoryBlocked;
        }
    }
}
