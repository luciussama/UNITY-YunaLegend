namespace YunaLegend.ToyRoom.Core
{
    /// <summary>
    /// Presets puros de balanceamento da Sala de Brinquedos (auditoria de
    /// dificuldade de 2026-12-20, item 10). Normal: a investigacao dispara no
    /// 3o retorno (antes 4). Easy (toggle global YunaLegend.EasyMode):
    /// investigacao no 2o retorno e raios de coleta/entrega 30% maiores.
    /// Sem fail state nos dois modos: a dificuldade e duracao/busca.
    /// </summary>
    public static class ToyRoomBalanceTuning
    {
        public const int NormalStrangeDialogueReturnCount = 2;
        public const int NormalInvestigationReturnCount = 3;

        // No Easy o dialogo estranho antecipa para o 1o retorno, para nao
        // colidir com a investigacao (2o retorno) no mesmo armazenamento.
        public const int EasyStrangeDialogueReturnCount = 1;
        public const int EasyInvestigationReturnCount = 2;

        public const float NormalPickupRadius = 1.35f;
        public const float NormalDeliveryRadius = 2.1f;
        public const float NormalSwordPickupRadius = 1.45f;
        public const float EasyRadiusMultiplier = 1.30f;

        public static int StrangeDialogueReturnCount(bool easyMode)
        {
            return easyMode ? EasyStrangeDialogueReturnCount : NormalStrangeDialogueReturnCount;
        }

        public static int InvestigationReturnCount(bool easyMode)
        {
            return easyMode ? EasyInvestigationReturnCount : NormalInvestigationReturnCount;
        }

        public static float PickupRadius(bool easyMode)
        {
            return easyMode ? NormalPickupRadius * EasyRadiusMultiplier : NormalPickupRadius;
        }

        public static float DeliveryRadius(bool easyMode)
        {
            return easyMode ? NormalDeliveryRadius * EasyRadiusMultiplier : NormalDeliveryRadius;
        }

        public static float SwordPickupRadius(bool easyMode)
        {
            return easyMode ? NormalSwordPickupRadius * EasyRadiusMultiplier : NormalSwordPickupRadius;
        }
    }
}
