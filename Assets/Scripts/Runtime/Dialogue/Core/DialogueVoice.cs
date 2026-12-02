namespace YunaLegend.Dialogue.Core
{
    /// <summary>
    /// Voz canonica compartilhada para todos os dialogos e narracoes do projeto.
    /// Regra permanente:
    /// - Narrator representa narracao subentendida e NUNCA exibe o rotulo "NARRADOR".
    /// - Todas as fases reutilizam este enum unico; e proibido duplicar enums de voz por fase
    ///   ou usar strings literais soltas para identificar quem fala.
    /// </summary>
    public enum DialogueVoice
    {
        Narrator = 0,
        Menina = 1,
        Yuna = 2,
        Nanda = 3
    }
}
