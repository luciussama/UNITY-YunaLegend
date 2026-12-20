namespace YunaLegend.DreamWorld.Core
{
    /// <summary>
    /// Constantes canonicas do Documento 06 (Jardim dos Sonhos), em unidades do roteiro
    /// (eixo Y para baixo, como no layout original). A conversao para metros fica no Runtime.
    /// </summary>
    public static class DreamWorldConfig
    {
        public const float WalkSpeed = 230f;
        public const float GroundJumpImpulse = 680f;
        public const float Gravity = 1450f;
        public const float AirControlAcceleration = 900f;

        public const float ClimbSpeed = 220f;
        public const float ClimbJumpLateral = 350f;
        public const float ClimbJumpVertical = 650f;
        public const float BreakingGrassJumpLateral = 405f;
        public const float BreakingGrassDropAcceleration = 480f;
        public const float BreakingGrassTiltSpeed = 0.36f;
        public const float ClimbSwayInheritance = 0.35f;
        public const float RegrabCooldown = 0.22f;
        public const float ClimberCaptureHalfWidth = 24f;
        public const float EasyCaptureMargin = 14f;
        public const float EasyLandingExtraWidth = 36f;

        public const float FallLimit = 1090f;
        public const float YunaBodyHeight = 120f;
        public const float YunaHalfWidth = 16f;

        public const float BeetleTakeoffDelay = 0.65f;
        public const float BeetleWidth = 196f;
        public const float BeeWidth = 184f;
        public const float BeeAmplitude = 100f;
        public const float BeePeriod = 6.5f;
        public const float BeeBaseY = 560f;

        public const float SpiderCycle = 9f;
        public const float SpiderPhaseStep = DreamWorldSpiderRhythm.RecommendedPhaseStep;
        public const float SpiderHighY = -450f;
        public const float SpiderClimbTopY = 60f;
        public const float SpiderLowY = 700f;
        public const float SpiderHitHalfHeight = 60f;

        // Checkpoints vitais (2026-12-20): rest-0=0, rest-1=1, rest-2=2, galho=3, lama=4.
        // A folha entre abelhas e teias (25960) e so geometria de pouso, sem checkpoint.
        public const int GlideCheckpointIndex = 3;
        public const string BeeWebRestPlatformId = "bee-web-rest";
        public const float GlideApproachTipX = 28180f;
        public const float GlideGustDuration = 1.1f;
        public const float GlideGustRise = 80f;
        public const float GlideStartX = 28628f;
        public const float GlideEndX = 39428f;
        public const float GlideFinishX = 39558f;
        // Balanceamento 2026-12-20: voo mais lento (10800u/58s = 186,2 u/s; 2,58s por par no Normal).
        public const float GlideDurationSeconds = 58f;
        // Easy: 10800u/65s = 166,2 u/s (2,89s por par).
        public const float GlideDurationSecondsEasy = 65f;
        // Checkpoint no meio do voo: Normal apos o par 10; Easy apos os pares 6 e 13 (a cada 7 pares).
        public const int GlideMidCheckpointPairNormal = 10;
        public const int GlideMidCheckpointPairEasyFirst = 6;
        public const int GlideMidCheckpointPairEasySecond = 13;
        // Retomada do voo: 240u antes do par seguinte ao checkpoint, alinhada ao centro do corredor.
        public const float GlideCheckpointResumeLeadIn = 240f;
        public const float GlideMaxVertical = 400f;
        public const float GlideVerticalAcceleration = 400f;
        // Contra-impulso mobile: aceleracao extra apenas ao inverter a velocidade vertical com input touch.
        public const float GlideCounterThrustAcceleration = 1400f;
        public const float GlideSink = 35f;
        public const float GlideMaxPitchRadians = 0.18f;
        public const float GlideFallingDuration = 1.35f;
        public const float GlideLandingDuration = 2.4f;
        public const float NightmareRevealDuration = 6.5f;
        public const float GliderHalfHeight = 30f;
        // Gaps balanceados: Normal 360/400; Easy soma 120 -> 480/520.
        public const float EasyThornGapBonus = 120f;
        public const float CorridorEscapeDistance = 600f;

        public const int MudEscapeCheckpointIndex = 4;

        // Assistencia oculta: apos 3 falhas no mesmo trecho, a 4a tentativa usa parametros
        // Easy so naquele trecho (sem aviso), voltando ao Normal no proximo checkpoint.
        // Nao se aplica quando o EasyMode global esta ligado explicitamente.
        public const int AssistFailThreshold = 3;
        public const float MudEscapeGroundTop = 1850f;
        public const float MudEscapeStartX = 39420f;
        public const float MudEscapeSafeEntryX = 39640f;
        public const float MudEscapeFinishX = 45320f;
        // Checkpoint intermediario da fuga, logo apos a 4a cobertura (trunk-4, 42540..42740).
        public const float MudCheckpointX = 42800f;
        // Checkpoint no meio do trecho dos besouros: ancorado na chegada do besouro de indice 1.
        public const int BeetleMidCheckpointIndex = 1;
        // Checkpoint de plataforma vigente durante o trecho dos besouros (rest-1, antes da secao).
        public const int BeetleSectionEntryCheckpointIndex = 1;
        public const float MudWalkSpeedMultiplier = 0.88f;
        public const float MudDiveInputThreshold = -0.35f;
        public const float MudEnterDuration = 0.30f;
        public const float MudExitDuration = 0.38f;
        public const float MudSwimSpeedFactor = 0.62f;
        public const float MudDiveSwimSpeedFactor = 0.44f;
        // Folego balanceado: margem da poca grande (560u mergulhando) sobe de 0,47s para ~1,97s no Normal.
        public const float MudMaxBreathNormal = 7.5f;
        public const float MudMaxBreathEasy = 11.0f;
        public const float MudBreathRecoveryRate = 3.2f;
        public const float RockCoverInset = 18f;
        public const float MudPoolCoverInset = 18f;
        public const float CockroachSweepPeriodNormal = 6.4f;
        public const float CockroachSweepPeriodEasy = 8.0f;
        public const float CockroachSweepAmplitude = 560f;
        public const float CockroachPatrolAmplitude = 340f;
        public const float CockroachPatrolPeriod = 8.6f;
        public const float CockroachFootstepInterval = 1.05f;
        public const float CockroachFootstepShakeDuration = 0.42f;
        public const float CockroachBeamHalfWidthNormal = 110f;
        public const float CockroachBeamHalfWidthEasy = 88f;
        public const float CockroachDetectSecondsNormal = 0.32f;
        public const float CockroachDetectSecondsEasy = 0.65f;
        public const float CockroachDetectDecayRate = 2.4f;
        public const float CockroachTrackSpeed = 190f;
        public const float CockroachAttackDuration = 2.10f;
        public const float CockroachAttackMarchStart = 0.25f;
        public const float CockroachAttackMarchEnd = 1.52f;
        public const float CockroachAttackStrikeTime = 1.62f;
        public const float CockroachStrikeShakeDuration = 0.48f;
        public const float NightmareFinalCaptureDuration = 6.00f;
        public const float NightmareFinalStrikeTime = 5.65f;
        public const float NightmareWakeDialogueDelay = 1.50f;
        public const float NightmareWakeFairyAwakeTime = 0.55f;

        public static float GlideForwardSpeed => (GlideEndX - GlideStartX) / GlideDurationSeconds;

        public static float GlideDurationFor(bool easyMode) => easyMode ? GlideDurationSecondsEasy : GlideDurationSeconds;

        public static float GlideForwardSpeedFor(bool easyMode) => (GlideEndX - GlideStartX) / GlideDurationFor(easyMode);
    }
}
