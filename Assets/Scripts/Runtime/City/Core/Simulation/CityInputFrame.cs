namespace YunaLegend.City.Core
{
    public readonly struct CityInputFrame
    {
        public float MoveX { get; }
        public float MoveZ { get; }
        public bool TriggerEarmuffs { get; }
        public bool AdvanceDialogue { get; }
        public bool OpenDoor { get; }

        public CityInputFrame(
            float moveX,
            float moveZ,
            bool triggerEarmuffs,
            bool advanceDialogue,
            bool openDoor = false)
        {
            MoveX = moveX;
            MoveZ = moveZ;
            TriggerEarmuffs = triggerEarmuffs;
            AdvanceDialogue = advanceDialogue;
            OpenDoor = openDoor;
        }
    }
}
