namespace YunaLegend.Dialogue.Core
{
    /// <summary>One command per physical gesture/frame, including UI Submit and synthesized pointer aliases.</summary>
    public sealed class NarrativePulseGate
    {
        private int acceptedFrame = int.MinValue;
        private double acceptedTime = double.NegativeInfinity;

        public static bool IsUiGestureAllowed(bool hasRecentPointerRelease, bool pointerWasTap, bool freshSubmitPulse)
        {
            return !hasRecentPointerRelease || pointerWasTap || freshSubmitPulse;
        }

        public bool WasConsumed(int frame)
        {
            return acceptedFrame == frame;
        }

        public bool TryConsume(int frame, double time, bool requested)
        {
            if (!requested || acceptedFrame == frame
                || time - acceptedTime < DialogueCommandContract.MinimumPulseIntervalSeconds)
            {
                return false;
            }
            acceptedFrame = frame;
            acceptedTime = time;
            return true;
        }
    }
}
