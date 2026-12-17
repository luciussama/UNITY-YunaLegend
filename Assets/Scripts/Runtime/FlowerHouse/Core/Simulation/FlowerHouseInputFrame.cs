namespace YunaLegend.FlowerHouse.Core
{
    /// <summary>
    /// Player input frame controlling Nanda (the playable blue fairy) in 360-degree 2.5D flight.
    /// </summary>
    public readonly struct FlowerHouseInputFrame
    {
        public float MoveX { get; }
        public float MoveZ { get; }
        public float AltitudeInput { get; }
        public bool CallPressed { get; }

        public FlowerHouseInputFrame(
            float moveX,
            float moveZ,
            float altitudeInput = 0f,
            bool callPressed = false)
        {
            MoveX = moveX;
            MoveZ = moveZ;
            AltitudeInput = altitudeInput;
            CallPressed = callPressed;
        }
    }
}
