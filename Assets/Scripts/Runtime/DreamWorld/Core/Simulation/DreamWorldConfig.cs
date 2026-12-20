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

        public const int GlideCheckpointIndex = 4;
        public const float GlideApproachTipX = 28180f;
        public const float GlideGustDuration = 1.1f;
        public const float GlideGustRise = 80f;
        public const float GlideStartX = 28628f;
        public const float GlideEndX = 39428f;
        public const float GlideFinishX = 39558f;
        public const float GlideDurationSeconds = 51f;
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
        public const float EasyThornGapBonus = 70f;
        public const float CorridorEscapeDistance = 600f;

        public const int MudEscapeCheckpointIndex = 5;
        public const float MudEscapeGroundTop = 1850f;
        public const float MudEscapeStartX = 39420f;
        public const float MudEscapeSafeEntryX = 39640f;
        public const float MudEscapeFinishX = 45320f;
        public const float MudWalkSpeedMultiplier = 0.88f;
        public const float MudDiveInputThreshold = -0.35f;
        public const float MudEnterDuration = 0.30f;
        public const float MudExitDuration = 0.38f;
        public const float MudMaxBreathNormal = 6.0f;
        public const float MudMaxBreathEasy = 9.0f;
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
    }
}
