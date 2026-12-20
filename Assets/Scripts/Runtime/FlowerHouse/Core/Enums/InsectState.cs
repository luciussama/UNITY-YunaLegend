namespace YunaLegend.FlowerHouse.Core
{
    /// <summary>
    /// Estados do insetinho morador de uma flor (Rodada B): dormindo na
    /// flor, perseguindo a Yuna em cena cômica, ou voltando para casa.
    /// No máximo uma perseguição ativa por vez em toda a fase.
    /// </summary>
    public enum InsectState
    {
        Idle = 0,
        Chasing = 1,
        Returning = 2
    }
}
