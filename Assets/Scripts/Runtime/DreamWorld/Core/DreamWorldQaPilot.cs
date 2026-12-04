using System;

namespace YunaLegend.DreamWorld.Core
{
    /// <summary>
    /// Piloto deterministico puro (sem dependencias de engine) para o Modo QA opt-in
    /// da Fase 5 (Jardim dos Sonhos). Produz DreamWorldInput legitimo sem alterar fisica ou colisoes.
    /// </summary>
    public static class DreamWorldQaPilot
    {
        public const float StepSeconds = 1f / 30f;

        public static DreamWorldInput ComputeInput(DreamWorldSimulation simulation)
        {
            if (simulation == null)
            {
                return DreamWorldInput.None;
            }

            switch (simulation.Phase)
            {
                case DreamWorldPhase.Opening:
                    return new DreamWorldInput(0f, 0f, simulation.Opening.CanAdvance);
                case DreamWorldPhase.NightmareIntro:
                    return new DreamWorldInput(0f, 0f, simulation.NightmareIntro.CanAdvance);
                case DreamWorldPhase.NightmareReveal:
                case DreamWorldPhase.NightmareFinalCapture:
                    return DreamWorldInput.None;
                case DreamWorldPhase.NightmareWake:
                    bool canAdvanceWake = simulation.IsNightmareWakeDialogueVisible
                        && (simulation.NightmareWake.BeatIndex > 0
                            || simulation.NightmareWake.BeatElapsed >= DreamWorldNightmareWakeTimeline.MandatoryScreamHoldSeconds);
                    return new DreamWorldInput(0f, 0f, canAdvanceWake);
                case DreamWorldPhase.Grounded:
                    return ComputeGroundedInput(simulation);
                case DreamWorldPhase.Airborne:
                    return new DreamWorldInput(1f, 0f, false);
                case DreamWorldPhase.Climbing:
                    return ComputeClimbingInput(simulation);
                case DreamWorldPhase.GlideApproach:
                    float distance = DreamWorldConfig.GlideApproachTipX - simulation.X;
                    return new DreamWorldInput(Math.Sign(distance), 0f, Math.Abs(distance) <= 10f);
                case DreamWorldPhase.Gliding:
                    return ComputeGlidingInput(simulation);
                case DreamWorldPhase.MudEnter:
                    return new DreamWorldInput(0f, -1f, false);
                case DreamWorldPhase.MudSubmerged:
                    return ComputeMudSubmergedInput(simulation);
                case DreamWorldPhase.MudExit:
                    return new DreamWorldInput(1f, 0f, false);
                case DreamWorldPhase.GameOver:
                    return new DreamWorldInput(0f, 0f, simulation.PhaseTimer > 0.6f);
                default:
                    return DreamWorldInput.None;
            }
        }

        private static DreamWorldInput ComputeGroundedInput(DreamWorldSimulation sim)
        {
            if (sim.IsInCockroachZone)
            {
                return ComputeCockroachEscapeInput(sim);
            }

            if (sim.SupportKind == DreamWorldSupportKind.Beetle && sim.SupportIndex >= 0)
            {
                DreamWorldPoint pos = sim.BeetlePosition(sim.SupportIndex);
                float targetX = pos.X + DreamWorldInsectSupport.Beetle.Right - 18f;
                bool atEdge = sim.X >= targetX;
                return new DreamWorldInput(!atEdge || sim.IsBeetleArrived(sim.SupportIndex) ? 1f : 0f, 0f, atEdge && sim.IsBeetleArrived(sim.SupportIndex));
            }

            if (sim.SupportKind == DreamWorldSupportKind.Bee && sim.SupportIndex >= 0)
            {
                DreamWorldPoint pos = sim.BeePosition(sim.SupportIndex);
                bool atEdge = sim.X >= pos.X + DreamWorldInsectSupport.Bee.Right - 18f;
                bool highEnough = pos.Y <= DreamWorldConfig.BeeBaseY - 25f;
                return new DreamWorldInput(!atEdge || highEnough ? 1f : 0f, 0f, atEdge && highEnough);
            }

            if (sim.SupportKind == DreamWorldSupportKind.Platform && sim.SupportIndex >= 0)
            {
                DreamWorldPlatformSpec platform = sim.Layout.Platforms[sim.SupportIndex];
                if (platform.Kind == DreamWorldPlatformKind.Finish)
                {
                    return new DreamWorldInput(1f, 0f, false);
                }

                float edgeX = platform.Right - 42f;
                if (sim.X >= edgeX)
                {
                    if (platform.CheckpointIndex == DreamWorldConfig.GlideCheckpointIndex - 1)
                    {
                        DreamWorldSpiderSpec spider = sim.Layout.Spiders[0];
                        float webX = sim.Layout.Climbers[spider.ClimberIndex].BaseX;
                        float capture = DreamWorldConfig.ClimberCaptureHalfWidth
                            + (sim.EasyMode ? DreamWorldConfig.EasyCaptureMargin : 0f);
                        float flightTime = (webX - capture - sim.X) / DreamWorldConfig.WalkSpeed;
                        float arrival = spider.CycleTime(sim.Time + flightTime);
                        return arrival >= 1.42f && arrival <= 1.60f
                            ? new DreamWorldInput(1f, 0f, true)
                            : DreamWorldInput.None;
                    }

                    return new DreamWorldInput(1f, 0f, true);
                }

                return new DreamWorldInput(1f, 0f, false);
            }

            return new DreamWorldInput(1f, 0f, false);
        }

        private static DreamWorldInput ComputeClimbingInput(DreamWorldSimulation sim)
        {
            DreamWorldClimberSpec climber = sim.CurrentClimber;
            if (climber == null)
            {
                return new DreamWorldInput(1f, 0f, true);
            }

            if (climber.BreaksOnGrab)
            {
                float age = sim.ClimberBreakAge(sim.ClimberIndex);
                float vertical = DreamWorldMath.Clamp((sim.Y - 445f) / 35f, -1f, 1f);
                return new DreamWorldInput(1f, vertical, age >= 0.48f);
            }

            if (climber.Kind == DreamWorldClimberKind.Web)
            {
                return ComputeSilkInput(sim);
            }

            bool openingGrass = climber.SectionIndex == 1;
            float targetY = Math.Max(climber.Top + DreamWorldConfig.YunaBodyHeight + 30f, 360f);
            bool beeGrass = sim.Layout.Sections[climber.SectionIndex].Kind == DreamWorldSectionKind.Bee;
            if (openingGrass || beeGrass)
            {
                targetY = beeGrass ? 520f : 450f;
            }

            float deltaY = sim.Y - targetY;
            if (Math.Abs(deltaY) > (openingGrass || beeGrass ? 8f : 36f))
            {
                float vertical = deltaY > 0f ? 1f : -1f;
                return new DreamWorldInput(0f, vertical, false);
            }

            float swayVel = climber.SwayVelocityAt(sim.Y, sim.Time);
            return new DreamWorldInput(1f, 0f, swayVel >= -10f);
        }

        private static DreamWorldInput ComputeSilkInput(DreamWorldSimulation sim)
        {
            DreamWorldSpiderSpec spider = sim.SpiderForClimber(sim.ClimberIndex);
            DreamWorldSpiderSpec next = sim.SpiderForClimber(sim.ClimberIndex + 1);
            float vertical = DreamWorldMath.Clamp((sim.Y - 445f) / 25f, -1f, 1f);
            float capture = DreamWorldConfig.ClimberCaptureHalfWidth
                + (sim.EasyMode ? DreamWorldConfig.EasyCaptureMargin : 0f);
            float flightTime = next == null ? 0f
                : (sim.Layout.Climbers[next.ClimberIndex].BaseX - sim.X - capture) / DreamWorldConfig.ClimbJumpLateral;
            float arrivalY = sim.Y - DreamWorldConfig.ClimbJumpVertical * flightTime
                + 0.5f * DreamWorldConfig.Gravity * flightTime * flightTime;
            bool nextReady = next == null || next.YAt(sim.Time + flightTime) >= arrivalY + 95f;
            bool mustLeave = spider.YAt(sim.Time + 0.12f) < sim.Y + 75f;
            return new DreamWorldInput(1f, vertical, mustLeave || (sim.Y >= 425f && nextReady));
        }

        private static DreamWorldInput ComputeGlidingInput(DreamWorldSimulation sim)
        {
            float lookAhead = sim.X + DreamWorldConfig.GlideForwardSpeed * 0.25f;
            float targetY = sim.Layout.CorridorCenterAt(lookAhead) + DreamWorldConfig.YunaBodyHeight * 0.5f;

            // Y grows downward; positive Vertical moves Yuna UP (decreases Y).
            float error = sim.Y - targetY;
            float desiredVelY = DreamWorldMath.Clamp(-error * 2.4f, -DreamWorldConfig.GlideMaxVertical, DreamWorldConfig.GlideMaxVertical);
            float accelError = desiredVelY - sim.VelocityY;
            float vertical = DreamWorldMath.Clamp(-accelError / 140f, -1f, 1f);
            return new DreamWorldInput(0f, vertical, false);
        }

        private static DreamWorldInput ComputeMudSubmergedInput(DreamWorldSimulation sim)
        {
            bool safeWindow = IsGapAheadSafeToCross(sim);
            if (!safeWindow && sim.MudBreathNormalized > 0.16f)
            {
                return new DreamWorldInput(0f, -1f, false);
            }

            return new DreamWorldInput(1f, 0f, false);
        }

        private static DreamWorldInput ComputeCockroachEscapeInput(DreamWorldSimulation sim)
        {
            if (sim.ActiveMudPoolIndex >= 0)
            {
                if (!IsGapAheadSafeToCross(sim))
                {
                    return new DreamWorldInput(0f, -1f, false);
                }

                return new DreamWorldInput(1f, 0f, false);
            }

            if (sim.ActiveCoverRockIndex >= 0)
            {
                if (!IsGapAheadSafeToCross(sim))
                {
                    return DreamWorldInput.None;
                }

                return new DreamWorldInput(1f, 0f, false);
            }

            return new DreamWorldInput(1f, 0f, false);
        }

        private static bool IsGapAheadSafeToCross(DreamWorldSimulation sim)
        {
            float beamX = sim.CockroachBeamX;
            float beamVel = sim.CockroachBeamVelocityX;
            float clearance = sim.CockroachBeamHalfWidth + 30f;

            // Never leave cover while the beam overlaps Yuna.
            if (Math.Abs(beamX - sim.X) <= clearance)
            {
                return false;
            }

            // Ideal window: beam just swept LEFT past Yuna, giving the full left-turnaround window.
            if (beamVel < -20f && beamX < sim.X - clearance)
            {
                return true;
            }

            // Also safe when the beam is far ahead to the right and still sweeping right.
            if (beamVel > 20f && beamX > sim.X + 430f)
            {
                return true;
            }

            return false;
        }
    }
}
