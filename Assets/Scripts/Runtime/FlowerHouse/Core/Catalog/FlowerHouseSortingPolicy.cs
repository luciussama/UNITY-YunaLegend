using System;

namespace YunaLegend.FlowerHouse.Core
{
    /// <summary>
    /// Política de ordem de desenho dos PERSONAGENS da FlowerHouse.
    ///
    /// Decisão de Sérgio (2026-12-21, pós-auditoria do guardrail):
    /// tratando o desenho como camadas, Yuna e Nanda ficam SEMPRE na
    /// camada superior — acima dos painéis, das passarelas, do arco e
    /// de qualquer objeto da fase, em qualquer Z. É a correção da
    /// hipótese H1 da auditoria: com a fórmula antiga
    /// ((42 − Z) × 20 + offset), a ordem da Yuna cruzava a do painel
    /// do jardim (−199) em Z = 52,45 e o corpo dela desenhava ATRÁS
    /// do painel plano em todo o jardim norte, enquanto a sombra
    /// (−70, fixa) e a fada (offset +420) seguiam visíveis — o
    /// "ela se esconde" dos playtests.
    ///
    /// A fórmula por Z continua valendo onde ela já coloca o
    /// personagem acima de tudo (sul da fase); o piso da camada
    /// superior só levanta a ordem no norte. As SOMBRAS de chão dos
    /// personagens NÃO entram nesta política: continuam baixas e
    /// fixas (−70 a Yuna, −50 a fada), coladas no piso.
    ///
    /// Referências da fase que a camada superior precisa vencer:
    /// painéis −200/−199, passarelas −198, folhas da porta −198,
    /// brilho do portal −197, sombras-cartoon dos obstáculos −120,
    /// auras dos POIs −68..−55, arco de transição 254 (a maior ordem
    /// de cenário da fase). Personagens ficam em 300+; partículas
    /// ambientes (pólen 600, pétalas 650) e o HUD de tela continuam
    /// acima, como hoje.
    /// </summary>
    public static class FlowerHouseSortingPolicy
    {
        /// <summary>Piso da ordem do corpo da Yuna (camada superior).</summary>
        public const int GirlTopLayerMinOrder = 300;

        /// <summary>
        /// Piso da ordem do corpo da Nanda para o offset base (420).
        /// Os demais offsets da fada (anel 422, rastro 410) recebem o
        /// piso deslocado pela mesma diferença, preservando a ordem
        /// relativa entre as peças dela — e ela sempre acima da Yuna,
        /// como na fórmula antiga em qualquer Z.
        /// </summary>
        public const int FairyTopLayerMinOrder = 340;
        public const int FairyBaseLayerOffset = 420;
        public const int GirlLayerOffset = 10;

        /// <summary>Fórmula histórica por Z, sem o piso da camada.</summary>
        public static int RawOrderForZ(float worldZ, int layerOffset)
        {
            return (int)Math.Round((42.0 - worldZ) * 20.0) + layerOffset;
        }

        /// <summary>Ordem do corpo da Yuna: fórmula por Z com piso 300.</summary>
        public static int GirlOrderForZ(float worldZ)
        {
            return Math.Max(RawOrderForZ(worldZ, GirlLayerOffset), GirlTopLayerMinOrder);
        }

        /// <summary>
        /// Ordem das peças da Nanda (corpo 420, anel 422, rastro 410):
        /// fórmula por Z com piso 340 deslocado pela diferença do
        /// offset em relação ao offset base.
        /// </summary>
        public static int FairyOrderForZ(float worldZ, int layerOffset)
        {
            int floor = FairyTopLayerMinOrder + (layerOffset - FairyBaseLayerOffset);
            return Math.Max(RawOrderForZ(worldZ, layerOffset), floor);
        }
    }
}
