namespace YunaLegend.DreamWorld.Core
{
    /// <summary>Gameplay and narrative commands are independent pulses.</summary>
    public readonly struct DreamWorldInput
    {
        public DreamWorldInput(float move, float vertical, bool jumpPressed)
            : this(move, vertical, jumpPressed, false, false)
        {
        }

        public DreamWorldInput(float move, float vertical, bool jumpPressed, bool advancePressed, bool confirmPressed = false, bool touchPrecision = false)
        {
            Move = move;
            Vertical = vertical;
            JumpPressed = jumpPressed;
            AdvancePressed = advancePressed;
            ConfirmPressed = confirmPressed;
            TouchPrecision = touchPrecision;
        }

        public float Move { get; }
        public float Vertical { get; }
        public bool JumpPressed { get; }
        public bool AdvancePressed { get; }
        public bool ConfirmPressed { get; }
        /// <summary>True apenas quando o comando vem do direcional touch (APK/WebGL mobile).</summary>
        public bool TouchPrecision { get; }

        public static DreamWorldInput None => new DreamWorldInput(0f, 0f, false);
    }
}
