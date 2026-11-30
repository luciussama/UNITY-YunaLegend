using System;
using System.Collections.Generic;

namespace YunaLegend.DreamWorld.Core
{
    /// <summary>
    /// Piloto deterministico puro (sem dependencias de engine) para o Modo QA opt-in
    /// da Fase 5 (Jardim dos Sonhos). Produz DreamWorldInput legitimo sem alterar fisica ou colisoes.
    /// </summary>
    public static class DreamWorldQaPilot
    {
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
                case DreamWorldPhase.Grounded:
                    return ComputeGroundedInput(simulation);
                case DreamWorldPhase.Airborne:
                    return new DreamWorldInput(1f, 0f, false);
                case DreamWorldPhase.Climbing:
                    return ComputeClimbingInput(simulation);
                case DreamWorldPhase.Gliding:
                    return ComputeGlidingInput(simulation);
                case DreamWorldPhase.GameOver:
                    return new DreamWorldInput(0f, 0f, simulation.PhaseTimer > 0.6f);
                default:
                    return DreamWorldInput.None;
            }
        }

        private static DreamWorldInput ComputeGroundedInput(DreamWorldSimulation sim)
        {
            if (sim.SupportKind == DreamWorldSupportKind.Beetle && sim.SupportIndex >= 0)
            {
                if (!sim.IsBeetleArrived(sim.SupportIndex))
                {
                    DreamWorldPoint pos = sim.BeetlePosition(sim.SupportIndex);
                    float dx = pos.X - sim.X;
                    float move = Math.Abs(dx) > 12f ? Math.Sign(dx) * 0.5f : 0f;
                    return new DreamWorldInput(move, 0f, false);
                }

                return new DreamWorldInput(1f, 0f, true);
            }

            if (sim.SupportKind == DreamWorldSupportKind.Bee && sim.SupportIndex >= 0)
            {
                DreamWorldBeeSpec bee = sim.Layout.Bees[sim.SupportIndex];
                float beeY = bee.TopAt(sim.Time);
                bool highEnough = beeY <= DreamWorldConfig.BeeBaseY - 25f;
                return new DreamWorldInput(1f, 0f, highEnough);
            }

            if (sim.SupportKind == DreamWorldSupportKind.Platform && sim.SupportIndex >= 0)
            {
                DreamWorldPlatformSpec platform = sim.Layout.Platforms[sim.SupportIndex];
                if (platform.Kind == DreamWorldPlatformKind.TakeoffBranch || platform.Kind == DreamWorldPlatformKind.Finish)
                {
                    return new DreamWorldInput(1f, 0f, false);
                }

                float edgeX = platform.Right - 42f;
                if (sim.X >= edgeX)
                {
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

            float targetY = climber.Kind == DreamWorldClimberKind.Web
                ? 360f
                : Math.Max(climber.Top + DreamWorldConfig.YunaBodyHeight + 30f, 360f);

            float deltaY = sim.Y - targetY;
            if (Math.Abs(deltaY) > 36f)
            {
                float vertical = deltaY > 0f ? 1f : -1f;
                return new DreamWorldInput(0f, vertical, false);
            }

            if (climber.Kind == DreamWorldClimberKind.Web)
            {
                float spiderY = FindSpiderYForClimber(sim, climber);
                bool safeToJump = Math.Abs(spiderY - sim.Y) > DreamWorldConfig.SpiderHitHalfHeight + 90f;
                return new DreamWorldInput(1f, 0f, safeToJump);
            }

            float swayVel = climber.SwayVelocityAt(sim.Y, sim.Time);
            bool goodSway = swayVel >= -10f;
            return new DreamWorldInput(1f, 0f, goodSway);
        }

        private static float FindSpiderYForClimber(DreamWorldSimulation sim, DreamWorldClimberSpec climber)
        {
            IReadOnlyList<DreamWorldSpiderSpec> spiders = sim.Layout.Spiders;
            for (int i = 0; i < spiders.Count; i++)
            {
                if (spiders[i].ClimberIndex == sim.ClimberIndex)
                {
                    return spiders[i].YAt(sim.Time);
                }
            }

            return DreamWorldConfig.SpiderHighY;
        }

        private static DreamWorldInput ComputeGlidingInput(DreamWorldSimulation sim)
        {
            IReadOnlyList<DreamWorldThornPairSpec> thorns = sim.Layout.Thorns;
            float targetY = 420f;
            for (int i = 0; i < thorns.Count; i++)
            {
                if (thorns[i].X >= sim.X - 24f)
                {
                    targetY = thorns[i].CenterY;
                    break;
                }
            }

            // Y grows downward; positive Vertical moves Yuna UP (decreases Y).
            float error = sim.Y - targetY;
            float desiredVelY = DreamWorldMath.Clamp(-error * 2.4f, -DreamWorldConfig.GlideMaxVertical, DreamWorldConfig.GlideMaxVertical);
            float accelError = desiredVelY - sim.VelocityY;
            float vertical = DreamWorldMath.Clamp(-accelError / 140f, -1f, 1f);
            return new DreamWorldInput(0f, vertical, false);
        }
    }
}
