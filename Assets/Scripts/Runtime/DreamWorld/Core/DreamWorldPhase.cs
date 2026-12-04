namespace YunaLegend.DreamWorld.Core
{
    public enum DreamWorldPhase
    {
        Opening,
        Grounded,
        Airborne,
        Climbing,
        GlideApproach,
        GlideGust,
        Gliding,
        GlideFalling,
        GlideLanding,
        NightmareIntro,
        NightmareReveal,
        MudEnter,
        MudSubmerged,
        MudExit,
        CockroachAttack,
        NightmareFinalCapture,
        NightmareWake,
        GameOver,
        Finished
    }

    public enum DreamWorldSupportKind
    {
        None,
        Platform,
        Beetle,
        Bee
    }

    /// <summary>Entrada abstrata por quadro (teclado, toque ou piloto QA).</summary>
    public readonly struct DreamWorldInput
    {
        public DreamWorldInput(float move, float vertical, bool jumpPressed)
        {
            Move = move;
            Vertical = vertical;
            JumpPressed = jumpPressed;
        }

        /// <summary>-1 esquerda .. +1 direita.</summary>
        public float Move { get; }

        /// <summary>+1 cima (W/seta) .. -1 baixo.</summary>
        public float Vertical { get; }

        /// <summary>Pulo/avancar pressionado neste quadro.</summary>
        public bool JumpPressed { get; }

        public static DreamWorldInput None => new DreamWorldInput(0f, 0f, false);
    }
}
