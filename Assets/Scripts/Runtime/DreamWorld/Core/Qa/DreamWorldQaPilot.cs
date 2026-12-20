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
                    return new DreamWorldInput(0f, 0f, false, advancePressed: simulation.Opening.CanAdvance);
                case DreamWorldPhase.NightmareIntro:
                    return new DreamWorldInput(0f, 0f, false, advancePressed: simulation.NightmareIntro.CanAdvance);
                case DreamWorldPhase.NightmareReveal:
                case DreamWorldPhase.NightmareFinalCapture:
                    return DreamWorldInput.None;
                case DreamWorldPhase.NightmareWake:
                    bool canAdvanceWake = simulation.IsNightmareWakeDialogueVisible
                        && simulation.NightmareWake.CanAdvance;
                    return new DreamWorldInput(0f, 0f, false, advancePressed: canAdvanceWake);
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
                    return new DreamWorldInput(0f, 0f, false, advancePressed: false, confirmPressed: simulation.PhaseTimer > 0.6f);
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
                if (!atEdge)
                {
                    return new DreamWorldInput(1f, 0f, false);
                }

                // Salto do chao a partir da borda da abelha: so pula quando a predicao
                // balistica confirma o agarrar/pouso no proximo apoio (captura Normal e estreita).
                bool jumpNow = PredictGroundJumpToNextSupport(sim);
                return new DreamWorldInput(jumpNow ? 1f : 0f, 0f, jumpNow);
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
                    // Folha de pouso antes das teias (sem checkpoint): salto cronometrado
                    // para chegar na primeira teia durante a descida da aranha.
                    if (platform.Id == DreamWorldConfig.BeeWebRestPlatformId)
                    {
                        DreamWorldSpiderSpec spider = sim.Layout.Spiders[0];
                        float webX = sim.Layout.Climbers[spider.ClimberIndex].BaseX;
                        float capture = DreamWorldConfig.ClimberCaptureHalfWidth
                            + (sim.EffectiveEasyMode ? DreamWorldConfig.EasyCaptureMargin : 0f);
                        float flightTime = (webX - capture - sim.X) / DreamWorldConfig.WalkSpeed;
                        float arrival = sim.SpiderCycleTime(spider, sim.Time + flightTime);
                        return arrival >= 1.42f && arrival <= 1.60f
                            ? new DreamWorldInput(1f, 0f, true)
                            : DreamWorldInput.None;
                    }

                    // Borda seguida de abelha: pula quando a predicao de pouso confirma;
                    // da borda o pouso cai fora da margem, entao recua e tenta de novo
                    // (o salto certo sai de um pouco antes da borda).
                    int nextBee = NextBeeIndex(sim);
                    if (nextBee >= 0 && sim.Layout.Bees[nextBee].X - platform.Right < 400f)
                    {
                        if (PredictBeeLanding(sim, DreamWorldConfig.WalkSpeed, -DreamWorldConfig.GroundJumpImpulse, nextBee))
                        {
                            return new DreamWorldInput(1f, 0f, true);
                        }

                        return new DreamWorldInput(-1f, 0f, false);
                    }

                    return new DreamWorldInput(1f, 0f, true);
                }

                // Plataforma seguida de abelha: avalia o salto durante a aproximacao;
                // sem confirmacao, recua ate 140u da borda e aproxima de novo.
                int approachBee = NextBeeIndex(sim);
                if (approachBee >= 0 && sim.Layout.Bees[approachBee].X - platform.Right < 400f)
                {
                    if (PredictBeeLanding(sim, DreamWorldConfig.WalkSpeed, -DreamWorldConfig.GroundJumpImpulse, approachBee))
                    {
                        return new DreamWorldInput(1f, 0f, true);
                    }

                    if (sim.X > edgeX - 140f)
                    {
                        return new DreamWorldInput(-1f, 0f, false);
                    }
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

            // Salto de haste: so pula quando a predicao de trajetoria confirma agarrar
            // ou pouso num apoio a frente (a captura Normal de 24u nao tolera salto cego).
            float swayVel = climber.SwayVelocityAt(sim.Y, sim.Time);
            float jumpVx = DreamWorldConfig.ClimbJumpLateral + (DreamWorldConfig.ClimbSwayInheritance * swayVel);
            if (PredictJumpOutcome(sim, jumpVx, -DreamWorldConfig.ClimbJumpVertical, fromClimber: true))
            {
                return new DreamWorldInput(1f, 0f, true);
            }

            float holdVertical = DreamWorldMath.Clamp(deltaY / 25f, -1f, 1f);
            return new DreamWorldInput(0f, holdVertical, false);
        }

        private static int NextBeeIndex(DreamWorldSimulation sim)
        {
            for (int i = 0; i < sim.Layout.Bees.Count; i++)
            {
                if (sim.Layout.Bees[i].X > sim.X)
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool PredictGroundJumpToNextSupport(DreamWorldSimulation sim)
        {
            return PredictJumpOutcome(sim, DreamWorldConfig.WalkSpeed, -DreamWorldConfig.GroundJumpImpulse, fromClimber: false);
        }

        private static bool PredictBeeLanding(DreamWorldSimulation sim, float vx, float vy, int beeIndex)
        {
            return PredictJumpOutcome(sim, vx, vy, fromClimber: false);
        }

        /// <summary>
        /// Simula a trajetoria balistica do salto (substeps de 1/240, como a simulacao)
        /// e confirma se ela termina em agarrar de haste ou pouso em abelha/plataforma
        /// a frente da posicao atual, com as regras vigentes (captura, cooldown, bonus).
        /// </summary>
        private static bool PredictJumpOutcome(DreamWorldSimulation sim, float vx, float vy, bool fromClimber)
        {
            // Margens de seguranca: a simulacao integra num passo unico (1/30..1/120),
            // entao a predicao exige folga para absorver o erro de integracao.
            float capture = DreamWorldConfig.ClimberCaptureHalfWidth
                + (sim.EffectiveEasyMode ? DreamWorldConfig.EasyCaptureMargin : 0f) - 6f;
            float platformExtra = (sim.EffectiveEasyMode ? DreamWorldConfig.EasyLandingExtraWidth * 0.5f : 0f) - 25f;
            float beeExtra = (sim.AssistActive ? DreamWorldConfig.EasyLandingExtraWidth * 0.5f : 0f) - 25f;
            float startX = sim.X;
            float x = sim.X;
            float y = sim.Y;
            float vY = vy;
            float apexY = y;
            const float dt = 1f / 240f;
            for (int i = 0; i < 400; i++)
            {
                float previousX = x;
                float previousY = y;
                float previousT = sim.Time + (i * dt);
                vY += DreamWorldConfig.Gravity * dt;
                x += vx * dt;
                y += vY * dt;
                if (y < apexY)
                {
                    apexY = y;
                }
                float t = sim.Time + ((i + 1) * dt);
                float elapsed = (i + 1) * dt;

                // Agarrar haste a frente (apos o RegrabCooldown de 0,22s ao sair de uma haste).
                if (!fromClimber || elapsed > 0.22f)
                {
                    for (int c = 0; c < sim.Layout.Climbers.Count; c++)
                    {
                        DreamWorldClimberSpec climber = sim.Layout.Climbers[c];
                        if (climber.BaseX <= startX + 50f || climber.BaseX > x + 400f)
                        {
                            continue;
                        }

                        float minY = climber.Top + DreamWorldConfig.YunaBodyHeight;
                        if (y >= minY - 30f && y <= climber.Bottom - 40f
                            && Math.Abs(x - climber.XAt(y, t)) <= capture
                            && sim.ClimberBreakAge(c) < 0f)
                        {
                            return true;
                        }
                    }
                }

                if (vY >= 0f)
                {
                    // Pouso em plataforma a frente. O apice precisa ficar 20u acima do
                    // topo: sem essa folga, o erro de integracao em passos grandes (1/30)
                    // faz a simulacao cruzar o topo antes da borda e perder o pouso.
                    foreach (DreamWorldPlatformSpec platform in sim.Layout.Platforms)
                    {
                        if (platform.Left <= startX)
                        {
                            continue;
                        }

                        if (apexY <= platform.Top - 20f && previousY <= platform.Top && y >= platform.Top
                            && x >= platform.Left - platformExtra && x <= platform.Right + platformExtra)
                        {
                            return true;
                        }
                    }

                    // Pouso em abelha a frente.
                    DreamWorldInsectSupport profile = DreamWorldInsectSupport.Bee;
                    for (int b = 0; b < sim.Layout.Bees.Count; b++)
                    {
                        DreamWorldBeeSpec bee = sim.Layout.Bees[b];
                        if (bee.X <= startX)
                        {
                            continue;
                        }

                        float offset = x - bee.X;
                        if (offset < profile.Left - beeExtra || offset > profile.Right + beeExtra)
                        {
                            continue;
                        }

                        float poseY = bee.TopAt(t) - DreamWorldInsectSupport.BeeBobAt(b, t);
                        float previousPoseY = bee.TopAt(previousT) - DreamWorldInsectSupport.BeeBobAt(b, previousT);
                        float top = poseY + profile.TopAt(offset);
                        float previousTop = previousPoseY + profile.TopAt(previousX - bee.X);
                        if (apexY <= top - 20f && previousY <= previousTop && y >= top)
                        {
                            return true;
                        }
                    }
                }

                if (y > DreamWorldConfig.FallLimit || x > startX + 1400f)
                {
                    return false;
                }
            }

            return false;
        }

        private static DreamWorldInput ComputeSilkInput(DreamWorldSimulation sim)
        {
            DreamWorldSpiderSpec spider = sim.SpiderForClimber(sim.ClimberIndex);
            DreamWorldSpiderSpec next = sim.SpiderForClimber(sim.ClimberIndex + 1);
            float vertical = DreamWorldMath.Clamp((sim.Y - 445f) / 25f, -1f, 1f);
            float capture = DreamWorldConfig.ClimberCaptureHalfWidth
                + (sim.EffectiveEasyMode ? DreamWorldConfig.EasyCaptureMargin : 0f);
            float flightTime = next == null ? 0f
                : (sim.Layout.Climbers[next.ClimberIndex].BaseX - sim.X - capture) / DreamWorldConfig.ClimbJumpLateral;
            float arrivalY = sim.Y - DreamWorldConfig.ClimbJumpVertical * flightTime
                + 0.5f * DreamWorldConfig.Gravity * flightTime * flightTime;
            bool nextReady = next == null || sim.SpiderYAt(next, sim.Time + flightTime) >= arrivalY + 95f;
            bool mustLeave = sim.SpiderYAt(spider, sim.Time + 0.12f) < sim.Y + 75f;
            return new DreamWorldInput(1f, vertical, mustLeave || (sim.Y >= 425f && nextReady));
        }

        private static DreamWorldInput ComputeGlidingInput(DreamWorldSimulation sim)
        {
            float lookAhead = sim.X + sim.GlideSpeed * 0.25f;
            float targetY = sim.Layout.CorridorCenterAt(lookAhead) + DreamWorldGlideContactProfile.CenterOffset;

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
