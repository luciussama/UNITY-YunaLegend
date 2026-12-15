namespace YunaLegend.Dialogue.Core
{
    /// <summary>Coordinates are normalized by the shortest viewport dimension. A drag or HUD press never becomes dialogue advance.</summary>
    public sealed class NarrativePointerGesture
    {
        private bool pressed;
        private bool allowed;
        private bool moved;
        public bool LastReleaseWasTap { get; private set; }
        private float startX;
        private float startY;

        public void Begin(float x, float y, bool blocked)
        {
            pressed = true;
            allowed = !blocked;
            moved = false;
            startX = x;
            startY = y;
        }

        public void Move(float x, float y)
        {
            float dx = x - startX;
            float dy = y - startY;
            float limit = DialogueCommandContract.MaximumPointerTravelFraction;
            if (dx * dx + dy * dy > limit * limit)
            {
                allowed = false;
                moved = true;
            }
        }

        public void Cancel()
        {
            allowed = false;
            moved = true;
        }

        public bool End(float x, float y)
        {
            Move(x, y);
            LastReleaseWasTap = pressed && !moved;
            bool result = LastReleaseWasTap && allowed;
            pressed = false;
            allowed = false;
            return result;
        }
    }
}
