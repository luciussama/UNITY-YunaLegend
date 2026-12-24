namespace YunaLegend.Theatre.Core
{
    /// <summary>
    /// Fases do ciclo de 8 batidas do facho frontal do palco no Ato I:
    /// 1 batida de aviso (Warning), 2 batidas varrendo da esquerda para a
    /// direita (Sweeping) e 5 batidas apagado (Off).
    /// </summary>
    public enum TheatreSweepPhase
    {
        Off = 0,
        Warning = 1,
        Sweeping = 2
    }
}
