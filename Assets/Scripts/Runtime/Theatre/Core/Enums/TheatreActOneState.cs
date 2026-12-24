namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Estados do Ato I de "A Grande Peça": a Yuna entra de fininho sem
    /// música (Entering), a maestrina levanta a batuta e a música começa
    /// (MusicStarts), ela atravessa as plataformas simples (Traversal) e o
    /// ato fecha (ActComplete).
    /// </summary>
    public enum TheatreActOneState
    {
        Entering,
        MusicStarts,
        Traversal,
        ActComplete,
        Approach,
        Dialogue,
        Falling,
        Disturbance
    }
}
