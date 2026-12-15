namespace YunaLegend.Dialogue.Core
{
    /// <summary>A continuation consumed on key-down cannot become held gameplay input after a context change.</summary>
    public sealed class NarrativeHeldInputGate
    {
        private bool waitingForRelease;

        public void Consumed(bool physicalControlHeld)
        {
            waitingForRelease |= physicalControlHeld;
        }

        public bool BlocksGameplay(bool physicalControlHeld)
        {
            if (!physicalControlHeld)
            {
                waitingForRelease = false;
            }
            return waitingForRelease;
        }
    }
}
