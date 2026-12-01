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
        public const float SpiderPhaseStep = -1.8f;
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
        public const float GlideSink = 35f;
        public const float GlideMaxPitchRadians = 0.18f;
        public const float GlideFallingDuration = 1.35f;
        public const float GlideLandingDuration = 3.6f;
        public const float GliderHalfHeight = 30f;
        public const float EasyThornGapBonus = 70f;
        public const float CorridorEscapeDistance = 600f;

        public static float GlideForwardSpeed => (GlideEndX - GlideStartX) / GlideDurationSeconds;
    }
}
