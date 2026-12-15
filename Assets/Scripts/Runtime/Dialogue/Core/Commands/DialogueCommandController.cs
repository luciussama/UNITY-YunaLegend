namespace YunaLegend.Dialogue.Core
{
    /// <summary>Authoritative decision for every dialogue. Phase adapters only supply content, age and mandatory-action availability.</summary>
    public static class DialogueCommandController
    {
        public static bool ShouldAdvance(string text, float elapsedSeconds, bool advanceRequested, bool canAdvance = true)
        {
            if (!canAdvance || string.IsNullOrWhiteSpace(text)
                || elapsedSeconds < DialogueCommandContract.MinimumAdvanceSeconds)
            {
                return false;
            }
            return advanceRequested || elapsedSeconds >= DialogueCommandContract.ReadingSeconds(text);
        }
    }
}
